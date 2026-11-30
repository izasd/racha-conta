using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RachaConta.Api.Migrations
{
    /// <inheritdoc />
    public partial class AdicionarPagamentos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Settlements",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    GroupId = table.Column<Guid>(type: "uuid", nullable: false),
                    DeUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    ParaUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    ValorCentavos = table.Column<long>(type: "bigint", nullable: false),
                    Data = table.Column<DateOnly>(type: "date", nullable: false),
                    CriadoEm = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Settlements", x => x.Id);
                    table.CheckConstraint("CK_Settlements_DeParaDiferentes", "\"DeUserId\" <> \"ParaUserId\"");
                    table.CheckConstraint("CK_Settlements_ValorCentavos", "\"ValorCentavos\" > 0");
                    table.ForeignKey(
                        name: "FK_Settlements_Groups_GroupId",
                        column: x => x.GroupId,
                        principalTable: "Groups",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Settlements_Users_DeUserId",
                        column: x => x.DeUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Settlements_Users_ParaUserId",
                        column: x => x.ParaUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Settlements_DeUserId",
                table: "Settlements",
                column: "DeUserId");

            migrationBuilder.CreateIndex(
                name: "IX_Settlements_GroupId_Data",
                table: "Settlements",
                columns: new[] { "GroupId", "Data" });

            migrationBuilder.CreateIndex(
                name: "IX_Settlements_ParaUserId",
                table: "Settlements",
                column: "ParaUserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Settlements");
        }
    }
}
