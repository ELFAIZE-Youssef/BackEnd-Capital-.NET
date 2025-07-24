using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProfilMS.Migrations
{
    /// <inheritdoc />
    public partial class AddProfilPhoto : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<byte[]>(
                name: "Photo",
                table: "Profils",
                type: "varbinary(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PhotoContentType",
                table: "Profils",
                type: "nvarchar(max)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Photo",
                table: "Profils");

            migrationBuilder.DropColumn(
                name: "PhotoContentType",
                table: "Profils");
        }
    }
}
