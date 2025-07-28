using DocumentsMS.Data;
using DocumentsMS.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();

// DB context
builder.Services.AddDbContext<DocumentsDbContext>(opt =>
    opt.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// service
builder.Services.AddScoped<IDocumentService, DocumentService>();

// === CORS (ajout minimal) ===
const string AllowAngularClient = "AllowAngularClient";
builder.Services.AddCors(options =>
{
    options.AddPolicy(AllowAngularClient, policy =>
    {
        policy.WithOrigins(
                "http://localhost:4200",   // Angular ng serve
                "https://localhost:4200",  // si Angular tourne en https
                "http://localhost:4300"    // (optionnel) autre port dev
            )
            .AllowAnyHeader()
            .AllowAnyMethod();
        // .AllowCredentials(); // active seulement si tu envoies des cookies/Authorization cross-site
    });
});

var app = builder.Build();

// === Ordre des middlewares (important) ===
app.UseHttpsRedirection();          // 1) d’abord HTTPS
app.UseCors(AllowAngularClient);    // 2) ensuite CORS

app.MapControllers();               // 3) endpoints
app.Run();
