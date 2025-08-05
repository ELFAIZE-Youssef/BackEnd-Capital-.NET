using ContratMS.Data;
using ContratMS.Services;
using DinkToPdf;
using DinkToPdf.Contracts;
using Microsoft.EntityFrameworkCore;
using System.Runtime.InteropServices;

// ─────────────────────────────────────
// 📥 Chargement de la librairie native (libwkhtmltox.dll)
var wkhtmltoxPath = Path.Combine(Directory.GetCurrentDirectory(), "Libs", "libwkhtmltox.dll");
if (!File.Exists(wkhtmltoxPath))
{
    throw new FileNotFoundException("Le fichier libwkhtmltox.dll est introuvable.", wkhtmltoxPath);
}

var context = new CustomAssemblyLoadContext();
context.LoadUnmanagedLibrary(wkhtmltoxPath);

// ─────────────────────────────────────
// 🌱 Builder & Configuration
var builder = WebApplication.CreateBuilder(args);

// ─────────────────────────────────────
// 🔌 Base de données
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// ─────────────────────────────────────
// 🌐 HttpClients pour microservices
builder.Services.AddHttpClient("ClientMS", client =>
    client.BaseAddress = new Uri("https://localhost:7196/"));

builder.Services.AddHttpClient("Fournisseur", client =>
    client.BaseAddress = new Uri("https://localhost:7285/"));

builder.Services.AddHttpClient("MissionMS", client =>
    client.BaseAddress = new Uri("https://localhost:7107/"));

builder.Services.AddHttpClient("ProfilMS", client =>
    client.BaseAddress = new Uri("https://localhost:7079/"));

// ─────────────────────────────────────
// 📄 Services métier
builder.Services.AddTransient<IContratGenerator, ContratGenerator>();
builder.Services.AddScoped<IPdfService, PdfService>();
builder.Services.AddSingleton(typeof(IConverter), new SynchronizedConverter(new PdfTools()));

// ─────────────────────────────────────
// 🌐 API Controllers, Swagger, CORS
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

// ─────────────────────────────────────
// 🚀 App
var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors("AllowAll");
app.UseAuthorization();
app.MapControllers();

app.Run();
