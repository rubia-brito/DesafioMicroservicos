using System.Text;
using System.Text.Json;
using RabbitMQ.Client;

namespace Vendas.API.Services;

public class RabbitMqService
{
    private readonly IConfiguration _configuration;

    public RabbitMqService(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public async Task PublicarPedidoAsync(object pedido)
    {
        var host = _configuration["RabbitMQ:Host"] ?? "localhost";

        var factory = new ConnectionFactory
        {
            HostName = host,
            UserName = "guest",
            Password = "guest"
        };

        await using var connection = await factory.CreateConnectionAsync();
        await using var channel = await connection.CreateChannelAsync();

        await channel.QueueDeclareAsync(
            queue: "pedidos-criados",
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: null);

        var mensagem = JsonSerializer.Serialize(pedido);
        var body = Encoding.UTF8.GetBytes(mensagem);

        await channel.BasicPublishAsync(
            exchange: string.Empty,
            routingKey: "pedidos-criados",
            body: body);
    }
}