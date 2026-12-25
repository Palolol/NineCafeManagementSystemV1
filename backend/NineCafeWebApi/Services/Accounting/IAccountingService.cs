using NineCafeWebApi.DTOs.Accounting;

namespace NineCafeWebApi.Services.Accounting
{
    public interface IAccountingService
    {
        Task<IEnumerable<AccountingEntryResponseDto>> GetEntriesAsync(
            int? year = null,
            int? month = null,
            string? entryType = null,
            string? category = null,
            string? paymentMethod = null,
            string? search = null);

        Task<AccountingEntryResponseDto?> GetEntryByIdAsync(int id);
        Task<(AccountingEntryResponseDto? Entry, string? Error, bool IsConflict)> CreateEntryAsync(CreateAccountingEntryDto dto, Guid? userPublicId);
        Task<(AccountingEntryResponseDto? Entry, string? Error, bool IsNotFound, bool IsConflict)> UpdateEntryAsync(int id, CreateAccountingEntryDto dto);
        Task<bool> DeleteEntryAsync(int id);

        Task<AccountingReportResponseDto> GetReportAsync(int year, int month, DateTime? fromDate = null, DateTime? toDate = null);
        Task<(byte[] Bytes, string FileName)> ExportCsvAsync(int year, int month, DateTime? fromDate = null, DateTime? toDate = null);
    }
}
