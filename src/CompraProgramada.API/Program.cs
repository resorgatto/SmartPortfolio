using System.Reflection;
using CompraProgramada.Application.Services;
using CompraProgramada.Domain.Interfaces;
using CompraProgramada.Infrastructure.Data;
using CompraProgramada.Infrastructure.Repositories;
using CompraProgramada.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

// ===== MySQL + Entity Framework Core =====
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? "Server=localhost;Port=3306;Database=compra_programada;User=app_user;Password=app_password;";

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseMySql(connectionString, ServerVersion.AutoDetect(connectionString)));

// ===== Repositories =====
builder.Services.AddScoped<IClienteRepository, ClienteRepository>();
builder.Services.AddScoped<IContaGraficaRepository, ContaGraficaRepository>();
builder.Services.AddScoped<ICestaRepository, CestaRepository>();
builder.Services.AddScoped<ICustodiaRepository, CustodiaRepository>();
builder.Services.AddScoped<IOrdemCompraRepository, OrdemCompraRepository>();
builder.Services.AddScoped<IDistribuicaoRepository, DistribuicaoRepository>();
builder.Services.AddScoped<IHistoricoAporteRepository, HistoricoAporteRepository>();

// ===== Infrastructure Services =====
builder.Services.AddSingleton<ICotahistParser, CotahistParser>();
builder.Services.AddSingleton<IKafkaProducer, KafkaProducerService>();

// ===== Application Services =====
builder.Services.AddScoped<ClienteService>(sp =>
{
    var pastaCotacoes = Path.Combine(builder.Environment.ContentRootPath, "..", "..", "cotacoes");
    return new ClienteService(
        sp.GetRequiredService<IClienteRepository>(),
        sp.GetRequiredService<IContaGraficaRepository>(),
        sp.GetRequiredService<ICustodiaRepository>(),
        sp.GetRequiredService<IHistoricoAporteRepository>(),
        sp.GetRequiredService<ICotahistParser>(),
        pastaCotacoes);
});

builder.Services.AddScoped<RebalanceamentoService>(sp =>
{
    var pastaCotacoes = Path.Combine(builder.Environment.ContentRootPath, "..", "..", "cotacoes");
    return new RebalanceamentoService(
        sp.GetRequiredService<IClienteRepository>(),
        sp.GetRequiredService<ICustodiaRepository>(),
        sp.GetRequiredService<IContaGraficaRepository>(),
        sp.GetRequiredService<ICotahistParser>(),
        sp.GetRequiredService<IKafkaProducer>(),
        sp.GetRequiredService<ILogger<RebalanceamentoService>>(),
        pastaCotacoes);
});

builder.Services.AddScoped<CestaService>(sp =>
{
    var pastaCotacoes = Path.Combine(builder.Environment.ContentRootPath, "..", "..", "cotacoes");
    return new CestaService(
        sp.GetRequiredService<ICestaRepository>(),
        sp.GetRequiredService<ICotahistParser>(),
        sp.GetRequiredService<RebalanceamentoService>(),
        pastaCotacoes);
});

builder.Services.AddScoped<MotorCompraService>(sp =>
{
    var pastaCotacoes = Path.Combine(builder.Environment.ContentRootPath, "..", "..", "cotacoes");
    return new MotorCompraService(
        sp.GetRequiredService<IClienteRepository>(),
        sp.GetRequiredService<ICestaRepository>(),
        sp.GetRequiredService<IContaGraficaRepository>(),
        sp.GetRequiredService<ICustodiaRepository>(),
        sp.GetRequiredService<IOrdemCompraRepository>(),
        sp.GetRequiredService<IDistribuicaoRepository>(),
        sp.GetRequiredService<IHistoricoAporteRepository>(),
        sp.GetRequiredService<ICotahistParser>(),
        sp.GetRequiredService<IKafkaProducer>(),
        sp.GetRequiredService<ILogger<MotorCompraService>>(),
        pastaCotacoes);
});

// ===== Controllers + Swagger =====
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.PropertyNamingPolicy =
            System.Text.Json.JsonNamingPolicy.CamelCase;
    });

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "SmartPortfolio - Compra Programada de Ações",
        Version = "v1",
        Description = "Sistema de Compra Programada de Ações com carteira recomendada Top Five, " +
                      "distribuição proporcional, cálculo de IR e integração Kafka.",
        Contact = new OpenApiContact
        {
            Name = "SmartPortfolio",
        }
    });

    var xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
    if (File.Exists(xmlPath))
        c.IncludeXmlComments(xmlPath);
});

// ===== CORS =====
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader();
    });
});

var app = builder.Build();

// ===== Middleware Pipeline =====
app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "Compra Programada API v1");
    c.RoutePrefix = "swagger";
});

app.UseCors();
app.UseAuthorization();
app.MapControllers();

// ===== Auto-migrate database on startup =====
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.Migrate();
}

app.Run();

// Make Program accessible for integration tests
public partial class Program { }
