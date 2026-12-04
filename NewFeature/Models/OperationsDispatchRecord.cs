using System;
using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace NewFeature.Models
{
    // One row of the approved Operations dispatch log: one bus assigned to one rental order on one
    // day. Stored as its own flat record rather than being forced into Trip, because Trip requires
    // a Vehicle, Route and Identity-user foreign key for every row, and a monthly dispatch sheet
    // would manufacture thousands of placeholder vehicles, routes and user accounts that nobody
    // ever asked for. Every Operations KPI is a count, distinct-count or sum over these columns.
    //
    // The sheet is AX's "Operation Report" exactly as Rawahel exports it, and every one of its rows
    // is a trip: lines with no customer name, no driver name or no direction code are still trips
    // the company ran, so only the rental order, bus, date and status are mandatory. The same
    // rental order, bus, direction and day can legitimately appear more than once, so the rows have
    // no natural unique key - an upload replaces the whole period it covers instead.
    public class OperationsDispatchRecord
    {
        public int Id { get; set; }

        [StringLength(50)]
        public string Direction { get; set; } = string.Empty;

        [StringLength(200)]
        public string? DirectionName { get; set; }

        [Required(ErrorMessage = "أمر الإيجار (Rent Order) مطلوب")]
        [StringLength(50)]
        public string RentOrder { get; set; } = string.Empty;

        [StringLength(50)]
        public string? CustomerAccount { get; set; }

        [StringLength(250)]
        public string CustomerName { get; set; } = string.Empty;

        [StringLength(100)]
        public string? BusType { get; set; }

        [Required(ErrorMessage = "رقم الحافلة مطلوب")]
        [StringLength(50)]
        public string BusNumber { get; set; } = string.Empty;

        [Required(ErrorMessage = "تاريخ التنفيذ مطلوب")]
        public DateTime DeliveryDate { get; set; }

        public DateTime? PlannedStart { get; set; }
        public DateTime? PlannedEnd { get; set; }

        [StringLength(50)]
        public string? DriverNumber { get; set; }

        [StringLength(250)]
        public string DriverName { get; set; } = string.Empty;

        [StringLength(50)]
        public string? AdditionalDriverNumber { get; set; }

        [StringLength(250)]
        public string? AdditionalDriverName { get; set; }

        [StringLength(200)]
        public string? Location { get; set; }

        [StringLength(200)]
        public string? FromLocation { get; set; }

        [StringLength(200)]
        public string? ToLocation { get; set; }

        // AX fills this with the bus's odometer reading, not the trip's distance.
        public double? ActualKm { get; set; }

        [Range(0, 1000000)]
        public double? PlannedKm { get; set; }

        [Range(0, 1000000)]
        public double? DieselLiters { get; set; }

        // The trip's sales value in SAR (AX "Amount"). AX only started pricing trips in 2026, so
        // earlier rows carry zero.
        [Precision(18, 2)]
        public decimal? Amount { get; set; }

        [Required(ErrorMessage = "حالة التنفيذ مطلوبة")]
        [StringLength(50)]
        public string Completion { get; set; } = string.Empty;

        // True when the Completion cell says the order was actually executed. Kept as a stored flag
        // so the completion-rate KPI never has to re-parse free text over the whole table.
        public bool IsCompleted { get; set; }
    }
}
