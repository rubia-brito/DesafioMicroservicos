using System.Text;
using System.Text.Json;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using Vendas.API.Services;

namespace Vendas.API.Consumers;

public class PedidoCriadoConsumer : BackgroundService
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<PedidoCriadoConsumer> _logger;
    private readonly EstoqueService _estoqueService;

    public PedidoCriadoConsumer(
        IConfiguration configuration,
        ILogger<PedidoCriadoConsumer> logger,
        EstoqueService estoqueService)
    {
        _configuration = configuration;
        _logger = logger;
        _estoqueService = estoqueService;
    }

    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        var host =
            _configuration["RabbitMQ:Host"] ?? "localhost";

        var factory = new ConnectionFactory
        {
            HostName = host,
            UserName = "guest",
            Password = "guest"
        };

        try
        {
            await using var connection =
                await factory.CreateConnectionAsync(
                    stoppingToken);

            await using var channel =
                await connection.CreateChannelAsync(
                    cancellationToken: stoppingToken);

            await channel.QueueDeclareAsync(
                queue: "pedidos-criados",
                durable: true,
                exclusive: false,
                autoDelete: false,
                arguments: null,
                cancellationToken: stoppingToken);

            var consumer =
                new AsyncEventingBasicConsumer(channel);

            consumer.ReceivedAsync += async (sender, args) =>
            {
                try
                {
                    var body = args.Body.ToArray();

                    var mensagem =
                        Encoding.UTF8.GetString(body);

                    _logger.LogInformation(
                        "Pedido recebido do RabbitMQ: {Mensagem}",
                        mensagem);

                    var pedido =
                        JsonSerializer.Deserialize<PedidoMensagem>(
                            mensagem);

                    if (pedido == null)
                    {
                        throw new Exception(
                            "Não foi possível interpretar o pedido.");
                    }

                    var produto =
                        await _estoqueService.ObterProdutoAsync(
                            pedido.ProdutoId);

                    if (produto == null)
                    {
                        throw new Exception(
                            $"Produto {pedido.ProdutoId} não encontrado.");
                    }

                    _logger.LogInformation(
                        "Estoque atual do produto {ProdutoId}: {Estoque}",
                        produto.Id,
                        produto.QuantidadeEstoque);

                    if (produto.QuantidadeEstoque < pedido.Quantidade)
                    {
                        throw new Exception(
                            $"Estoque insuficiente. " +
                            $"Disponível: {produto.QuantidadeEstoque}, " +
                            $"Solicitado: {pedido.Quantidade}.");
                    }

                    var novoEstoque =
                        produto.QuantidadeEstoque -
                        pedido.Quantidade;

                    var atualizado =
                        await _estoqueService.AtualizarEstoqueAsync(
                            pedido.ProdutoId,
                            novoEstoque);

                    if (!atualizado)
                    {
                        throw new Exception(
                            "Não foi possível atualizar o estoque.");
                    }

                    _logger.LogInformation(
                        "Estoque atualizado. Produto {ProdutoId}: {EstoqueAnterior} -> {NovoEstoque}",
                        produto.Id,
                        produto.QuantidadeEstoque,
                        novoEstoque);

                    await channel.BasicAckAsync(
                        deliveryTag: args.DeliveryTag,
                        multiple: false);
                }
                catch (Exception ex)
                {
                    _logger.LogError(
                        ex,
                        "Erro ao processar mensagem do RabbitMQ.");

                    await channel.BasicNackAsync(
                        deliveryTag: args.DeliveryTag,
                        multiple: false,
                        requeue: true);
                }
            };

            await channel.BasicConsumeAsync(
                queue: "pedidos-criados",
                autoAck: false,
                consumer: consumer,
                cancellationToken: stoppingToken);

            _logger.LogInformation(
                "Consumidor RabbitMQ iniciado. Aguardando pedidos...");

            await Task.Delay(
                Timeout.Infinite,
                stoppingToken);
        }
        catch (OperationCanceledException)
        {
            _logger.LogInformation(
                "Consumidor RabbitMQ encerrado.");
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Erro ao iniciar o consumidor RabbitMQ.");
        }
    }
}

public class PedidoMensagem
{
    public int Id { get; set; }

    public int ProdutoId { get; set; }

    public int Quantidade { get; set; }

    public decimal ValorTotal { get; set; }

    public DateTime DataPedido { get; set; }

    public string Status { get; set; } = string.Empty;
}