using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NewFeature.Migrations
{
    /// <inheritdoc />
    public partial class OperationsAmountAndNonUniqueDispatchIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_OperationsDispatchRecords_DeliveryDate_RentOrder_BusNumber_Direction",
                table: "OperationsDispatchRecords");

            migrationBuilder.AddColumn<decimal>(
                name: "Amount",
                table: "OperationsDispatchRecords",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_OperationsDispatchRecords_DeliveryDate_RentOrder_BusNumber_Direction",
                table: "OperationsDispatchRecords",
                columns: new[] { "DeliveryDate", "RentOrder", "BusNumber", "Direction" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_OperationsDispatchRecords_DeliveryDate_RentOrder_BusNumber_Direction",
                table: "OperationsDispatchRecords");

            migrationBuilder.DropColumn(
                name: "Amount",
                table: "OperationsDispatchRecords");

            migrationBuilder.CreateIndex(
                name: "IX_OperationsDispatchRecords_DeliveryDate_RentOrder_BusNumber_Direction",
                table: "OperationsDispatchRecords",
                columns: new[] { "DeliveryDate", "RentOrder", "BusNumber", "Direction" },
                unique: true);
        }
    }
}
