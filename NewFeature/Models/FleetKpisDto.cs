using System;
using System.Collections.Generic;

namespace NewFeature.Models
{
    // Rawahel's two "Fleet" KPI workbooks (AX fixed-assets register): one for buses, one for
    // service vehicles. Both are computed the same way from the vehicles of their category that are
    // still in the latest uploaded register; ages and "older than" counts use the AsOf year.
    public class FleetKpisDto
    {
        public DateTime AsOf { get; set; }
        public FleetCategoryKpisDto Buses { get; set; } = new();
        public FleetCategoryKpisDto ServiceVehicles { get; set; } = new();
    }

    public class FleetCategoryKpisDto
    {
        public bool HasData { get; set; }

        public int Vehicles { get; set; }
        public int Assigned { get; set; }
        public int InStorage { get; set; }
        public double UtilisationPercent { get; set; }
        public double AvgAgeYears { get; set; }
        public double AvgKm { get; set; }

        public int Coaches { get; set; }
        public int CityBuses { get; set; }
        public int Coasters { get; set; }
        public int MobileWorkshops { get; set; }
        public int TwoDriverVehicles { get; set; }
        public int OlderThan5Years { get; set; }
        public int OlderThan10Years { get; set; }
        public int Over500kKm { get; set; }

        public int NoKmReading { get; set; }
        public int NoLicensePlate { get; set; }
        public int WithOperatingCard { get; set; }
        public int RecentModels { get; set; }          // model year >= AsOf year - 1
        public int RecentModelsFromYear { get; set; }
        public int VehicleTypes { get; set; }
        public int DriversAssigned { get; set; }
        public int? NewestModelYear { get; set; }
        public int? OldestModelYear { get; set; }

        public List<FleetCountItemDto> StatusSplit { get; set; } = new();
        public List<FleetCountItemDto> ClassSplit { get; set; } = new();
        public List<FleetModelYearDto> ModelYears { get; set; } = new();
        public List<FleetTypeRowDto> Types { get; set; } = new();
    }

    public class FleetCountItemDto
    {
        public string Label { get; set; } = string.Empty;
        public int Count { get; set; }
        public double SharePercentage { get; set; }
    }

    public class FleetModelYearDto
    {
        public int Year { get; set; }
        public int Vehicles { get; set; }
        public int Assigned { get; set; }
        public int InStorage { get; set; }
    }

    public class FleetTypeRowDto
    {
        public string Type { get; set; } = string.Empty;
        public int Vehicles { get; set; }
        public int Assigned { get; set; }
        public int InStorage { get; set; }
        public double AvgKm { get; set; }
    }
}
