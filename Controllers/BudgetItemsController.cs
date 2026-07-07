using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Organize.Data;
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

        [HttpGet]
        public async Task<ActionResult<IEnumerable<BudgetItem>>> Get()
        {
            return await _db.BudgetItems.ToListAsync();
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<BudgetItem>> Get(int id)
        {
            var item = await _db.BudgetItems.FindAsync(id);
            if (item == null) return NotFound();
            return item;
        }

        [HttpPost]
        public async Task<ActionResult<BudgetItem>> Post(BudgetItem item)
        {
            _db.BudgetItems.Add(item);
            await _db.SaveChangesAsync();
            return CreatedAtAction(nameof(Get), new { id = item.Id }, item);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> Put(int id, BudgetItem item)
        {
            if (id != item.Id) return BadRequest();
            _db.Entry(item).State = EntityState.Modified;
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
            var item = await _db.BudgetItems.FindAsync(id);
            if (item == null) return NotFound();
            _db.BudgetItems.Remove(item);
            await _db.SaveChangesAsync();
            return NoContent();
        }
    }
}
