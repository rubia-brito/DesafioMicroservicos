using System.Net.Http.Json;

namespace Vendas.API.Services;

public class EstoqueService
{
    private readonly HttpClient _httpClient;
    private readonly IConfiguration _configuration;

    public EstoqueService(
        HttpClient httpClient,
        IConfiguration configuration)
    {
        _httpClient = httpClient;
        _configuration = configuration;
    }

    // =====================================================
    // CONSULTAR PRODUTO
    // =====================================================

    public async Task<ProdutoEstoque?> ObterProdutoAsync(
        int produtoId)
    {
        var request = new HttpRequestMessage(
            HttpMethod.Get,
            $"api/Produtos/{produtoId}");

        AdicionarChaveInterna(request);

        var response =
            await _httpClient.SendAsync(request);

        if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        return await response.Content
            .ReadFromJsonAsync<ProdutoEstoque>();
    }

    // =====================================================
    // ATUALIZAR ESTOQUE
    // =====================================================

    public async Task<bool> AtualizarEstoqueAsync(
        int produtoId,
        int quantidade)
    {
        var request = new HttpRequestMessage(
            HttpMethod.Put,
            $"api/Produtos/{produtoId}/estoque");

        request.Content =
            JsonContent.Create(quantidade);

        AdicionarChaveInterna(request);

        var response =
            await _httpClient.SendAsync(request);

        return response.IsSuccessStatusCode;
    }

    // =====================================================
    // CHAVE DE COMUNICAÇÃO INTERNA
    // =====================================================

    private void AdicionarChaveInterna(
        HttpRequestMessage request)
    {
        var chaveInterna =
            _configuration["InternalApiKey"];

        if (string.IsNullOrWhiteSpace(chaveInterna))
        {
            throw new InvalidOperationException(
                "InternalApiKey não configurada.");
        }

        request.Headers.TryAddWithoutValidation(
            "X-Internal-Api-Key",
            chaveInterna);
    }
}

// =====================================================
// MODELO DO PRODUTO
// =====================================================

public class ProdutoEstoque
{
    public int Id { get; set; }

    public string Nome { get; set; } = string.Empty;

    public decimal Preco { get; set; }

    public int QuantidadeEstoque { get; set; }
}