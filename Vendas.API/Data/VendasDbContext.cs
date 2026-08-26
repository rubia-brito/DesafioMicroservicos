using Microsoft.EntityFrameworkCore;
using Vendas.API.Models;

namespace Vendas.API.Data;

public class VendasDbContext : DbContext
{
    public VendasDbContext(DbContextOptions<VendasDbContext> options)
        : base(options)
    {
    }

    public DbSet<Pedido> Pedidos => Set<Pedido>();
}