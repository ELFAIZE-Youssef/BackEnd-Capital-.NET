using CvExtractionService.Repositories;
using CvExtractionService.Services;

var builder = WebApplication.CreateBuilder(args);

// Injection des services (singleton pour helpers, scoped pour repository)
builder.Services.AddSingleton<FileHelper>();
builder.Services.AddSingleton<PdfTextExtractor>();
builder.Services.AddSingleton<OcrService>();
builder.Services.AddSingleton<OllamaService>();
builder.Services.AddScoped<ProfileRepository>();
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAngularClient", policy =>
    {
        policy.WithOrigins("http://localhost:4200")
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});
// Ajout des contrôleurs
builder.Services.AddControllers();

var app = builder.Build();

app.UseHttpsRedirection();
app.UseCors("AllowAngularClient");

app.MapControllers();

app.Run();
