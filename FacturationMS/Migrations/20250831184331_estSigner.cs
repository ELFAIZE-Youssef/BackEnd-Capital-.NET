using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FacturationMS.Migrations
{
    /// <inheritdoc />
    public partial class estSigner : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "EstSigner",
                table: "Factures",
                type: "bit",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "EstSigner",
                table: "Factures");
        }
    }
}
