using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CraMicroService.Migrations
{
    /// <inheritdoc />
    public partial class estSigner : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "EstSigner",
                table: "Crats",
                type: "bit",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "EstSigner",
                table: "Crats");
        }
    }
}
