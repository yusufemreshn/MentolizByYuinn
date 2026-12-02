using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Mentoliz.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class DenemeSonucaPuanVeSiraEklendi : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "GenelSira",
                table: "DenemeSonuclari",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "IlSira",
                table: "DenemeSonuclari",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "IlceSira",
                table: "DenemeSonuclari",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "KurumSira",
                table: "DenemeSonuclari",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "Puan",
                table: "DenemeSonuclari",
                type: "TEXT",
                precision: 8,
                scale: 3,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "GenelSira",
                table: "DenemeSonuclari");

            migrationBuilder.DropColumn(
                name: "IlSira",
                table: "DenemeSonuclari");

            migrationBuilder.DropColumn(
                name: "IlceSira",
                table: "DenemeSonuclari");

            migrationBuilder.DropColumn(
                name: "KurumSira",
                table: "DenemeSonuclari");

            migrationBuilder.DropColumn(
                name: "Puan",
                table: "DenemeSonuclari");
        }
    }
}
