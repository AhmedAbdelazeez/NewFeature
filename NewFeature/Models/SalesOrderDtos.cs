using System;
using System.Collections.Generic;

namespace NewFeature.Models
{
    public class SalesOrderLineDto
    {
        public int Id { get; set; }
        public DateTime DeliveryDate { get; set; }
        public string RentOrderNo { get; set; } = string.Empty;
        public string CustomerCode { get; set; } = string.Empty;
        public string? CustomerName { get; set; }
        public string? Direction { get; set; }
        public string? DirectionName { get; set; }
        public decimal? Adult { get; set; }
        public decimal Quantity { get; set; }
        public decimal CompletedBuses { get; set; }
        public decimal Amount { get; set; }
        public string? LineStatus { get; set; }
        public string? SalesPool { get; set; }
    }

    // Rawahel's "Sales: rent orders" workbook: eighteen indicators in three rows of six, plus the
    // detail tables behind its charts.
    public class SalesOrdersKpisDto
    {
        public bool HasData { get; set; }
        public DateTime? FirstDate { get; set; }
        public DateTime? LastDate { get; set; }
        public int CurrentYear { get; set; }
        public int PreviousYear { get; set; }
        public int ComparedThroughMonth { get; set; }
        public decimal TotalSales { get; set; }

        // Row 1: sales
        public decimal SalesCurrentYear { get; set; }
        public decimal SalesPreviousSamePeriod { get; set; }
        public double? GrowthPercent { get; set; }
        public decimal SalesPreviousYear { get; set; }
        public decimal AverageMonthlyCurrentYear { get; set; }
        public double InvoicedSharePercent { get; set; }

        // Row 2: buses and lines
        public decimal CompletedBuses { get; set; }
        public decimal BusesOrdered { get; set; }
        public double FulfilmentRatePercent { get; set; }
        public decimal SalesPerCompletedBus { get; set; }
        public int OrderLines { get; set; }
        public int OpenOrderLines { get; set; }

        // Row 3: open orders and reach
        public decimal OpenOrderValue { get; set; }
        public int Customers { get; set; }
        public int RoutesSold { get; set; }
        public int SalesPools { get; set; }
        public string? TopCustomer { get; set; }
        public double TopCustomerSharePercent { get; set; }
        public int InternalLines { get; set; }

        // Detail tables
        public List<SalesAmountItemDto> Pools { get; set; } = new();
        public List<SalesAmountItemDto> Statuses { get; set; } = new();
        public List<SalesAmountItemDto> TopCustomers { get; set; } = new();
        public List<SalesMonthDto> Months { get; set; } = new();
        public List<SalesPoolYearDto> PoolsByYear { get; set; } = new();
    }

    public class SalesAmountItemDto
    {
        public string Label { get; set; } = string.Empty;
        public decimal Sales { get; set; }
        public double SharePercent { get; set; }
    }

    public class SalesMonthDto
    {
        public int Year { get; set; }
        public int Month { get; set; }
        public decimal Sales { get; set; }
        public decimal CompletedBuses { get; set; }
        public int Lines { get; set; }
    }

    public class SalesPoolYearDto
    {
        public string Pool { get; set; } = string.Empty;
        public decimal SalesPreviousYear { get; set; }
        public decimal SalesCurrentYear { get; set; }
        public decimal Total { get; set; }
        public double SharePercent { get; set; }
    }
}
