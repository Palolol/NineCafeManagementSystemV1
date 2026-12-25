namespace NineCafeWebApi.DTOs.Accounting
{
    public class CategoryBreakdownDto
    {
        public string EntryType { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public int Count { get; set; }
        public decimal TotalUsd { get; set; }
        public decimal TotalKhr { get; set; }
        public decimal SharePercent { get; set; }
    }

    public class PaymentMethodBreakdownDto
    {
        public string PaymentMethod { get; set; } = string.Empty;
        public int Count { get; set; }
        public decimal IncomeUsd { get; set; }
        public decimal ExpenseUsd { get; set; }
        public decimal WithdrawalUsd { get; set; }
        public decimal NetUsd { get; set; }
        public decimal NetKhr { get; set; }
    }

    public class DailyAccountingSummaryDto
    {
        public DateTime Date { get; set; }
        public int Day { get; set; }
        public decimal IncomeUsd { get; set; }
        public decimal ExpenseUsd { get; set; }
        public decimal WithdrawalUsd { get; set; }
        public decimal NetProfitUsd { get; set; }
        public decimal NetCashUsd { get; set; }
    }

    public class AccountingReportResponseDto
    {
        public decimal ExchangeRate { get; set; } = 4000m;
        public int Year { get; set; }
        public int Month { get; set; }
        public DateTime PeriodStart { get; set; }
        public DateTime PeriodEnd { get; set; }
        public int TotalEntries { get; set; }

        // Totals in USD
        public decimal TotalIncomeUsd { get; set; }
        public decimal TotalExpenseUsd { get; set; }
        public decimal NetProfitUsd { get; set; }
        public decimal TotalWithdrawalUsd { get; set; }
        public decimal NetCashBalanceUsd { get; set; }

        // Totals in KHR (1 USD = 4,000 KHR)
        public decimal TotalIncomeKhr { get; set; }
        public decimal TotalExpenseKhr { get; set; }
        public decimal NetProfitKhr { get; set; }
        public decimal TotalWithdrawalKhr { get; set; }
        public decimal NetCashBalanceKhr { get; set; }

        public decimal ProfitMarginPercent { get; set; }

        public List<CategoryBreakdownDto> CategoryBreakdown { get; set; } = new();
        public List<PaymentMethodBreakdownDto> PaymentMethodBreakdown { get; set; } = new();
        public List<DailyAccountingSummaryDto> DailyBreakdown { get; set; } = new();
    }
}
