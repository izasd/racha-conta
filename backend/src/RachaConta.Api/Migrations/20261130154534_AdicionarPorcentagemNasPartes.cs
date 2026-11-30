using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RachaConta.Api.Migrations
{
    /// <inheritdoc />
    public partial class AdicionarPorcentagemNasPartes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "PontosBase",
                table: "ExpenseShares",
                type: "integer",
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_ExpenseShares_PontosBase",
                table: "ExpenseShares",
                sql: "\"PontosBase\" IS NULL OR \"PontosBase\" BETWEEN 1 AND 10000");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_ExpenseShares_PontosBase",
                table: "ExpenseShares");

            migrationBuilder.DropColumn(
                name: "PontosBase",
                table: "ExpenseShares");
        }
    }
}
