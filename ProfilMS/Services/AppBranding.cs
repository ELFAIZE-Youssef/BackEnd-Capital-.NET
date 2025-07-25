using Microsoft.Extensions.Configuration;
using Microsoft.AspNetCore.Hosting;

namespace ProfilMS.Services
{
    public interface IAppBranding
    {
        byte[]? Logo { get; }
        string? CompanyName { get; }   // optionnel, si tu veux l’afficher plus tard
    }

    public sealed class AppBranding : IAppBranding
    {
        public byte[]? Logo { get; }
        public string? CompanyName { get; }

        public AppBranding(IWebHostEnvironment env, IConfiguration cfg)
        {
            CompanyName = cfg["Branding:CompanyName"];

            // Chemin configurable (appsettings)
            var relPath = cfg["Branding:LogoPath"] ?? "wwwroot/img/logo.png";
            var fullPath = System.IO.Path.Combine(env.ContentRootPath, relPath);

            if (System.IO.File.Exists(fullPath))
                Logo = System.IO.File.ReadAllBytes(fullPath);
        }
    }
}
