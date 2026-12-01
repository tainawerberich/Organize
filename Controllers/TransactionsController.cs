using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Organize.Data;
using Organize.Extensions;
using Organize.Models;

namespace Organize.Controllers
{
    [ApiController]
    [Route("[controller]")]
    [Authorize]
    public class TransactionsController : ControllerBase
    {
        private readonly AppDbContext _db;

        public TransactionsController(AppDbContext db)
        {
            _db = db;
        }

        private IQueryable<int> UserProjectIds(int userId) =>
            _db.Projects
                .Where(p => p.OwnerId == userId || p.Members.Any(m => m.UserId == userId))
                .Select(p => p.Id);

        [HttpGet]
        public async Task<ActionResult<IEnumerable<Transaction>>> Get()
        {
            var userId = User.GetUserId();
            if (userId is null) return Unauthorized();

            return await _db.Transactions
                .Where(t => UserProjectIds(userId.Value).Contains(t.ProjectId))
                .ToListAsync();
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<Transaction>> Get(int id)
        {
            var userId = User.GetUserId();
            if (userId is null) return Unauthorized();

            var t = await _db.Transactions
                .Where(x => x.Id == id && UserProjectIds(userId.Value).Contains(x.ProjectId))
                .FirstOrDefaultAsync();
            if (t == null) return NotFound();
            return t;
        }

        [HttpPost]
        public async Task<ActionResult<Transaction>> Post(Transaction t)
        {
            var userId = User.GetUserId();
            if (userId is null) return Unauthorized();

            if (!await UserProjectIds(userId.Value).AnyAsync(id => id == t.ProjectId))
                return Forbid();

            if (t.BudgetItemId != null &&
                !await _db.BudgetItems.AnyAsync(b => b.Id == t.BudgetItemId && b.ProjectId == t.ProjectId))
                return BadRequest(new { message = "O item de orçamento não pertence ao projeto." });

            t.RecordedById = userId.Value;
            _db.Transactions.Add(t);
            await _db.SaveChangesAsync();
            return CreatedAtAction(nameof(Get), new { id = t.Id }, t);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> Put(int id, Transaction t)
        {
            var userId = User.GetUserId();
            if (userId is null) return Unauthorized();
            if (id != t.Id) return BadRequest();

            var existing = await _db.Transactions
                .Where(x => x.Id == id && UserProjectIds(userId.Value).Contains(x.ProjectId))
                .FirstOrDefaultAsync();
            if (existing == null) return NotFound();

            if (t.BudgetItemId != null &&
                !await _db.BudgetItems.AnyAsync(b => b.Id == t.BudgetItemId && b.ProjectId == existing.ProjectId))
                return BadRequest(new { message = "O item de orçamento não pertence ao projeto." });

            existing.Amount = t.Amount;
            existing.Date = t.Date;
            existing.Description = t.Description;
            existing.Type = t.Type;
            existing.BudgetItemId = t.BudgetItemId;

            try
            {
                await _db.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!await _db.Transactions.AnyAsync(x => x.Id == id)) return NotFound();
                throw;
            }
            return NoContent();
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var userId = User.GetUserId();
            if (userId is null) return Unauthorized();

            var t = await _db.Transactions
                .Where(x => x.Id == id && UserProjectIds(userId.Value).Contains(x.ProjectId))
                .FirstOrDefaultAsync();
            if (t == null) return NotFound();
            _db.Transactions.Remove(t);
            await _db.SaveChangesAsync();
            return NoContent();
        }
    }
}
