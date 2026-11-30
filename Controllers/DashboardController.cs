using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Organize.Data;
using Organize.Extensions;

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
            var userId = User.GetUserId();
            if (userId is null) return Unauthorized();

            var userProjectIds = _db.Projects
                .Where(p => p.OwnerId == userId.Value || p.Members.Any(m => m.UserId == userId.Value))
                .Select(p => p.Id);

            var projectsCount = await userProjectIds.CountAsync();
            var transactionsCount = await _db.Transactions.CountAsync(t => userProjectIds.Contains(t.ProjectId));
            var totalPlanned = await _db.BudgetItems
                .Where(b => userProjectIds.Contains(b.ProjectId))
                .SumAsync(b => (decimal?)b.AmountPlanned) ?? 0m;
            var totalRealized = await _db.Transactions
                .Where(t => userProjectIds.Contains(t.ProjectId))
                .SumAsync(t => (decimal?)t.Amount) ?? 0m;

            return new SummaryResponse(projectsCount, transactionsCount, totalPlanned, totalRealized);
        }

        public record BudgetReportRow(
            int BudgetItemId, int ProjectId, string Title, string? Category, string ItemType,
            decimal Planned, decimal Realized, decimal Balance);

        // Orçado x realizado por item (despesas vinculadas ao item)
        [HttpGet("budget-report")]
        public async Task<ActionResult<IEnumerable<BudgetReportRow>>> BudgetReport([FromQuery] int? projectId)
        {
            var userId = User.GetUserId();
            if (userId is null) return Unauthorized();

            var userProjectIds = _db.Projects
                .Where(p => p.OwnerId == userId.Value || p.Members.Any(m => m.UserId == userId.Value))
                .Select(p => p.Id);

            var items = _db.BudgetItems.Where(b => userProjectIds.Contains(b.ProjectId));
            if (projectId is not null) items = items.Where(b => b.ProjectId == projectId.Value);

            var rows = await items
                .Select(b => new
                {
                    b.Id, b.ProjectId, b.Title, b.Category, b.ItemType, b.AmountPlanned,
                    Realized = b.Transactions.Where(t => t.Type == "expense").Sum(t => (decimal?)t.Amount) ?? 0m
                })
                .ToListAsync();

            return rows.Select(r => new BudgetReportRow(r.Id, r.ProjectId, r.Title, r.Category, r.ItemType,
                r.AmountPlanned, r.Realized, r.AmountPlanned - r.Realized)).ToList();
        }
    }
}
