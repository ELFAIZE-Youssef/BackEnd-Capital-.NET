using Microsoft.EntityFrameworkCore;
using ProfilMS.Data;
using ProfilMS.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddControllers(options =>
{
    options.ReturnHttpNotAcceptable = false;   // ✅
});
builder.Services.AddEndpointsApiExplorer();

builder.Services.AddSingleton<IAppBranding, AppBranding>();
builder.Services.AddScoped<ICvPdfRenderer, CvPdfRenderer>();
builder.Services.AddSwaggerGen();
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAngular",
        policy => policy
            .WithOrigins("http://localhost:4200")
            .AllowAnyHeader()
            .AllowAnyMethod()
    );
});



// Mes services
builder.Services.AddHttpClient("ollama", c =>
{
    c.BaseAddress = new Uri("http://localhost:11434/"); 
    c.Timeout = TimeSpan.FromMinutes(5);
});

builder.Services.AddScoped<ProfileMatchingService>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseAuthorization();
app.UseCors("AllowAngular");
app.MapControllers();

app.Run();
