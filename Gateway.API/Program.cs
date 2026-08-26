using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

// =====================================================
// SERVIÇOS
// =====================================================

builder.Services.AddControllers();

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
// CLIENTES HTTP
// =====================================================

builder.Services.AddHttpClient("Estoque", client =>
{
    client.BaseAddress = new Uri("http://localhost:5065");
});

builder.Services.AddHttpClient("Vendas", client =>
{
    client.BaseAddress = new Uri("http://localhost:5293");
});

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
// FUNÇÃO AUXILIAR PARA REPASSAR O JWT
// =====================================================

static void AdicionarToken(
    HttpContext context,
    HttpRequestMessage request)
{
    var authorization =
        context.Request.Headers.Authorization.ToString();

    if (!string.IsNullOrWhiteSpace(authorization))
    {
        request.Headers.TryAddWithoutValidation(
            "Authorization",
            authorization);
    }
}

// =====================================================
// GATEWAY -> ESTOQUE
// =====================================================

// GET /api/Produtos
app.MapGet("/api/Produtos", async (
    HttpContext context,
    IHttpClientFactory factory) =>
{
    var client = factory.CreateClient("Estoque");

    var request = new HttpRequestMessage(
        HttpMethod.Get,
        "/api/Produtos");

    AdicionarToken(context, request);

    var response = await client.SendAsync(request);

    var content =
        await response.Content.ReadAsStringAsync();

    return Results.Content(
        content,
        "application/json",
        statusCode: (int)response.StatusCode
    );
})
.RequireAuthorization();

// GET /api/Produtos/{id}
app.MapGet("/api/Produtos/{id:int}", async (
    int id,
    HttpContext context,
    IHttpClientFactory factory) =>
{
    var client = factory.CreateClient("Estoque");

    var request = new HttpRequestMessage(
        HttpMethod.Get,
        $"/api/Produtos/{id}");

    AdicionarToken(context, request);

    var response = await client.SendAsync(request);

    var content =
        await response.Content.ReadAsStringAsync();

    return Results.Content(
        content,
        "application/json",
        statusCode: (int)response.StatusCode
    );
})
.RequireAuthorization();

// =====================================================
// GATEWAY -> VENDAS
// =====================================================

// GET /api/Pedidos
app.MapGet("/api/Pedidos", async (
    HttpContext context,
    IHttpClientFactory factory) =>
{
    var client = factory.CreateClient("Vendas");

    var request = new HttpRequestMessage(
        HttpMethod.Get,
        "/api/Pedidos");

    AdicionarToken(context, request);

    var response = await client.SendAsync(request);

    var content =
        await response.Content.ReadAsStringAsync();

    return Results.Content(
        content,
        "application/json",
        statusCode: (int)response.StatusCode
    );
})
.RequireAuthorization();

// GET /api/Pedidos/{id}
app.MapGet("/api/Pedidos/{id:int}", async (
    int id,
    HttpContext context,
    IHttpClientFactory factory) =>
{
    var client = factory.CreateClient("Vendas");

    var request = new HttpRequestMessage(
        HttpMethod.Get,
        $"/api/Pedidos/{id}");

    AdicionarToken(context, request);

    var response = await client.SendAsync(request);

    var content =
        await response.Content.ReadAsStringAsync();

    return Results.Content(
        content,
        "application/json",
        statusCode: (int)response.StatusCode
    );
})
.RequireAuthorization();

// POST /api/Pedidos
app.MapPost("/api/Pedidos", async (
    HttpContext context,
    IHttpClientFactory factory) =>
{
    var client = factory.CreateClient("Vendas");

    var body =
        await new StreamReader(
            context.Request.Body).ReadToEndAsync();

    var request = new HttpRequestMessage(
        HttpMethod.Post,
        "/api/Pedidos");

    request.Content = new StringContent(
        body,
        Encoding.UTF8,
        "application/json");

    AdicionarToken(context, request);

    var response = await client.SendAsync(request);

    var responseContent =
        await response.Content.ReadAsStringAsync();

    return Results.Content(
        responseContent,
        "application/json",
        statusCode: (int)response.StatusCode
    );
})
.RequireAuthorization();

app.Run();