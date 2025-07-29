using DocumentProcessorService.Repositories;
using DocumentProcessorService.Services;

var builder = WebApplication.CreateBuilder(args);

// Services applicatifs
builder.Services.AddSingleton<FileHelper>();
builder.Services.AddSingleton<PdfTextExtractor>();
builder.Services.AddSingleton<OcrService>();
builder.Services.AddSingleton<OllamaService>();

// Repo en mémoire (comme ProfileRepository)
builder.Services.AddScoped<KbisRepository>();

// CORS (optionnel)
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAngularClient", policy =>
    {
        policy.WithOrigins("http://localhost:4200")
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

// Controllers
builder.Services.AddControllers();

var app = builder.Build();

app.UseHttpsRedirection();
app.UseCors("AllowAngularClient");
app.MapControllers();

app.Run();
