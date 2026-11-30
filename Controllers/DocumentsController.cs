using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Organize.Data;
using Organize.Extensions;
using Organize.Models;

namespace Organize.Controllers
{
    // Metadados dos documentos comprobatórios (RF09). O upload do arquivo é evolução futura.
    [ApiController]
    [Route("Projects/{projectId:int}/documents")]
    [Authorize]
    public class DocumentsController : ControllerBase
    {
        private readonly AppDbContext _db;

        public DocumentsController(AppDbContext db) => _db = db;

        public record CreateDocumentRequest(string Filename, string? Url);
        public record DocumentResponse(int Id, string Filename, string? Url, int? UploadedBy, DateTime UploadedAt);

        private Task<bool> CanAccess(int projectId, int userId) =>
            _db.Projects.AnyAsync(p => p.Id == projectId &&
                (p.OwnerId == userId || p.Members.Any(m => m.UserId == userId)));

        [HttpGet]
        public async Task<ActionResult<IEnumerable<DocumentResponse>>> Get(int projectId)
        {
            var userId = User.GetUserId();
            if (userId is null) return Unauthorized();
            if (!await CanAccess(projectId, userId.Value)) return NotFound();

            return await _db.Documents
                .Where(d => d.ProjectId == projectId)
                .OrderByDescending(d => d.UploadedAt)
                .Select(d => new DocumentResponse(d.Id, d.Filename, d.Url, d.UploadedBy, d.UploadedAt))
                .ToListAsync();
        }

        [HttpPost]
        public async Task<ActionResult<DocumentResponse>> Post(int projectId, CreateDocumentRequest req)
        {
            var userId = User.GetUserId();
            if (userId is null) return Unauthorized();
            if (!await CanAccess(projectId, userId.Value)) return NotFound();
            if (string.IsNullOrWhiteSpace(req.Filename)) return BadRequest(new { message = "Nome do arquivo obrigatório." });

            var doc = new Document
            {
                ProjectId = projectId,
                Filename = req.Filename.Trim(),
                Url = req.Url,
                UploadedBy = userId.Value,
                UploadedAt = DateTime.UtcNow
            };
            _db.Documents.Add(doc);
            await _db.SaveChangesAsync();
            return Created($"/Projects/{projectId}/documents",
                new DocumentResponse(doc.Id, doc.Filename, doc.Url, doc.UploadedBy, doc.UploadedAt));
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int projectId, int id)
        {
            var userId = User.GetUserId();
            if (userId is null) return Unauthorized();
            if (!await CanAccess(projectId, userId.Value)) return NotFound();

            var doc = await _db.Documents.FirstOrDefaultAsync(d => d.Id == id && d.ProjectId == projectId);
            if (doc == null) return NotFound();
            _db.Documents.Remove(doc);
            await _db.SaveChangesAsync();
            return NoContent();
        }
    }
}
