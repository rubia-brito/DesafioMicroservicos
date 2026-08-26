using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using Vendas.API.Consumers;
using Vendas.API.Data;
using Vendas.API.Services;

var builder = WebApplication.CreateBuilder(args);

// =====================================================
// SERVIÇOS
// =====================================================

builder.Services.AddControllers();

builder.Services.AddHttpContextAccessor();

builder.Services.AddDbContext<VendasDbContext>(options =>
    options.UseSqlite(
        builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddOpenApi();

// =====================================================
// AUTENTICAÇÃO JWT
// =====================================================

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,

            ValidIssuer = "DesafioMicroservicos",
            ValidAudience = "DesafioMicroservicos",

            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(
                    "chave-super-secreta-desafio-microservicos-2026"))
        };
    });

builder.Services.AddAuthorization();

// =====================================================
// COMUNICAÇÃO COM ESTOQUE
// =====================================================

builder.Services.AddHttpClient<EstoqueService>(client =>
{
    client.BaseAddress = new Uri("http://localhost:5065/");
});

// =====================================================
// RABBITMQ
// =====================================================

builder.Services.AddScoped<RabbitMqService>();

builder.Services.AddHostedService<PedidoCriadoConsumer>();

// =====================================================
// CONSTRUÇÃO DA APLICAÇÃO
// =====================================================

var app = builder.Build();

// =====================================================
// OPENAPI
// =====================================================

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

// =====================================================
// AUTENTICAÇÃO E AUTORIZAÇÃO
// =====================================================

app.UseAuthentication();
app.UseAuthorization();

// =====================================================
// HTTPS
// =====================================================

app.UseHttpsRedirection();

// =====================================================
// CONTROLLERS
// =====================================================

app.MapControllers()
   .RequireAuthorization();

app.Run();