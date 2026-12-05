using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NewFeature.Migrations
{
    /// <inheritdoc />
    public partial class WarehouseAxStockLines : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "WarehouseStockLines",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ItemNumber = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    ItemGroup = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    ItemNameEn = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    ItemNameAr = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    Warehouse = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    WarehouseGroup = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    Quantity = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false),
                    UnitPrice = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    CostAmount = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false),
                    AuditDate = table.Column<DateTime>(type: "date", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WarehouseStockLines", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_WarehouseStockLines_AuditDate_Warehouse",
                table: "WarehouseStockLines",
                columns: new[] { "AuditDate", "Warehouse" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "WarehouseStockLines");
        }
    }
}
