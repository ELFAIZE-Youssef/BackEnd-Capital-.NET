using FacturationMS.Data;
using FacturationMS.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using Microsoft.Net.Http.Headers;
using QuestPDF.Infrastructure;
using System.Net.Http.Headers;
using static FacturationMS.Services.FacturationService;

var builder = WebApplication.CreateBuilder(args);

// Ici, on indique qu'on a droit à la licence Community
QuestPDF.Settings.License = LicenseType.Community;

// 1. EF Core / SQL Server
builder.Services.AddDbContext<FacturationDbContext>(opt =>
    opt.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection"))
);

builder.Services.Configure<CompanyOptions>(builder.Configuration.GetSection("Company"));
builder.Services.AddScoped<IFacturationService, FacturationService>();


// 2. Votre service métier
builder.Services.AddScoped<IFacturationService, FacturationService>();

// 3. HttpClientFactory vers CraMicroService (port réel HTTPS 9443)
builder.Services.AddHttpClient("CraApi", client =>
{
    client.BaseAddress = new Uri(builder.Configuration["Services:CraApi"]);
    client.DefaultRequestHeaders
          .Add(HeaderNames.Accept, "application/json");
});
// CLIENT MS
builder.Services.AddHttpClient("ClientApi", c =>
{
    c.BaseAddress = new Uri(builder.Configuration["Services:ClientApi"]!);
    c.DefaultRequestHeaders.Accept.Add(
        new MediaTypeWithQualityHeaderValue("application/json"));
});

builder.Services.AddHttpClient("VendorApi", c =>
{
    c.BaseAddress = new Uri(builder.Configuration["Services:VendorApi"]!); // ex: https://localhost:7xxx/
    c.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
});


// 4. CORS (changez l’origine en fonction de votre front)
builder.Services.AddCors(o => o.AddPolicy("AllowAll", policy =>
{
    policy.AllowAnyHeader()
          .AllowAnyMethod()
          .AllowAnyOrigin();
}));

// 5. Authentification JWT
builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.RequireHttpsMetadata = true;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidAudience = builder.Configuration["Jwt:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(
                                         Encoding.UTF8.GetBytes(
                                           builder.Configuration["Jwt:Key"]))
        };
    });

// 6. MVC / Controllers
builder.Services.AddControllers();

var app = builder.Build();

// 7. Pipeline
app.UseHttpsRedirection();

// Appliquez CORS **avant** Auth/Navigateurs
app.UseCors("AllowAll");

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
