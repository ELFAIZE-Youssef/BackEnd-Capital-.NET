using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json;

namespace ProfilMS.Models
{
    public class Profil
    {
        public int Id { get; set; }

        public int UserId { get; set; }

        public JsonDocument? DonneesJson { get; set; }

        public int? IdFournisseur { get; set; }

        // --- NEW ---
        public byte[]? Photo { get; set; }            
        public string? PhotoContentType { get; set; }



    }
}
