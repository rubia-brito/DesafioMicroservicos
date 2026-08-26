using Estoque.API.Data;
using Estoque.API.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Estoque.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ProdutosController : ControllerBase
{
    private readonly EstoqueDbContext _context;
    private readonly IConfiguration _configuration;

    public ProdutosController(
        EstoqueDbContext context,
        IConfiguration configuration)
    {
        _context = context;
        _configuration = configuration;
    }

    // =====================================================
    // GET /api/Produtos
    // =====================================================

    [HttpGet]
    public async Task<ActionResult<IEnumerable<Produto>>> GetProdutos()
    {
        return await _context.Produtos.ToListAsync();
    }

    // =====================================================
    // GET /api/Produtos/{id}
    // =====================================================

    [HttpGet("{id}")]
    [AllowAnonymous]
    public async Task<ActionResult<Produto>> GetProduto(int id)
    {
        var temJwt =
            User.Identity?.IsAuthenticated == true;

        var temChaveInterna =
            ChaveInternaValida();

        if (!temJwt && !temChaveInterna)
        {
            return Unauthorized();
        }

        var produto =
            await _context.Produtos.FindAsync(id);

        if (produto == null)
        {
            return NotFound();
        }

        return produto;
    }

    // =====================================================
    // POST /api/Produtos
    // =====================================================

    [HttpPost]
    public async Task<ActionResult<Produto>> CriarProduto(
        Produto produto)
    {
        _context.Produtos.Add(produto);

        await _context.SaveChangesAsync();

        return CreatedAtAction(
            nameof(GetProduto),
            new { id = produto.Id },
            produto);
    }

    // =====================================================
    // PUT /api/Produtos/{id}/estoque
    // =====================================================

    [HttpPut("{id}/estoque")]
    [AllowAnonymous]
    public async Task<IActionResult> AtualizarEstoque(
        int id,
        [FromBody] int quantidade)
    {
        if (!ChaveInternaValida())
        {
            return Unauthorized();
        }

        if (quantidade < 0)
        {
            return BadRequest(
                "A quantidade não pode ser negativa.");
        }

        var produto =
            await _context.Produtos.FindAsync(id);

        if (produto == null)
        {
            return NotFound();
        }

        produto.QuantidadeEstoque = quantidade;

        await _context.SaveChangesAsync();

        return NoContent();
    }

    // =====================================================
    // VALIDAÇÃO DA CHAVE INTERNA
    // =====================================================

    private bool ChaveInternaValida()
    {
        var chaveEsperada =
            _configuration["InternalApiKey"];

        var chaveRecebida =
            Request.Headers["X-Internal-Api-Key"]
                .FirstOrDefault();

        return
            !string.IsNullOrWhiteSpace(chaveEsperada) &&
            chaveRecebida == chaveEsperada;
    }
}