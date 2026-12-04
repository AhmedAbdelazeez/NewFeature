using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NewFeature.Migrations
{
    /// <inheritdoc />
    public partial class FleetAxRegisterFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "AssetNumber",
                table: "Vehicles",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "FleetCategory",
                table: "Vehicles",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "HasOperatingCard",
                table: "Vehicles",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "NoLicensePlate",
                table: "Vehicles",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "RemovedFromRegister",
                table: "Vehicles",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "SecondDriverName",
                table: "Vehicles",
                type: "nvarchar(150)",
                maxLength: 150,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SecondResponsibilityCode",
                table: "Vehicles",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AssetNumber",
                table: "Vehicles");

            migrationBuilder.DropColumn(
                name: "FleetCategory",
                table: "Vehicles");

            migrationBuilder.DropColumn(
                name: "HasOperatingCard",
                table: "Vehicles");

            migrationBuilder.DropColumn(
                name: "NoLicensePlate",
                table: "Vehicles");

            migrationBuilder.DropColumn(
                name: "RemovedFromRegister",
                table: "Vehicles");

            migrationBuilder.DropColumn(
                name: "SecondDriverName",
                table: "Vehicles");

            migrationBuilder.DropColumn(
                name: "SecondResponsibilityCode",
                table: "Vehicles");
        }
    }
}
