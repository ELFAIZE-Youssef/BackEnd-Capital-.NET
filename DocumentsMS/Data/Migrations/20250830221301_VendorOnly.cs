using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DocumentsMS.Data.Migrations
{
    /// <inheritdoc />
    public partial class VendorOnly : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // 0) (Sécurité) Si la contrainte XOR existe, on la supprime
            migrationBuilder.DropCheckConstraint(
                name: "CK_Doc_ExactlyOneParty",
                table: "Documents");

            // 1) Nettoyage éventuel des données incohérentes AVANT le NOT NULL
            //    - Ici je supprime les lignes "client" si elles existent encore.
            //    - Si tu les as déjà supprimées manuellement, cette ligne ne fera rien.
            migrationBuilder.Sql("DELETE FROM dbo.Documents WHERE ClientId IS NOT NULL;");

            // 2) Supprimer la colonne ClientId
            migrationBuilder.DropColumn(
                name: "ClientId",
                table: "Documents");

            // 3) Rendre VendorId NOT NULL (sans valeur par défaut)
            migrationBuilder.AlterColumn<int>(
                name: "VendorId",
                table: "Documents",
                type: "int",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            // 4) (Optionnel) S'assurer que la contrainte Type est bien présente
            migrationBuilder.Sql(@"
IF NOT EXISTS (
    SELECT 1 FROM sys.check_constraints 
    WHERE name = 'CK_Doc_Type' AND parent_object_id = OBJECT_ID('dbo.Documents')
)
ALTER TABLE dbo.Documents WITH NOCHECK 
ADD CONSTRAINT CK_Doc_Type CHECK (Type IN ('Fiscal','Social'));
");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Revenir en arrière

            // 1) VendorId redevient nullable
            migrationBuilder.AlterColumn<int>(
                name: "VendorId",
                table: "Documents",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            // 2) Réintroduire ClientId nullable
            migrationBuilder.AddColumn<int>(
                name: "ClientId",
                table: "Documents",
                type: "int",
                nullable: true);

            // 3) Recréer la contrainte XOR d'origine
            migrationBuilder.AddCheckConstraint(
                name: "CK_Doc_ExactlyOneParty",
                table: "Documents",
                sql: "( (ClientId IS NOT NULL AND VendorId IS NULL) OR (ClientId IS NULL AND VendorId IS NOT NULL) )");
        }
    }
}
