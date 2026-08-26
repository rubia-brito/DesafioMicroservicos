using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Vendas.API.Data;
using Vendas.API.Models;
using Vendas.API.Services;

namespace Vendas.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PedidosController : ControllerBase
{
    private readonly VendasDbContext _context;
    private readonly EstoqueService _estoqueService;
    private readonly RabbitMqService _rabbitMqService;

    public PedidosController(
        VendasDbContext context,
        EstoqueService estoqueService,
        RabbitMqService rabbitMqService)
    {
        _context = context;
        _estoqueService = estoqueService;
        _rabbitMqService = rabbitMqService;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<Pedido>>> GetPedidos()
    {
        return await _context.Pedidos.ToListAsync();
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<Pedido>> GetPedido(int id)
    {
        var pedido = await _context.Pedidos.FindAsync(id);

        if (pedido == null)
            return NotFound();

        return pedido;
    }

    [HttpPost]
    public async Task<ActionResult<Pedido>> CriarPedido(Pedido pedido)
    {
        if (pedido.Quantidade <= 0)
            return BadRequest("A quantidade deve ser maior que zero.");

        var produto = await _estoqueService.ObterProdutoAsync(pedido.ProdutoId);

        if (produto == null)
            return NotFound("Produto não encontrado no estoque.");

        if (produto.QuantidadeEstoque < pedido.Quantidade)
            return BadRequest("Estoque insuficiente.");

        pedido.ValorTotal = produto.Preco * pedido.Quantidade;
        pedido.DataPedido = DateTime.UtcNow;
        pedido.Status = "Confirmado";

        _context.Pedidos.Add(pedido);

        await _context.SaveChangesAsync();

        await _rabbitMqService.PublicarPedidoAsync(pedido);

        return CreatedAtAction(
            nameof(GetPedido),
            new { id = pedido.Id },
            pedido);
    }
}