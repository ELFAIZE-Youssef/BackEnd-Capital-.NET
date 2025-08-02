using Microsoft.EntityFrameworkCore;
using MissionMS.Models;
using System.Collections.Generic;

namespace MissionMS.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options) { }

        public DbSet<ClientProfil> ClientProfils { get; set; }
    }
}
