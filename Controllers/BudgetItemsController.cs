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
    public class BudgetItemsController : ControllerBase
    {
        private readonly AppDbContext _db;

        public BudgetItemsController(AppDbContext db)
        {
            _db = db;
        }

        private IQueryable<int> UserProjectIds(int userId) =>
            _db.Projects
                .Where(p => p.OwnerId == userId || p.Members.Any(m => m.UserId == userId))
                .Select(p => p.Id);

        [HttpGet]
        public async Task<ActionResult<IEnumerable<BudgetItem>>> Get()
        {
            var userId = User.GetUserId();
            if (userId is null) return Unauthorized();

            return await _db.BudgetItems
                .Where(b => UserProjectIds(userId.Value).Contains(b.ProjectId))
                .ToListAsync();
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<BudgetItem>> Get(int id)
        {
            var userId = User.GetUserId();
            if (userId is null) return Unauthorized();

            var item = await _db.BudgetItems
                .Where(b => b.Id == id && UserProjectIds(userId.Value).Contains(b.ProjectId))
                .FirstOrDefaultAsync();
            if (item == null) return NotFound();
            return item;
        }

        [HttpPost]
        public async Task<ActionResult<BudgetItem>> Post(BudgetItem item)
        {
            var userId = User.GetUserId();
            if (userId is null) return Unauthorized();

            if (!await UserProjectIds(userId.Value).AnyAsync(id => id == item.ProjectId))
                return Forbid();

            _db.BudgetItems.Add(item);
            await _db.SaveChangesAsync();
            return CreatedAtAction(nameof(Get), new { id = item.Id }, item);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> Put(int id, BudgetItem item)
        {
            var userId = User.GetUserId();
            if (userId is null) return Unauthorized();
            if (id != item.Id) return BadRequest();

            var existing = await _db.BudgetItems
                .Where(b => b.Id == id && UserProjectIds(userId.Value).Contains(b.ProjectId))
                .FirstOrDefaultAsync();
            if (existing == null) return NotFound();

            existing.Title = item.Title;
            existing.AmountPlanned = item.AmountPlanned;
            existing.Category = item.Category;
            existing.Notes = item.Notes;
            existing.ItemType = item.ItemType;

            try
            {
                await _db.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!await _db.BudgetItems.AnyAsync(b => b.Id == id)) return NotFound();
                throw;
            }
            return NoContent();
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var userId = User.GetUserId();
            if (userId is null) return Unauthorized();

            var item = await _db.BudgetItems
                .Where(b => b.Id == id && UserProjectIds(userId.Value).Contains(b.ProjectId))
                .FirstOrDefaultAsync();
            if (item == null) return NotFound();
            _db.BudgetItems.Remove(item);
            await _db.SaveChangesAsync();
            return NoContent();
        }
    }
}
