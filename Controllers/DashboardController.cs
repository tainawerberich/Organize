using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Organize.Data;

namespace Organize.Controllers
{
    [ApiController]
    [Route("[controller]")]
    [Authorize]
    public class DashboardController : ControllerBase
    {
        private readonly AppDbContext _db;

        public DashboardController(AppDbContext db)
        {
            _db = db;
        }

        public record SummaryResponse(
            int ProjectsCount,
            int TransactionsCount,
            decimal TotalPlanned,
            decimal TotalRealized
        );

        [HttpGet("summary")]
        public async Task<ActionResult<SummaryResponse>> Summary()
        {
            var projectsCount = await _db.Projects.CountAsync();
            var transactionsCount = await _db.Transactions.CountAsync();
            var totalPlanned = await _db.BudgetItems.SumAsync(b => (decimal?)b.AmountPlanned) ?? 0m;
            var totalRealized = await _db.Transactions.SumAsync(t => (decimal?)t.Amount) ?? 0m;

            return new SummaryResponse(projectsCount, transactionsCount, totalPlanned, totalRealized);
        }
    }
}
