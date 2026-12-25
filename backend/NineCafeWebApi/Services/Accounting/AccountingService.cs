using System.Globalization;
using System.Text;
using Microsoft.EntityFrameworkCore;
using NineCafeWebApi.Data;
using NineCafeWebApi.DTOs.Accounting;
using NineCafeWebApi.Models;

namespace NineCafeWebApi.Services.Accounting
{
    public class AccountingService : IAccountingService
    {
        public const decimal ExchangeRate = 4000m;
        private readonly AppDbContext _context;

        public AccountingService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IEnumerable<AccountingEntryResponseDto>> GetEntriesAsync(
            int? year = null,
            int? month = null,
            string? entryType = null,
            string? category = null,
            string? paymentMethod = null,
            string? search = null)
        {
            var query = _context.AccountingEntries
                .AsNoTracking()
                .Include(e => e.CreatedByUser)
                .AsQueryable();

            if (year.HasValue)
                query = query.Where(e => e.EntryDate.Year == year.Value);

            if (month.HasValue)
                query = query.Where(e => e.EntryDate.Month == month.Value);

            if (!string.IsNullOrWhiteSpace(entryType))
            {
                var normType = entryType.Trim().ToLowerInvariant();
                query = query.Where(e => e.EntryType.ToLower() == normType);
            }

            if (!string.IsNullOrWhiteSpace(category))
            {
                var normCat = category.Trim().ToLowerInvariant();
                query = query.Where(e => e.Category.ToLower() == normCat);
            }

            if (!string.IsNullOrWhiteSpace(paymentMethod))
            {
                var normPay = paymentMethod.Trim().ToLowerInvariant();
                query = query.Where(e => e.PaymentMethod.ToLower() == normPay);
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim().ToLowerInvariant();
                query = query.Where(e =>
                    e.ReferenceCode.ToLower().Contains(term) ||
                    e.Category.ToLower().Contains(term) ||
                    e.Description.ToLower().Contains(term) ||
                    (e.Note != null && e.Note.ToLower().Contains(term)));
            }

            return await query
                .OrderByDescending(e => e.EntryDate)
                .ThenByDescending(e => e.Id)
                .Select(e => ToDto(e))
                .ToListAsync();
        }

        public async Task<AccountingEntryResponseDto?> GetEntryByIdAsync(int id)
        {
            var entry = await _context.AccountingEntries
                .AsNoTracking()
                .Include(e => e.CreatedByUser)
                .FirstOrDefaultAsync(e => e.Id == id);

            return entry == null ? null : ToDto(entry);
        }

        public async Task<(AccountingEntryResponseDto? Entry, string? Error, bool IsConflict)> CreateEntryAsync(
            CreateAccountingEntryDto dto,
            Guid? userPublicId)
        {
            var refCode = dto.ReferenceCode.Trim().ToUpperInvariant();
            bool exists = await _context.AccountingEntries.AnyAsync(e => e.ReferenceCode == refCode);
            if (exists)
            {
                return (null, $"Reference code '{refCode}' already exists.", true);
            }

            int? createdByUserId = null;
            if (userPublicId.HasValue)
            {
                createdByUserId = await _context.Users
                    .AsNoTracking()
                    .Where(u => u.PublicId == userPublicId.Value)
                    .Select(u => (int?)u.Id)
                    .FirstOrDefaultAsync();
            }

            var entry = new AccountingEntry
            {
                ReferenceCode = refCode,
                EntryDate = dto.EntryDate.Date,
                EntryType = dto.EntryType.Trim().ToLowerInvariant(),
                Category = dto.Category.Trim(),
                Description = dto.Description.Trim(),
                AmountUsd = Math.Round(dto.AmountUsd, 2),
                PaymentMethod = dto.PaymentMethod.Trim().ToLowerInvariant(),
                Note = string.IsNullOrWhiteSpace(dto.Note) ? null : dto.Note.Trim(),
                CreatedByUserId = createdByUserId,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            _context.AccountingEntries.Add(entry);
            await _context.SaveChangesAsync();

            var created = await GetEntryByIdAsync(entry.Id);
            return (created, null, false);
        }

        public async Task<(AccountingEntryResponseDto? Entry, string? Error, bool IsNotFound, bool IsConflict)> UpdateEntryAsync(
            int id,
            CreateAccountingEntryDto dto)
        {
            var entry = await _context.AccountingEntries.FindAsync(id);
            if (entry == null)
            {
                return (null, $"Accounting entry with ID {id} was not found.", true, false);
            }

            var refCode = dto.ReferenceCode.Trim().ToUpperInvariant();
            bool exists = await _context.AccountingEntries.AnyAsync(e => e.ReferenceCode == refCode && e.Id != id);
            if (exists)
            {
                return (null, $"Reference code '{refCode}' already exists.", false, true);
            }

            entry.ReferenceCode = refCode;
            entry.EntryDate = dto.EntryDate.Date;
            entry.EntryType = dto.EntryType.Trim().ToLowerInvariant();
            entry.Category = dto.Category.Trim();
            entry.Description = dto.Description.Trim();
            entry.AmountUsd = Math.Round(dto.AmountUsd, 2);
            entry.PaymentMethod = dto.PaymentMethod.Trim().ToLowerInvariant();
            entry.Note = string.IsNullOrWhiteSpace(dto.Note) ? null : dto.Note.Trim();
            entry.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            var updated = await GetEntryByIdAsync(entry.Id);
            return (updated, null, false, false);
        }

        public async Task<bool> DeleteEntryAsync(int id)
        {
            var entry = await _context.AccountingEntries.FindAsync(id);
            if (entry == null) return false;

            _context.AccountingEntries.Remove(entry);
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<AccountingReportResponseDto> GetReportAsync(
            int year,
            int month,
            DateTime? fromDate = null,
            DateTime? toDate = null)
        {
            var (start, end, entries) = await LoadPeriodEntriesAsync(year, month, fromDate, toDate);

            decimal totalIncome = entries.Where(e => e.EntryType == "income").Sum(e => e.AmountUsd);
            decimal totalExpense = entries.Where(e => e.EntryType == "expense").Sum(e => e.AmountUsd);
            decimal totalWithdrawal = entries.Where(e => e.EntryType == "withdrawal").Sum(e => e.AmountUsd);
            decimal netProfit = totalIncome - totalExpense;
            decimal netCash = netProfit - totalWithdrawal;
            decimal margin = totalIncome > 0 ? Math.Round(netProfit / totalIncome * 100m, 2) : 0m;

            var categoryBreakdown = entries
                .GroupBy(e => new { e.EntryType, e.Category })
                .Select(g =>
                {
                    var totalUsd = g.Sum(x => x.AmountUsd);
                    var typeTotal = g.Key.EntryType switch
                    {
                        "income" => totalIncome,
                        "expense" => totalExpense,
                        _ => totalWithdrawal
                    };
                    return new CategoryBreakdownDto
                    {
                        EntryType = g.Key.EntryType,
                        Category = g.Key.Category,
                        Count = g.Count(),
                        TotalUsd = totalUsd,
                        TotalKhr = Math.Round(totalUsd * ExchangeRate, 0),
                        SharePercent = typeTotal > 0 ? Math.Round(totalUsd / typeTotal * 100m, 1) : 0m
                    };
                })
                .OrderBy(c => TypeOrder(c.EntryType))
                .ThenByDescending(c => c.TotalUsd)
                .ToList();

            var paymentBreakdown = entries
                .GroupBy(e => e.PaymentMethod)
                .Select(g =>
                {
                    var inc = g.Where(x => x.EntryType == "income").Sum(x => x.AmountUsd);
                    var exp = g.Where(x => x.EntryType == "expense").Sum(x => x.AmountUsd);
                    var wd = g.Where(x => x.EntryType == "withdrawal").Sum(x => x.AmountUsd);
                    var net = inc - exp - wd;
                    return new PaymentMethodBreakdownDto
                    {
                        PaymentMethod = g.Key,
                        Count = g.Count(),
                        IncomeUsd = inc,
                        ExpenseUsd = exp,
                        WithdrawalUsd = wd,
                        NetUsd = net,
                        NetKhr = Math.Round(net * ExchangeRate, 0)
                    };
                })
                .OrderByDescending(p => p.IncomeUsd)
                .ThenBy(p => p.PaymentMethod)
                .ToList();

            var dailyBreakdown = entries
                .GroupBy(e => e.EntryDate.Date)
                .Select(g =>
                {
                    var inc = g.Where(x => x.EntryType == "income").Sum(x => x.AmountUsd);
                    var exp = g.Where(x => x.EntryType == "expense").Sum(x => x.AmountUsd);
                    var wd = g.Where(x => x.EntryType == "withdrawal").Sum(x => x.AmountUsd);
                    return new DailyAccountingSummaryDto
                    {
                        Date = g.Key,
                        Day = g.Key.Day,
                        IncomeUsd = inc,
                        ExpenseUsd = exp,
                        WithdrawalUsd = wd,
                        NetProfitUsd = inc - exp,
                        NetCashUsd = inc - exp - wd
                    };
                })
                .OrderBy(d => d.Date)
                .ToList();

            return new AccountingReportResponseDto
            {
                ExchangeRate = ExchangeRate,
                Year = year,
                Month = month,
                PeriodStart = start,
                PeriodEnd = end,
                TotalEntries = entries.Count,
                TotalIncomeUsd = totalIncome,
                TotalExpenseUsd = totalExpense,
                NetProfitUsd = netProfit,
                TotalWithdrawalUsd = totalWithdrawal,
                NetCashBalanceUsd = netCash,
                TotalIncomeKhr = Math.Round(totalIncome * ExchangeRate, 0),
                TotalExpenseKhr = Math.Round(totalExpense * ExchangeRate, 0),
                NetProfitKhr = Math.Round(netProfit * ExchangeRate, 0),
                TotalWithdrawalKhr = Math.Round(totalWithdrawal * ExchangeRate, 0),
                NetCashBalanceKhr = Math.Round(netCash * ExchangeRate, 0),
                ProfitMarginPercent = margin,
                CategoryBreakdown = categoryBreakdown,
                PaymentMethodBreakdown = paymentBreakdown,
                DailyBreakdown = dailyBreakdown
            };
        }

        public async Task<(byte[] Bytes, string FileName)> ExportCsvAsync(
            int year,
            int month,
            DateTime? fromDate = null,
            DateTime? toDate = null)
        {
            var (start, end, entries) = await LoadPeriodEntriesAsync(year, month, fromDate, toDate);
            var sb = new StringBuilder();

            sb.AppendLine("ReferenceCode,Date,Type,Category,Description,PaymentMethod,AmountUSD,AmountKHR,Note");
            foreach (var e in entries.OrderBy(x => x.EntryDate).ThenBy(x => x.Id))
            {
                var amountKhr = Math.Round(e.AmountUsd * ExchangeRate, 0);
                sb.AppendLine(string.Join(",",
                    Csv(e.ReferenceCode),
                    Csv(e.EntryDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)),
                    Csv(e.EntryType),
                    Csv(e.Category),
                    Csv(e.Description),
                    Csv(e.PaymentMethod),
                    e.AmountUsd.ToString("0.00", CultureInfo.InvariantCulture),
                    amountKhr.ToString("0", CultureInfo.InvariantCulture),
                    Csv(e.Note ?? string.Empty)));
            }

            decimal totalIncome = entries.Where(e => e.EntryType == "income").Sum(e => e.AmountUsd);
            decimal totalExpense = entries.Where(e => e.EntryType == "expense").Sum(e => e.AmountUsd);
            decimal totalWithdrawal = entries.Where(e => e.EntryType == "withdrawal").Sum(e => e.AmountUsd);
            decimal netProfit = totalIncome - totalExpense;
            decimal netCash = netProfit - totalWithdrawal;

            sb.AppendLine();
            sb.AppendLine($"SUMMARY,Period,{start:yyyy-MM-dd} to {end:yyyy-MM-dd},ExchangeRate,1 USD = 4000 KHR,,,,");
            sb.AppendLine($"SUMMARY,Total Income,,,,,{totalIncome:0.00},{Math.Round(totalIncome * ExchangeRate, 0):0},");
            sb.AppendLine($"SUMMARY,Total Expense,,,,,{totalExpense:0.00},{Math.Round(totalExpense * ExchangeRate, 0):0},");
            sb.AppendLine($"SUMMARY,Net Profit,,,,,{netProfit:0.00},{Math.Round(netProfit * ExchangeRate, 0):0},");
            sb.AppendLine($"SUMMARY,Owner Withdrawal,,,,,{totalWithdrawal:0.00},{Math.Round(totalWithdrawal * ExchangeRate, 0):0},");
            sb.AppendLine($"SUMMARY,Net Cash Balance,,,,,{netCash:0.00},{Math.Round(netCash * ExchangeRate, 0):0},");

            // UTF-8 BOM so Microsoft Excel renders Khmer text cleanly
            var preamble = Encoding.UTF8.GetPreamble();
            var contentBytes = Encoding.UTF8.GetBytes(sb.ToString());
            var result = new byte[preamble.Length + contentBytes.Length];
            Buffer.BlockCopy(preamble, 0, result, 0, preamble.Length);
            Buffer.BlockCopy(contentBytes, 0, result, preamble.Length, contentBytes.Length);

            var fileName = $"ninecafe-accounting-{start:yyyyMMdd}-{end:yyyyMMdd}.csv";
            return (result, fileName);
        }

        private async Task<(DateTime Start, DateTime End, List<AccountingEntry> Entries)> LoadPeriodEntriesAsync(
            int year,
            int month,
            DateTime? fromDate,
            DateTime? toDate)
        {
            DateTime start = fromDate?.Date ?? new DateTime(year, month, 1);
            DateTime end = toDate?.Date ?? new DateTime(year, month, DateTime.DaysInMonth(year, month));

            var entries = await _context.AccountingEntries
                .AsNoTracking()
                .Where(e => e.EntryDate >= start && e.EntryDate <= end)
                .OrderBy(e => e.EntryDate)
                .ThenBy(e => e.Id)
                .ToListAsync();

            return (start, end, entries);
        }

        private static int TypeOrder(string type) => type switch
        {
            "income" => 0,
            "expense" => 1,
            "withdrawal" => 2,
            _ => 3
        };

        private static string Csv(string value)
        {
            var escaped = value.Replace("\"", "\"\"");
            return $"\"{escaped}\"";
        }

        private static AccountingEntryResponseDto ToDto(AccountingEntry e) => new()
        {
            Id = e.Id,
            ReferenceCode = e.ReferenceCode,
            EntryDate = e.EntryDate,
            EntryType = e.EntryType,
            Category = e.Category,
            Description = e.Description,
            AmountUsd = e.AmountUsd,
            PaymentMethod = e.PaymentMethod,
            Note = e.Note,
            CreatedByUsername = e.CreatedByUser?.Username,
            CreatedAt = e.CreatedAt,
            UpdatedAt = e.UpdatedAt
        };
    }
}
