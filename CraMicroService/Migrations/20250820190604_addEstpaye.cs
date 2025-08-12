using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CraMicroService.Migrations
{
    /// <inheritdoc />
    public partial class addEstpaye : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "EstPaye",
                table: "Crats",
                type: "bit",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "EstPaye",
                table: "Crats");
        }
    }
}
