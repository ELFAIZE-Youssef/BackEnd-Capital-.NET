using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CraMicroService.Migrations
{
    /// <inheritdoc />
    public partial class cratJOUR : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CratJours",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CratId = table.Column<long>(type: "bigint", nullable: false),
                    Date = table.Column<DateTime>(type: "datetime2", nullable: false),
                    JourSemaine = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Am = table.Column<bool>(type: "bit", nullable: false),
                    Pm = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CratJours", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CratJours_Crats_CratId",
                        column: x => x.CratId,
                        principalTable: "Crats",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CratJours_CratId",
                table: "CratJours",
                column: "CratId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CratJours");
        }
    }
}
