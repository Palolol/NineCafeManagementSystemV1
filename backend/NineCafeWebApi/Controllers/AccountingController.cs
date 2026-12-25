using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using NineCafeWebApi.Authorization;
using NineCafeWebApi.DTOs.Accounting;
using NineCafeWebApi.Services.Accounting;

namespace NineCafeWebApi.Controllers
{
    [Route("api/accounting")]
    [ApiController]
    [HasPermission(Perm.ACCOUNTING_READ)]
    public class AccountingController : ControllerBase
    {
        private readonly IAccountingService _accountingService;

        public AccountingController(IAccountingService accountingService)
        {
            _accountingService = accountingService;
        }

        // GET: api/accounting?year=&month=&type=&category=&paymentMethod=&search=
        [HttpGet]
        public async Task<ActionResult<IEnumerable<AccountingEntryResponseDto>>> GetEntries(
            [FromQuery] int? year = null,
            [FromQuery] int? month = null,
            [FromQuery] string? type = null,
            [FromQuery] string? category = null,
            [FromQuery] string? paymentMethod = null,
            [FromQuery] string? search = null)
        {
            var entries = await _accountingService.GetEntriesAsync(year, month, type, category, paymentMethod, search);
            return Ok(entries);
        }

        // GET: api/accounting/5
        [HttpGet("{id}")]
        public async Task<ActionResult<AccountingEntryResponseDto>> GetEntry(int id)
        {
            var entry = await _accountingService.GetEntryByIdAsync(id);
            if (entry == null)
            {
                return NotFound(new { message = $"Accounting entry with ID {id} was not found." });
            }
            return Ok(entry);
        }

        // POST: api/accounting
        [HttpPost]
        [HasPermission(Perm.ACCOUNTING_CREATE)]
        public async Task<ActionResult<AccountingEntryResponseDto>> CreateEntry([FromBody] CreateAccountingEntryDto dto)
        {
            Guid? userPublicId = null;
            var claim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (Guid.TryParse(claim, out var parsed))
            {
                userPublicId = parsed;
            }

            var (entry, error, isConflict) = await _accountingService.CreateEntryAsync(dto, userPublicId);
            if (error != null)
            {
                return isConflict
                    ? Conflict(new { message = error })
                    : BadRequest(new { message = error });
            }

            return CreatedAtAction(nameof(GetEntry), new { id = entry!.Id }, entry);
        }

        // PUT: api/accounting/5
        [HttpPut("{id}")]
        [HasPermission(Perm.ACCOUNTING_UPDATE)]
        public async Task<ActionResult<AccountingEntryResponseDto>> UpdateEntry(int id, [FromBody] CreateAccountingEntryDto dto)
        {
            var (entry, error, isNotFound, isConflict) = await _accountingService.UpdateEntryAsync(id, dto);
            if (error != null)
            {
                if (isNotFound) return NotFound(new { message = error });
                if (isConflict) return Conflict(new { message = error });
                return BadRequest(new { message = error });
            }

            return Ok(entry);
        }

        // DELETE: api/accounting/5
        [HttpDelete("{id}")]
        [HasPermission(Perm.ACCOUNTING_DELETE)]
        public async Task<IActionResult> DeleteEntry(int id)
        {
            var deleted = await _accountingService.DeleteEntryAsync(id);
            if (!deleted)
            {
                return NotFound(new { message = $"Accounting entry with ID {id} was not found." });
            }
            return NoContent();
        }

        // GET: api/accounting/report?year=2026&month=12&fromDate=&toDate=
        [HttpGet("report")]
        public async Task<ActionResult<AccountingReportResponseDto>> GetReport(
            [FromQuery] int? year = null,
            [FromQuery] int? month = null,
            [FromQuery] DateTime? fromDate = null,
            [FromQuery] DateTime? toDate = null)
        {
            var now = DateTime.UtcNow;
            var reportYear = year ?? now.Year;
            var reportMonth = month ?? now.Month;

            if (reportMonth < 1 || reportMonth > 12)
                return BadRequest(new { message = "Month must be between 1 and 12." });

            if (reportYear < 2000 || reportYear > 2100)
                return BadRequest(new { message = "Invalid year." });

            if (fromDate.HasValue && toDate.HasValue && fromDate.Value.Date > toDate.Value.Date)
                return BadRequest(new { message = "fromDate cannot be after toDate." });

            var report = await _accountingService.GetReportAsync(reportYear, reportMonth, fromDate, toDate);
            return Ok(report);
        }

        // GET: api/accounting/export-csv?year=2026&month=12&fromDate=&toDate=
        [HttpGet("export-csv")]
        public async Task<IActionResult> ExportCsv(
            [FromQuery] int? year = null,
            [FromQuery] int? month = null,
            [FromQuery] DateTime? fromDate = null,
            [FromQuery] DateTime? toDate = null)
        {
            var now = DateTime.UtcNow;
            var reportYear = year ?? now.Year;
            var reportMonth = month ?? now.Month;

            if (reportMonth < 1 || reportMonth > 12)
                return BadRequest(new { message = "Month must be between 1 and 12." });

            if (reportYear < 2000 || reportYear > 2100)
                return BadRequest(new { message = "Invalid year." });

            if (fromDate.HasValue && toDate.HasValue && fromDate.Value.Date > toDate.Value.Date)
                return BadRequest(new { message = "fromDate cannot be after toDate." });

            var (bytes, fileName) = await _accountingService.ExportCsvAsync(reportYear, reportMonth, fromDate, toDate);
            return File(bytes, "text/csv; charset=utf-8", fileName);
        }
    }
}
