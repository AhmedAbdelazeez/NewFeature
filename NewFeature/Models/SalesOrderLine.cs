using System;
using System.ComponentModel.DataAnnotations;

namespace NewFeature.Models
{
    // One line of an AX rent (sales) order, exactly as Rawahel exports it ("Sales: rent orders"):
    // one route sold to one customer for one delivery date, with the buses ordered, the buses
    // actually completed and the amount excluding VAT. Every Sales KPI is a sum, count or distinct
    // count over these lines.
    //
    // The same order carries several routes and the same route can repeat on it, so the rows have
    // no natural unique key: an upload replaces the whole period (delivery dates) it covers.
    public class SalesOrderLine
    {
        public int Id { get; set; }

        // "DELV. Date"
        public DateTime DeliveryDate { get; set; }

        // "Rent Order NO." e.g. 00052680_33
        [Required, StringLength(30)]
        public string RentOrderNo { get; set; } = string.Empty;

        // AX customer account (C002864); "XX" marks internal lines.
        [Required, StringLength(20)]
        public string CustomerCode { get; set; } = string.Empty;

        [StringLength(150)]
        public string? CustomerName { get; set; }

        // Route item code (L123), the same code Operations calls the direction.
        [StringLength(30)]
        public string? Direction { get; set; }

        [StringLength(150)]
        public string? DirectionName { get; set; }

        public decimal? Adult { get; set; }

        // Buses ordered ("Quantity") and buses completed ("Completed bus QTY").
        public decimal Quantity { get; set; }
        public decimal CompletedBuses { get; set; }

        // "Amount (excl. VAT)" in SAR.
        public decimal Amount { get; set; }

        // "Invoiced" or "Open order".
        [StringLength(20)]
        public string? LineStatus { get; set; }

        // AX sales pool: PRCO, HAJCN, UMH ...
        [StringLength(30)]
        public string? SalesPool { get; set; }
    }
}
