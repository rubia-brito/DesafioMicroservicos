using Estoque.API.Data;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

// =====================================================
// SERVIÇOS
// =====================================================

builder.Services.AddControllers();

builder.Services.AddDbContext<EstoqueDbContext>(options =>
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
// CONTROLLERS
// =====================================================

app.MapControllers();

// =====================================================
// AUTORIZAÇÃO DOS ENDPOINTS
// =====================================================
//
// Os endpoints públicos continuam protegidos por JWT
// através dos atributos [Authorize] nos controllers.
//
// O endpoint de atualização interna do estoque
// utiliza X-Internal-Api-Key.
//
// =====================================================

app.Run();