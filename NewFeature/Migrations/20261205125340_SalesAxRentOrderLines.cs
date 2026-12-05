using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NewFeature.Migrations
{
    /// <inheritdoc />
    public partial class SalesAxRentOrderLines : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "SalesOrderLines",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DeliveryDate = table.Column<DateTime>(type: "date", nullable: false),
                    RentOrderNo = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    CustomerCode = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    CustomerName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    Direction = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    DirectionName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    Adult = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: true),
                    Quantity = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false),
                    CompletedBuses = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    LineStatus = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    SalesPool = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SalesOrderLines", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SalesOrderLines_CustomerCode",
                table: "SalesOrderLines",
                column: "CustomerCode");

            migrationBuilder.CreateIndex(
                name: "IX_SalesOrderLines_DeliveryDate",
                table: "SalesOrderLines",
                column: "DeliveryDate");

            migrationBuilder.CreateIndex(
                name: "IX_SalesOrderLines_RentOrderNo",
                table: "SalesOrderLines",
                column: "RentOrderNo");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SalesOrderLines");
        }
    }
}
