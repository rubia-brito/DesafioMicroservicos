namespace Vendas.API.Models;

public class Pedido
{
    public int Id { get; set; }

    public int ProdutoId { get; set; }

    public int Quantidade { get; set; }

    public decimal ValorTotal { get; set; }

    public DateTime DataPedido { get; set; }

    public string Status { get; set; } = "Pendente";
}