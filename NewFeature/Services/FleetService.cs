using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using NewFeature.Models;
using NewFeature.Services.ExcelImport;
using NewFeature.Services.Repositories;

namespace NewFeature.Services
{
    public class FleetService : IFleetService
    {
        private readonly IRepository<Vehicle> _vehicleRepository;
        private readonly IRepository<Models.Route> _routeRepository;
        private readonly IRepository<Trip> _tripRepository;
        private readonly IRepository<Project> _projectRepository;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly ILogger<FleetService> _logger;
        private readonly ApplicationDbContext _context;

        public FleetService(
            IRepository<Vehicle> vehicleRepository,
            IRepository<Models.Route> routeRepository,
            IRepository<Trip> tripRepository,
            IRepository<Project> projectRepository,
            UserManager<ApplicationUser> userManager,
            IHttpContextAccessor httpContextAccessor,
            ILogger<FleetService> logger,
            ApplicationDbContext context)
        {
            _vehicleRepository = vehicleRepository;
            _routeRepository = routeRepository;
            _tripRepository = tripRepository;
            _projectRepository = projectRepository;
            _userManager = userManager;
            _httpContextAccessor = httpContextAccessor;
            _logger = logger;
            _context = context;
        }

        private bool IsArabic()
        {
            var context = _httpContextAccessor.HttpContext;
            if (context != null)
            {
                if (context.Request.Headers.TryGetValue("Accept-Language", out var lang))
                {
                    if (lang.ToString().ToLower().Contains("ar")) return true;
                }
                if (context.Request.Headers.TryGetValue("X-Language", out var xLang))
                {
                    if (xLang.ToString().ToLower().Contains("ar")) return true;
                }
            }
            return false;
        }

        #region Vehicles CRUD
        private static VehicleDto MapVehicleToDto(Vehicle v) => new()
        {
            Id = v.Id,
            BusNumber = v.BusNumber,
            LicensePlate = v.LicensePlate,
            Make = v.Make,
            Model = v.Model,
            Year = v.Year,
            Capacity = v.Capacity,
            Status = v.Status,
            Mileage = v.Mileage,
            ChassisNumber = v.ChassisNumber,
            BusTypeCode = v.BusTypeCode,
            HasAirConditioning = v.HasAirConditioning,
            MaxKilometers = v.MaxKilometers,
            IsInStorage = v.IsInStorage,
            ResponsibilityCode = v.ResponsibilityCode,
            ResponsibleEmployeeName = v.ResponsibleEmployeeName,
            AssetNumber = v.AssetNumber,
            FleetCategory = v.FleetCategory,
            RemovedFromRegister = v.RemovedFromRegister,
            NoLicensePlate = v.NoLicensePlate,
            HasOperatingCard = v.HasOperatingCard,
            SecondResponsibilityCode = v.SecondResponsibilityCode,
            SecondDriverName = v.SecondDriverName
        };

        public async Task<IEnumerable<VehicleDto>> GetAllVehiclesAsync()
        {
            var vehicles = await _vehicleRepository.GetAllAsync();
            return vehicles.OrderByDescending(v => v.Id).Select(MapVehicleToDto).ToList();
        }

        // Backs the Vehicles management page's table. The underlying IRepository<Vehicle> only
        // exposes GetAllAsync() (no IQueryable), so - matching how this method's caller was going
        // to use it anyway - we materialize once and page/search in memory; at ~700 rows that's
        // trivial and keeps this change scoped to FleetService instead of touching the shared
        // repository abstraction other departments also depend on.
        public async Task<PagedResultDto<VehicleDto>> GetVehiclesPagedAsync(int page, int pageSize, string? search)
        {
            if (page < 1) page = 1;
            if (pageSize < 1) pageSize = 20;
            if (pageSize > 200) pageSize = 200;

            var vehicles = (await _vehicleRepository.GetAllAsync()).AsEnumerable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();
                vehicles = vehicles.Where(v =>
                    Contains(v.LicensePlate, term) ||
                    Contains(v.BusNumber, term) ||
                    Contains(v.AssetNumber, term) ||
                    Contains(v.SecondDriverName, term) ||
                    Contains(v.Make, term) ||
                    Contains(v.Model, term) ||
                    Contains(v.ChassisNumber, term) ||
                    Contains(v.BusTypeCode, term) ||
                    Contains(v.ResponsibilityCode, term) ||
                    Contains(v.ResponsibleEmployeeName, term) ||
                    Contains(v.Status.ToString(), term));
            }

            var ordered = vehicles.OrderByDescending(v => v.Id).ToList();
            var totalCount = ordered.Count;

            var items = ordered
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(MapVehicleToDto)
                .ToList();

            return new PagedResultDto<VehicleDto>
            {
                Items = items,
                TotalCount = totalCount,
                Page = page,
                PageSize = pageSize
            };
        }

        private static bool Contains(string? haystack, string term) =>
            !string.IsNullOrEmpty(haystack) && haystack.IndexOf(term, System.StringComparison.OrdinalIgnoreCase) >= 0;

        public async Task<VehicleDto?> GetVehicleByIdAsync(int id)
        {
            var v = await _vehicleRepository.GetByIdAsync(id);
            if (v == null) return null;

            return MapVehicleToDto(v);
        }

        public async Task<VehicleDto> CreateVehicleAsync(VehicleDto dto)
        {
            var vehicle = new Vehicle
            {
                BusNumber = dto.BusNumber,
                LicensePlate = dto.LicensePlate,
                Make = dto.Make,
                Model = dto.Model,
                Year = dto.Year,
                Capacity = dto.Capacity,
                Status = dto.Status,
                Mileage = dto.Mileage,
                ChassisNumber = dto.ChassisNumber,
                BusTypeCode = dto.BusTypeCode,
                HasAirConditioning = dto.HasAirConditioning,
                MaxKilometers = dto.MaxKilometers,
                IsInStorage = dto.IsInStorage,
                ResponsibilityCode = dto.ResponsibilityCode,
                ResponsibleEmployeeName = dto.ResponsibleEmployeeName
            };

            await _vehicleRepository.AddAsync(vehicle);
            await _vehicleRepository.SaveChangesAsync();

            dto.Id = vehicle.Id;
            return dto;
        }

        public async Task<bool> UpdateVehicleAsync(VehicleDto dto)
        {
            var vehicle = await _vehicleRepository.GetByIdAsync(dto.Id);
            if (vehicle == null) return false;

            vehicle.BusNumber = dto.BusNumber;
            vehicle.LicensePlate = dto.LicensePlate;
            vehicle.Make = dto.Make;
            vehicle.Model = dto.Model;
            vehicle.Year = dto.Year;
            vehicle.Capacity = dto.Capacity;
            vehicle.Status = dto.Status;
            vehicle.Mileage = dto.Mileage;
            vehicle.ChassisNumber = dto.ChassisNumber;
            vehicle.BusTypeCode = dto.BusTypeCode;
            vehicle.HasAirConditioning = dto.HasAirConditioning;
            vehicle.MaxKilometers = dto.MaxKilometers;
            vehicle.IsInStorage = dto.IsInStorage;
            vehicle.ResponsibilityCode = dto.ResponsibilityCode;
            vehicle.ResponsibleEmployeeName = dto.ResponsibleEmployeeName;

            await _vehicleRepository.UpdateAsync(vehicle);
            await _vehicleRepository.SaveChangesAsync();
            return true;
        }

        public async Task<bool> DeleteVehicleAsync(int id)
        {
            var vehicle = await _vehicleRepository.GetByIdAsync(id);
            if (vehicle == null) return false;

            await _vehicleRepository.DeleteAsync(vehicle);
            await _vehicleRepository.SaveChangesAsync();
            return true;
        }
        #endregion

        #region Routes CRUD
        public async Task<IEnumerable<RouteDto>> GetAllRoutesAsync()
        {
            var routes = await _routeRepository.GetAllAsync();
            var isAr = IsArabic();
            return routes.OrderByDescending(r => r.Id).Select(r => new RouteDto
            {
                Id = r.Id,
                Code = r.Code ?? string.Empty,
                NameEn = r.NameEn,
                NameAr = r.NameAr,
                StartLocationEn = r.StartLocationEn,
                StartLocationAr = r.StartLocationAr,
                EndLocationEn = r.EndLocationEn,
                EndLocationAr = r.EndLocationAr,
                DistanceKm = r.DistanceKm,
                Name = isAr ? r.NameAr : r.NameEn,
                StartLocation = isAr ? r.StartLocationAr : r.StartLocationEn,
                EndLocation = isAr ? r.EndLocationAr : r.EndLocationEn
            }).ToList();
        }

        // Backs the Routes management page's table. Materializes once via the existing
        // repository call, then filters/orders/pages in memory - matching
        // GetVehiclesPagedAsync's house style above.
        public async Task<PagedResultDto<RouteDto>> GetRoutesPagedAsync(int page, int pageSize, string? search)
        {
            if (page < 1) page = 1;
            if (pageSize < 1) pageSize = 20;
            if (pageSize > 200) pageSize = 200;

            var routes = (await _routeRepository.GetAllAsync()).AsEnumerable();
            var isAr = IsArabic();

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();
                routes = routes.Where(r =>
                    Contains(r.Code ?? string.Empty, term) ||
                    Contains(r.NameEn, term) ||
                    Contains(r.NameAr, term) ||
                    Contains(r.StartLocationEn, term) ||
                    Contains(r.StartLocationAr, term) ||
                    Contains(r.EndLocationEn, term) ||
                    Contains(r.EndLocationAr, term));
            }

            var ordered = routes.OrderByDescending(r => r.Id).ToList();
            var totalCount = ordered.Count;

            var items = ordered
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(r => new RouteDto
                {
                    Id = r.Id,
                    Code = r.Code ?? string.Empty,
                    NameEn = r.NameEn,
                    NameAr = r.NameAr,
                    StartLocationEn = r.StartLocationEn,
                    StartLocationAr = r.StartLocationAr,
                    EndLocationEn = r.EndLocationEn,
                    EndLocationAr = r.EndLocationAr,
                    DistanceKm = r.DistanceKm,
                    Name = isAr ? r.NameAr : r.NameEn,
                    StartLocation = isAr ? r.StartLocationAr : r.StartLocationEn,
                    EndLocation = isAr ? r.EndLocationAr : r.EndLocationEn
                })
                .ToList();

            return new PagedResultDto<RouteDto>
            {
                Items = items,
                TotalCount = totalCount,
                Page = page,
                PageSize = pageSize
            };
        }

        public async Task<RouteDto?> GetRouteByIdAsync(int id)
        {
            var r = await _routeRepository.GetByIdAsync(id);
            if (r == null) return null;

            var isAr = IsArabic();
            return new RouteDto
            {
                Id = r.Id,
                Code = r.Code ?? string.Empty,
                NameEn = r.NameEn,
                NameAr = r.NameAr,
                StartLocationEn = r.StartLocationEn,
                StartLocationAr = r.StartLocationAr,
                EndLocationEn = r.EndLocationEn,
                EndLocationAr = r.EndLocationAr,
                DistanceKm = r.DistanceKm,
                Name = isAr ? r.NameAr : r.NameEn,
                StartLocation = isAr ? r.StartLocationAr : r.StartLocationEn,
                EndLocation = isAr ? r.EndLocationAr : r.EndLocationEn
            };
        }

        public async Task<RouteDto> CreateRouteAsync(RouteDto dto)
        {
            var route = new Models.Route
            {
                Code = NormalizeRouteCode(dto.Code),
                NameEn = dto.NameEn,
                NameAr = dto.NameAr,
                StartLocationEn = dto.StartLocationEn?.Trim() ?? string.Empty,
                StartLocationAr = dto.StartLocationAr?.Trim() ?? string.Empty,
                EndLocationEn = dto.EndLocationEn?.Trim() ?? string.Empty,
                EndLocationAr = dto.EndLocationAr?.Trim() ?? string.Empty,
                DistanceKm = dto.DistanceKm
            };

            await _routeRepository.AddAsync(route);
            await _routeRepository.SaveChangesAsync();

            dto.Id = route.Id;
            return dto;
        }

        public async Task<bool> UpdateRouteAsync(RouteDto dto)
        {
            var route = await _routeRepository.GetByIdAsync(dto.Id);
            if (route == null) return false;

            route.Code = NormalizeRouteCode(dto.Code);
            route.NameEn = dto.NameEn;
            route.NameAr = dto.NameAr;
            route.StartLocationEn = dto.StartLocationEn?.Trim() ?? string.Empty;
            route.StartLocationAr = dto.StartLocationAr?.Trim() ?? string.Empty;
            route.EndLocationEn = dto.EndLocationEn?.Trim() ?? string.Empty;
            route.EndLocationAr = dto.EndLocationAr?.Trim() ?? string.Empty;
            route.DistanceKm = dto.DistanceKm;

            await _routeRepository.UpdateAsync(route);
            await _routeRepository.SaveChangesAsync();
            return true;
        }

        // A route code identifies the route everywhere (upload matching, the Operations Direction
        // column), so two routes may never share one - compared trimmed and case-insensitively.
        public async Task<bool> RouteCodeExistsAsync(string code, int? excludeId)
        {
            var normalized = NormalizeRouteCode(code);
            if (normalized == null) return false;
            var routes = await _routeRepository.GetAllAsync();
            return routes.Any(r => r.Id != excludeId &&
                                   string.Equals(NormalizeRouteCode(r.Code), normalized, StringComparison.OrdinalIgnoreCase));
        }

        private static string? NormalizeRouteCode(string? code) =>
            string.IsNullOrWhiteSpace(code) ? null : code.Trim();

        public async Task<bool> DeleteRouteAsync(int id)
        {
            var route = await _routeRepository.GetByIdAsync(id);
            if (route == null) return false;

            await _routeRepository.DeleteAsync(route);
            await _routeRepository.SaveChangesAsync();
            return true;
        }
        #endregion

        #region Trips CRUD
        public async Task<IEnumerable<TripDto>> GetAllTripsAsync()
        {
            var trips = await _tripRepository.GetAllAsync();
            var vehicles = await _vehicleRepository.GetAllAsync();
            var routes = await _routeRepository.GetAllAsync();
            var projects = await _projectRepository.GetAllAsync();
            var drivers = await _userManager.Users.ToListAsync();
            var isAr = IsArabic();

            var vehicleMap = vehicles.ToDictionary(v => v.Id, v => v.LicensePlate);
            var routeMap = routes.ToDictionary(r => r.Id, r => isAr ? r.NameAr : r.NameEn);
            var projectMap = projects.ToDictionary(p => p.Id, p => isAr ? p.NameAr : p.NameEn);
            var driverMap = drivers.ToDictionary(d => d.Id, d => isAr ? d.FullNameAr : d.FullNameEn);

            return trips.OrderByDescending(t => t.Id).Select(t => new TripDto
            {
                Id = t.Id,
                VehicleId = t.VehicleId,
                VehiclePlate = vehicleMap.TryGetValue(t.VehicleId, out var plate) ? plate : "Unknown",
                RouteId = t.RouteId,
                RouteName = routeMap.TryGetValue(t.RouteId, out var routeName) ? routeName : "Unknown",
                DriverId = t.DriverId,
                DriverName = driverMap.TryGetValue(t.DriverId, out var driverName) ? driverName : "Unknown",
                ProjectId = t.ProjectId,
                ProjectName = t.ProjectId.HasValue && projectMap.TryGetValue(t.ProjectId.Value, out var projName) ? projName : "None",
                ScheduledDeparture = t.ScheduledDeparture,
                ScheduledArrival = t.ScheduledArrival,
                ActualDeparture = t.ActualDeparture,
                ActualArrival = t.ActualArrival,
                Status = t.Status,
                PassengerCount = t.PassengerCount,
                OdometerKm = t.OdometerKm,
                FuelConsumedLiters = t.FuelConsumedLiters,
                ClientName = t.ClientName,
                BookingReference = t.BookingReference
            }).ToList();
        }

        // Paginated + search listing for the Trips scheduling page. Reuses GetAllTripsAsync's
        // already-mapped, already-lookup-joined list (vehicle plate/route/driver/project names)
        // and just adds search filtering + Skip/Take on top, matching the in-memory paging
        // pattern used by GetVehiclesPagedAsync above.
        public async Task<PagedResultDto<TripDto>> GetTripsPagedAsync(int page, int pageSize, string? search)
        {
            if (page < 1) page = 1;
            if (pageSize < 1) pageSize = 20;
            if (pageSize > 200) pageSize = 200;

            var trips = (await GetAllTripsAsync()).AsEnumerable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();
                trips = trips.Where(t =>
                    Contains(t.VehiclePlate, term) ||
                    Contains(t.RouteName, term) ||
                    Contains(t.DriverName, term) ||
                    Contains(t.ProjectName, term) ||
                    Contains(t.ClientName, term) ||
                    Contains(t.BookingReference, term) ||
                    Contains(t.Status.ToString(), term));
            }

            var ordered = trips.ToList();
            var totalCount = ordered.Count;

            var items = ordered
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            return new PagedResultDto<TripDto>
            {
                Items = items,
                TotalCount = totalCount,
                Page = page,
                PageSize = pageSize
            };
        }

        public async Task<TripDto?> GetTripByIdAsync(int id)
        {
            var t = await _tripRepository.GetByIdAsync(id);
            if (t == null) return null;

            var vehicle = await _vehicleRepository.GetByIdAsync(t.VehicleId);
            var route = await _routeRepository.GetByIdAsync(t.RouteId);
            var project = t.ProjectId.HasValue ? await _projectRepository.GetByIdAsync(t.ProjectId.Value) : null;
            var driver = await _userManager.FindByIdAsync(t.DriverId);
            var isAr = IsArabic();

            return new TripDto
            {
                Id = t.Id,
                VehicleId = t.VehicleId,
                VehiclePlate = vehicle?.LicensePlate ?? "Unknown",
                RouteId = t.RouteId,
                RouteName = route != null ? (isAr ? route.NameAr : route.NameEn) : "Unknown",
                DriverId = t.DriverId,
                DriverName = driver != null ? (isAr ? driver.FullNameAr : driver.FullNameEn) : "Unknown",
                ProjectId = t.ProjectId,
                ProjectName = project != null ? (isAr ? project.NameAr : project.NameEn) : "None",
                ScheduledDeparture = t.ScheduledDeparture,
                ScheduledArrival = t.ScheduledArrival,
                ActualDeparture = t.ActualDeparture,
                ActualArrival = t.ActualArrival,
                Status = t.Status,
                PassengerCount = t.PassengerCount,
                OdometerKm = t.OdometerKm,
                FuelConsumedLiters = t.FuelConsumedLiters,
                ClientName = t.ClientName,
                BookingReference = t.BookingReference
            };
        }

        public async Task<TripDto> CreateTripAsync(TripDto dto)
        {
            var trip = new Trip
            {
                VehicleId = dto.VehicleId,
                RouteId = dto.RouteId,
                DriverId = dto.DriverId,
                ProjectId = dto.ProjectId,
                ScheduledDeparture = dto.ScheduledDeparture,
                ScheduledArrival = dto.ScheduledArrival,
                ActualDeparture = dto.ActualDeparture,
                ActualArrival = dto.ActualArrival,
                Status = dto.Status,
                PassengerCount = dto.PassengerCount,
                OdometerKm = dto.OdometerKm,
                FuelConsumedLiters = dto.FuelConsumedLiters,
                ClientName = dto.ClientName,
                BookingReference = dto.BookingReference
            };

            await _tripRepository.AddAsync(trip);
            await _tripRepository.SaveChangesAsync();

            dto.Id = trip.Id;
            return dto;
        }

        public async Task<bool> UpdateTripAsync(TripDto dto)
        {
            var trip = await _tripRepository.GetByIdAsync(dto.Id);
            if (trip == null) return false;

            trip.VehicleId = dto.VehicleId;
            trip.RouteId = dto.RouteId;
            trip.DriverId = dto.DriverId;
            trip.ProjectId = dto.ProjectId;
            trip.ScheduledDeparture = dto.ScheduledDeparture;
            trip.ScheduledArrival = dto.ScheduledArrival;
            trip.ActualDeparture = dto.ActualDeparture;
            trip.ActualArrival = dto.ActualArrival;
            trip.Status = dto.Status;
            trip.PassengerCount = dto.PassengerCount;
            trip.OdometerKm = dto.OdometerKm;
            trip.FuelConsumedLiters = dto.FuelConsumedLiters;
            trip.ClientName = dto.ClientName;
            trip.BookingReference = dto.BookingReference;

            await _tripRepository.UpdateAsync(trip);
            await _tripRepository.SaveChangesAsync();
            return true;
        }

        public async Task<bool> DeleteTripAsync(int id)
        {
            var trip = await _tripRepository.GetByIdAsync(id);
            if (trip == null) return false;

            await _tripRepository.DeleteAsync(trip);
            await _tripRepository.SaveChangesAsync();
            return true;
        }
        #endregion

        #region Fleet KPIs
        public const string CategoryBus = "Bus";
        public const string CategoryService = "Service";

        // Rawahel's two Fleet workbooks, computed the way their formulas do, over the vehicles of
        // each register that are still in its latest upload. "Assigned" = Responsibility is not
        // "Storage"; ages count model years newer than the AsOf year as zero; KM is the highest of
        // the register's readings and only readings above zero are averaged.
        public async Task<FleetKpisDto> GetFleetKpisAsync(System.DateTime? asOf = null)
        {
            var at = (asOf ?? System.DateTime.UtcNow.AddHours(3)).Date;
            var rows = await _context.Vehicles.AsNoTracking()
                .Where(v => v.FleetCategory != null && !v.RemovedFromRegister)
                .Select(v => new FleetRow
                {
                    Category = v.FleetCategory!,
                    Type = v.BusTypeCode,
                    Year = v.Year,
                    Km = v.Mileage,
                    InStorage = v.IsInStorage,
                    Driver1 = v.ResponsibilityCode,
                    Driver2 = v.SecondResponsibilityCode,
                    NoPlate = v.NoLicensePlate,
                    OperatingCard = v.HasOperatingCard
                })
                .ToListAsync();

            return new FleetKpisDto
            {
                AsOf = at,
                Buses = ComputeFleetCategory(rows.Where(r => r.Category == CategoryBus).ToList(), at.Year, isBus: true),
                ServiceVehicles = ComputeFleetCategory(rows.Where(r => r.Category == CategoryService).ToList(), at.Year, isBus: false)
            };
        }

        private sealed class FleetRow
        {
            public string Category { get; set; } = string.Empty;
            public string? Type { get; set; }
            public int Year { get; set; }
            public decimal? Km { get; set; }
            public bool InStorage { get; set; }
            public string? Driver1 { get; set; }
            public string? Driver2 { get; set; }
            public bool NoPlate { get; set; }
            public bool OperatingCard { get; set; }
        }

        private static FleetCategoryKpisDto ComputeFleetCategory(List<FleetRow> rows, int year, bool isBus)
        {
            int n = rows.Count;
            var dto = new FleetCategoryKpisDto { HasData = n > 0, Vehicles = n, RecentModelsFromYear = year - 1 };
            if (n == 0) return dto;

            static double R(double v, int d) => System.Math.Round(v, d, System.MidpointRounding.AwayFromZero);
            double Pct(int part, int whole) => whole == 0 ? 0 : R(part * 100.0 / whole, 1);
            static string T(string? s) => (s ?? string.Empty).Trim();
            static bool Starts(string? s, string prefix) => T(s).StartsWith(prefix, System.StringComparison.OrdinalIgnoreCase);
            static double KmOf(FleetRow r) => (double)(r.Km ?? 0);

            var modelled = rows.Where(r => r.Year >= 1900).ToList();
            var withKm = rows.Where(r => KmOf(r) > 0).ToList();

            dto.InStorage = rows.Count(r => r.InStorage);
            dto.Assigned = n - dto.InStorage;
            dto.UtilisationPercent = Pct(dto.Assigned, n);
            dto.AvgAgeYears = modelled.Count == 0 ? 0 : R(modelled.Sum(r => System.Math.Max(year - r.Year, 0)) / (double)modelled.Count, 2);
            dto.AvgKm = withKm.Count == 0 ? 0 : R(withKm.Average(KmOf), 0);

            dto.Coaches = rows.Count(r => Starts(r.Type, "Cot"));
            dto.CityBuses = rows.Count(r => Starts(r.Type, "City"));
            dto.Coasters = rows.Count(r => Starts(r.Type, "Costar") || Starts(r.Type, "Coaster"));
            dto.MobileWorkshops = rows.Count(r => Starts(r.Type, "WS"));
            dto.TwoDriverVehicles = rows.Count(r => T(r.Driver2).Length > 0);
            dto.OlderThan5Years = modelled.Count(r => r.Year < year - 5);
            dto.OlderThan10Years = modelled.Count(r => r.Year < year - 10);
            dto.Over500kKm = rows.Count(r => KmOf(r) > 500000);

            dto.NoKmReading = n - withKm.Count;
            dto.NoLicensePlate = rows.Count(r => r.NoPlate);
            dto.WithOperatingCard = rows.Count(r => r.OperatingCard);
            dto.RecentModels = modelled.Count(r => r.Year >= year - 1);
            dto.VehicleTypes = rows.Select(r => T(r.Type)).Where(t => t.Length > 0).Distinct(System.StringComparer.OrdinalIgnoreCase).Count();
            dto.DriversAssigned = rows.SelectMany(r => new[] { T(r.Driver1), T(r.Driver2) })
                .Where(d => d.Length > 0 && !d.Equals("Storage", System.StringComparison.OrdinalIgnoreCase))
                .Distinct(System.StringComparer.OrdinalIgnoreCase).Count();
            dto.NewestModelYear = modelled.Count > 0 ? modelled.Max(r => r.Year) : null;
            dto.OldestModelYear = modelled.Count > 0 ? modelled.Min(r => r.Year) : null;

            FleetCountItemDto Item(string label, int count) => new() { Label = label, Count = count, SharePercentage = Pct(count, n) };

            dto.StatusSplit = new List<FleetCountItemDto> { Item("Assigned", dto.Assigned), Item("In storage", dto.InStorage) };

            var typeGroups = rows.Where(r => T(r.Type).Length > 0)
                .GroupBy(r => T(r.Type), System.StringComparer.OrdinalIgnoreCase)
                .Select(g => new FleetTypeRowDto
                {
                    Type = g.Key,
                    Vehicles = g.Count(),
                    InStorage = g.Count(r => r.InStorage),
                    Assigned = g.Count(r => !r.InStorage),
                    AvgKm = g.Any(r => KmOf(r) > 0) ? R(g.Where(r => KmOf(r) > 0).Average(KmOf), 0) : 0
                })
                .OrderByDescending(t => t.Vehicles).ThenBy(t => t.Type)
                .ToList();
            dto.Types = typeGroups;

            if (isBus)
            {
                dto.ClassSplit = new List<FleetCountItemDto>
                {
                    Item("Coach", dto.Coaches),
                    Item("City", dto.CityBuses),
                    Item("Coaster", dto.Coasters),
                    Item("Other", n - dto.Coaches - dto.CityBuses - dto.Coasters)
                };
            }
            else
            {
                // The service workbook shows its four largest types and everything else as Other.
                var top = typeGroups.Take(4).ToList();
                dto.ClassSplit = top.Select(t => Item(t.Type, t.Vehicles)).ToList();
                dto.ClassSplit.Add(Item("Other", n - top.Sum(t => t.Vehicles)));
            }

            dto.ModelYears = modelled.GroupBy(r => r.Year).OrderBy(g => g.Key)
                .Select(g => new FleetModelYearDto
                {
                    Year = g.Key,
                    Vehicles = g.Count(),
                    InStorage = g.Count(r => r.InStorage),
                    Assigned = g.Count(r => !r.InStorage)
                })
                .ToList();

            return dto;
        }
        #endregion



        #region Bulk Upload
        // Imports one of Rawahel's two AX fleet registers (category Bus or Service) as it is
        // exported. The register is a snapshot of that category:
        //   - a vehicle is matched on its AX asset number ("Bus NO."), else on its plate, and updated
        //     in place (trips and work orders keep pointing at it);
        //   - a vehicle of the category missing from the uploaded register is marked as removed
        //     from the register rather than deleted.
        public async Task<ExcelImportResultDto> BulkUploadVehiclesAsync(System.IO.Stream excelStream, string category)
        {
            category = string.Equals(category, CategoryService, System.StringComparison.OrdinalIgnoreCase) ? CategoryService : CategoryBus;

            var vehicles = await _context.Vehicles.ToListAsync();
            var byAsset = vehicles.Where(v => !string.IsNullOrWhiteSpace(v.AssetNumber))
                .GroupBy(v => v.AssetNumber!.Trim(), System.StringComparer.OrdinalIgnoreCase)
                .ToDictionary(g => g.Key, g => g.First(), System.StringComparer.OrdinalIgnoreCase);
            var byPlate = vehicles.GroupBy(v => NormalizePlate(v.LicensePlate))
                .ToDictionary(g => g.Key, g => g.First());
            var seen = new HashSet<Vehicle>();
            int removed = 0;

            static string Cut(string? s, int max)
            {
                var v = (s ?? string.Empty).Trim();
                return v.Length > max ? v.Substring(0, max) : v;
            }
            static string? NullIfBlank(string s) => string.IsNullOrWhiteSpace(s) ? null : s;
            static bool IsYes(string s) => s.Equals("Yes", System.StringComparison.OrdinalIgnoreCase) || s == "نعم" || s == "1" || s.Equals("true", System.StringComparison.OrdinalIgnoreCase);

            async Task<ExcelRowOutcomeResult> ProcessRow(ExcelRowContext ctx)
            {
                var asset = Cut(ctx.GetString(DepartmentTemplates.FleetAssetNumber), 30);
                if (asset.Length == 0)
                    return ExcelRowOutcomeResult.Skipped("رقم الأصل (Bus NO.) مطلوب.", "Bus NO.");

                var plateRaw = Cut(ctx.GetString(DepartmentTemplates.FleetPlate), 20);
                var noPlate = plateRaw.Length == 0;
                var plate = noPlate ? Cut(asset, 20) : plateRaw;

                byAsset.TryGetValue(asset, out var vehicle);
                byPlate.TryGetValue(NormalizePlate(plate), out var plateOwner);
                if (vehicle == null && plateOwner != null && (string.IsNullOrWhiteSpace(plateOwner.AssetNumber) ||
                    string.Equals(plateOwner.AssetNumber, asset, System.StringComparison.OrdinalIgnoreCase)))
                    vehicle = plateOwner;
                if (plateOwner != null && vehicle != null && !ReferenceEquals(plateOwner, vehicle))
                    return ExcelRowOutcomeResult.Skipped($"رقم اللوحة {plate} مسجل لمركبة أخرى ({plateOwner.AssetNumber ?? plateOwner.BusNumber}).", "ID NO.");
                if (vehicle == null && plateOwner != null)
                    return ExcelRowOutcomeResult.Skipped($"رقم اللوحة {plate} مسجل لمركبة أخرى ({plateOwner.AssetNumber ?? plateOwner.BusNumber}).", "ID NO.");

                if (vehicle != null && seen.Contains(vehicle))
                    return ExcelRowOutcomeResult.Skipped($"المركبة {asset} مكررة في الملف.", "Bus NO.");

                // Highest reading, as the workbook's "Highest KM" = MAX(MAxkilo, ActualKM1, ActualKM2).
                var readings = new[]
                {
                    ctx.GetDecimal(DepartmentTemplates.FleetHighestKm),
                    ctx.GetDecimal(DepartmentTemplates.FleetMaxKilo),
                    ctx.GetDecimal(DepartmentTemplates.FleetActualKm1),
                    ctx.GetDecimal(DepartmentTemplates.FleetActualKm2)
                }.Where(k => k.HasValue && k.Value >= 0 && k.Value <= 10000000m).Select(k => k!.Value).ToList();
                decimal? highest = readings.Count > 0 ? readings.Max() : null;
                var maxKilo = ctx.GetDecimal(DepartmentTemplates.FleetMaxKilo);

                var year = ctx.GetInt(DepartmentTemplates.FleetModelYear) ?? 0;
                if (year < 1900 || year > 2100) year = 0; // unknown model year

                var responsibility = Cut(ctx.GetString(DepartmentTemplates.FleetResponsibility), 30);
                var inStorage = responsibility.Equals("Storage", System.StringComparison.OrdinalIgnoreCase);
                var name = Cut(ctx.GetString(DepartmentTemplates.FleetName), 50);
                var type = Cut(ctx.GetString(DepartmentTemplates.FleetBusType), 30);

                var isNew = vehicle == null;
                vehicle ??= new Vehicle { Make = "Unknown", Status = VehicleStatus.Available };

                vehicle.AssetNumber = asset;
                vehicle.FleetCategory = category;
                vehicle.RemovedFromRegister = false;
                vehicle.LicensePlate = plate;
                vehicle.NoLicensePlate = noPlate;
                vehicle.BusNumber = NullIfBlank(Cut(ctx.GetString(DepartmentTemplates.FleetCompSerial), 30)) ?? vehicle.BusNumber;
                vehicle.Model = name.Length > 0 ? name : (type.Length > 0 ? type : (vehicle.Model.Length > 0 ? vehicle.Model : asset));
                vehicle.BusTypeCode = NullIfBlank(type);
                vehicle.Year = year;
                vehicle.ChassisNumber = NullIfBlank(Cut(ctx.GetString(DepartmentTemplates.FleetChassis), 30));
                vehicle.HasAirConditioning = IsYes(ctx.GetString(DepartmentTemplates.FleetAirCond).Trim());
                vehicle.HasOperatingCard = IsYes(ctx.GetString(DepartmentTemplates.FleetOperatingCard).Trim());
                vehicle.MaxKilometers = maxKilo is >= 0 and <= 10000000m ? maxKilo : null;
                vehicle.Mileage = highest;
                vehicle.IsInStorage = inStorage;
                vehicle.ResponsibilityCode = inStorage ? null : NullIfBlank(responsibility);
                vehicle.ResponsibleEmployeeName = NullIfBlank(Cut(ctx.GetString(DepartmentTemplates.FleetDriverName), 150));
                vehicle.SecondResponsibilityCode = NullIfBlank(Cut(ctx.GetString(DepartmentTemplates.FleetResponsibility2), 30));
                vehicle.SecondDriverName = NullIfBlank(Cut(ctx.GetString(DepartmentTemplates.FleetDriver2Name), 150));
                // The register's storage flag drives the simple ready/active status; a vehicle the
                // maintenance module has put in the workshop or out of service keeps that status.
                if (vehicle.Status is VehicleStatus.Available or VehicleStatus.Active)
                    vehicle.Status = inStorage ? VehicleStatus.Available : VehicleStatus.Active;

                seen.Add(vehicle);
                byAsset[asset] = vehicle;
                byPlate[NormalizePlate(plate)] = vehicle;
                if (isNew)
                {
                    _context.Vehicles.Add(vehicle);
                    vehicles.Add(vehicle);
                }

                await System.Threading.Tasks.Task.CompletedTask;
                return isNew ? ExcelRowOutcomeResult.Inserted() : ExcelRowOutcomeResult.Updated();
            }

            var result = await ExcelImportEngine.RunAsync(
                excelStream,
                DepartmentTemplates.FleetRegister,
                ProcessRow,
                async () =>
                {
                    // Only a register that actually imported vehicles may retire the ones it omits.
                    if (seen.Count > 0)
                    {
                        foreach (var v in vehicles.Where(v => v.FleetCategory == category && !v.RemovedFromRegister && !seen.Contains(v)))
                        {
                            v.RemovedFromRegister = true;
                            removed++;
                        }
                    }
                    await _context.SaveChangesAsync();
                },
                _logger);

            if (result.Success && seen.Count > 0)
            {
                var label = category == CategoryBus ? "الحافلات" : "مركبات الخدمات";
                result.Message += removed > 0
                    ? $" تم تحديث سجل {label} ({seen.Count} مركبة)، واعتبار {removed} مركبة غير موجودة في الملف خارج السجل."
                    : $" تم تحديث سجل {label} ({seen.Count} مركبة).";
            }

            if (result.InsertedRows + result.UpdatedRows > 0)
                await DbMaintenanceHelper.RefreshStatisticsAsync(_context, _logger, "Vehicles");

            return result;
        }

        private static string NormalizePlate(string plate) =>
            (plate ?? string.Empty).Replace(" ", "").ToUpperInvariant();

        private int FindColumn(Dictionary<string, int> headers, params string[] searchTerms)
        {
            foreach (var term in searchTerms)
            {
                var match = headers.Keys.FirstOrDefault(k => k.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0);
                if (match != null) return headers[match];
            }
            return -1;
        }

        private static bool HeaderLooksLikeTripsSheet(ClosedXML.Excel.IXLWorksheet worksheet)
        {
            string[] keywords = { "vehicle", "مركبة", "حافلة", "route", "مسار", "driver", "سائق", "departure", "مغادرة", "arrival", "وصول" };
            return HeaderContainsAny(worksheet, keywords);
        }

        private static bool HeaderContainsAny(ClosedXML.Excel.IXLWorksheet worksheet, string[] keywords)
        {
            var firstRow = worksheet.Row(1);
            var lastCell = firstRow.LastCellUsed();
            if (lastCell == null) return false;

            for (int i = 1; i <= lastCell.Address.ColumnNumber; i++)
            {
                var val = firstRow.Cell(i).GetString();
                if (string.IsNullOrWhiteSpace(val)) continue;

                foreach (var kw in keywords)
                {
                    if (val.IndexOf(kw, StringComparison.OrdinalIgnoreCase) >= 0) return true;
                }
            }
            return false;
        }

        // Route bulk-upload used to live here (positional columns 1-7, no header validation, no
        // per-row structured result). It has been superseded by RouteOperationsService.
        // BulkUploadRoutesAsync, which uses the shared ExcelImportEngine with proper header
        // matching, per-row validation, and update-by-NameEn duplicate handling. See
        // Services/RouteOperationsService.cs and Services/IRouteOperationsService.cs.

        public async Task<(int SuccessCount, List<string> Errors)> BulkUploadTripsAsync(System.IO.Stream excelStream)
        {
            var errors = new List<string>();
            int successCount = 0;

            try
            {
                using var workbook = new ClosedXML.Excel.XLWorkbook(excelStream);
                var worksheet = workbook.Worksheets.FirstOrDefault();
                if (worksheet == null) return (0, new List<string> { "Excel file is empty." });

                if (!HeaderLooksLikeTripsSheet(worksheet))
                {
                    errors.Add("This file doesn't look like a Trips sheet - expected columns like \"Vehicle\" / \"مركبة\", \"Route\" / \"مسار\", \"Driver\" / \"سائق\", or \"Departure\" / \"مغادرة\" were not found. Please check you uploaded the right file.");
                    return (0, errors);
                }

                var rows = worksheet.RowsUsed().Skip(1);
                foreach (var row in rows)
                {
                    try
                    {
                        int.TryParse(row.Cell(1).GetString(), out int vehicleId);
                        int.TryParse(row.Cell(2).GetString(), out int routeId);
                        var driverId = row.Cell(3).GetString().Trim();
                        int.TryParse(row.Cell(4).GetString(), out int projectId);
                        var scheduledDeparture = FlexibleDateParser.Parse(row.Cell(5).GetString()) ?? default;
                        var scheduledArrival = FlexibleDateParser.Parse(row.Cell(6).GetString()) ?? default;

                        if (vehicleId == 0 || routeId == 0 || scheduledDeparture == default)
                        {
                            errors.Add($"Row {row.RowNumber()}: Required trip data missing.");
                            continue;
                        }

                        var trip = new Trip
                        {
                            VehicleId = vehicleId,
                            RouteId = routeId,
                            DriverId = driverId,
                            ProjectId = projectId == 0 ? null : projectId,
                            ScheduledDeparture = scheduledDeparture,
                            ScheduledArrival = scheduledArrival,
                            Status = TripStatus.Scheduled
                        };

                        await _tripRepository.AddAsync(trip);
                        successCount++;
                    }
                    catch (System.Exception ex)
                    {
                        errors.Add($"Row {row.RowNumber()}: {ex.Message}");
                    }
                }

                if (successCount > 0)
                {
                    await _tripRepository.SaveChangesAsync();
                    await DbMaintenanceHelper.RefreshStatisticsAsync(_context, _logger, "Trips");
                }
            }
            catch (System.Exception ex) { errors.Add(ex.Message); }

            return (successCount, errors);
        }
        #endregion
    }
}
