using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NewFeature.Migrations
{
    /// <inheritdoc />
    public partial class MaintenanceAxPartLines : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "MaintenancePartLines",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ObjectCode = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    ObjectName = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    ObjectType = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    WorkOrder = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Date = table.Column<DateTime>(type: "date", nullable: false),
                    ActualKm = table.Column<decimal>(type: "decimal(18,1)", precision: 18, scale: 1, nullable: true),
                    Category = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    FaultType = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    ItemNumber = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    ItemName = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                    ItemName2 = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                    Quantity = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false),
                    ProductionPool = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    JournalType = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    ItemGroup = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    CostValue = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: true),
                    UserId = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    StartsWorkOrder = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MaintenancePartLines", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_MaintenancePartLines_Date",
                table: "MaintenancePartLines",
                column: "Date");

            migrationBuilder.CreateIndex(
                name: "IX_MaintenancePartLines_ObjectCode",
                table: "MaintenancePartLines",
                column: "ObjectCode");

            migrationBuilder.CreateIndex(
                name: "IX_MaintenancePartLines_WorkOrder",
                table: "MaintenancePartLines",
                column: "WorkOrder");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "MaintenancePartLines");
        }
    }
}
