using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ContratMS.Migrations
{
    /// <inheritdoc />
    public partial class AddPathToContrat : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CheminFichier",
                table: "Contrats",
                type: "nvarchar(max)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CheminFichier",
                table: "Contrats");
        }
    }
}
