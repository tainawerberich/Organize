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
    public class ProjectsController : ControllerBase
    {
        private readonly AppDbContext _db;
        private readonly string _storageRoot;

        public ProjectsController(AppDbContext db, IConfiguration config, IWebHostEnvironment env)
        {
            _db = db;
            _storageRoot = Path.GetFullPath(
                config["Storage:Path"] ?? Path.Combine(env.ContentRootPath, "uploads"));
        }

        private IQueryable<Project> UserProjects(int userId) =>
            _db.Projects.Where(p =>
                p.OwnerId == userId ||
                p.Members.Any(m => m.UserId == userId));

        [HttpGet]
        public async Task<ActionResult<IEnumerable<Project>>> Get()
        {
            var userId = User.GetUserId();
            if (userId is null) return Unauthorized();

            return await UserProjects(userId.Value).ToListAsync();
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<Project>> Get(int id)
        {
            var userId = User.GetUserId();
            if (userId is null) return Unauthorized();

            var project = await UserProjects(userId.Value).FirstOrDefaultAsync(p => p.Id == id);
            if (project == null) return NotFound();
            return project;
        }

        [HttpPost]
        public async Task<ActionResult<Project>> Post(Project project)
        {
            var userId = User.GetUserId();
            if (userId is null) return Unauthorized();

            project.OwnerId = userId.Value;
            project.CreatedAt = DateTime.UtcNow;
            _db.Projects.Add(project);
            await _db.SaveChangesAsync();
            return CreatedAtAction(nameof(Get), new { id = project.Id }, project);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> Put(int id, Project project)
        {
            var userId = User.GetUserId();
            if (userId is null) return Unauthorized();
            if (id != project.Id) return BadRequest();

            var existing = await UserProjects(userId.Value).FirstOrDefaultAsync(p => p.Id == id);
            if (existing == null) return NotFound();

            existing.Title = project.Title;
            existing.Description = project.Description;
            existing.StartDate = project.StartDate;
            existing.EndDate = project.EndDate;

            try
            {
                await _db.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!await UserProjects(userId.Value).AnyAsync(p => p.Id == id)) return NotFound();
                throw;
            }
            return NoContent();
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var userId = User.GetUserId();
            if (userId is null) return Unauthorized();

            var project = await UserProjects(userId.Value).FirstOrDefaultAsync(p => p.Id == id);
            if (project == null) return NotFound();
            // Excluir leva itens, transações e documentos junto: só o dono pode
            if (project.OwnerId != userId.Value) return Forbid();
            _db.Projects.Remove(project);
            await _db.SaveChangesAsync();

            // Remove os arquivos enviados para os documentos do projeto
            var dir = Path.Combine(_storageRoot, id.ToString());
            if (Directory.Exists(dir)) Directory.Delete(dir, recursive: true);
            return NoContent();
        }
    }
}
