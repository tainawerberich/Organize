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
    public class TransactionsController : ControllerBase
    {
        private readonly AppDbContext _db;

        public TransactionsController(AppDbContext db)
        {
            _db = db;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<Transaction>>> Get()
        {
            return await _db.Transactions.ToListAsync();
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<Transaction>> Get(int id)
        {
            var t = await _db.Transactions.FindAsync(id);
            if (t == null) return NotFound();
            return t;
        }

        [HttpPost]
        public async Task<ActionResult<Transaction>> Post(Transaction t)
        {
            _db.Transactions.Add(t);
            await _db.SaveChangesAsync();
            return CreatedAtAction(nameof(Get), new { id = t.Id }, t);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> Put(int id, Transaction t)
        {
            if (id != t.Id) return BadRequest();
            _db.Entry(t).State = EntityState.Modified;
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
            var t = await _db.Transactions.FindAsync(id);
            if (t == null) return NotFound();
            _db.Transactions.Remove(t);
            await _db.SaveChangesAsync();
            return NoContent();
        }
    }
}
