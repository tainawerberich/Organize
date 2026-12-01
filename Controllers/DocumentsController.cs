using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Organize.Data;
using Organize.Extensions;
using Organize.Models;

namespace Organize.Controllers
{
    // Documentos comprobatórios do projeto (RF09): metadados + arquivo enviado (opcional)
    // ou apenas um link externo. Os arquivos ficam em Storage:Path/{projectId}/{documentId}.
    [ApiController]
    [Route("Projects/{projectId:int}/documents")]
    [Authorize]
    public class DocumentsController : ControllerBase
    {
        private const long MaxFileBytes = 10 * 1024 * 1024; // 10 MB

        private readonly AppDbContext _db;
        private readonly string _storageRoot;

        public DocumentsController(AppDbContext db, IConfiguration config, IWebHostEnvironment env)
        {
            _db = db;
            _storageRoot = Path.GetFullPath(
                config["Storage:Path"] ?? Path.Combine(env.ContentRootPath, "uploads"));
        }

        public record CreateDocumentRequest(string Filename, string? Url);
        public record DocumentResponse(
            int Id, string Filename, string? Url, bool HasFile, int? UploadedBy, DateTime UploadedAt);

        private string FilePath(int projectId, int documentId) =>
            Path.Combine(_storageRoot, projectId.ToString(), documentId.ToString());

        private DocumentResponse ToResponse(Document d) => new(
            d.Id, d.Filename, d.Url, System.IO.File.Exists(FilePath(d.ProjectId, d.Id)),
            d.UploadedBy, d.UploadedAt);

        private Task<bool> CanAccess(int projectId, int userId) =>
            _db.Projects.AnyAsync(p => p.Id == projectId &&
                (p.OwnerId == userId || p.Members.Any(m => m.UserId == userId)));

        [HttpGet]
        public async Task<ActionResult<IEnumerable<DocumentResponse>>> Get(int projectId)
        {
            var userId = User.GetUserId();
            if (userId is null) return Unauthorized();
            if (!await CanAccess(projectId, userId.Value)) return NotFound();

            var docs = await _db.Documents
                .Where(d => d.ProjectId == projectId)
                .OrderByDescending(d => d.UploadedAt)
                .ToListAsync();
            return docs.Select(ToResponse).ToList();
        }

        // Registro só com metadados (e link opcional)
        [HttpPost]
        public async Task<ActionResult<DocumentResponse>> Post(int projectId, CreateDocumentRequest req)
        {
            var userId = User.GetUserId();
            if (userId is null) return Unauthorized();
            if (!await CanAccess(projectId, userId.Value)) return NotFound();
            if (string.IsNullOrWhiteSpace(req.Filename))
                return BadRequest(new { message = "Nome do arquivo obrigatório." });

            var doc = new Document
            {
                ProjectId = projectId,
                Filename = req.Filename.Trim(),
                Url = string.IsNullOrWhiteSpace(req.Url) ? null : req.Url.Trim(),
                UploadedBy = userId.Value,
                UploadedAt = DateTime.UtcNow
            };
            _db.Documents.Add(doc);
            await _db.SaveChangesAsync();
            return Created($"/Projects/{projectId}/documents", ToResponse(doc));
        }

        // Upload real do arquivo (multipart/form-data, campo "file")
        [HttpPost("upload")]
        [RequestSizeLimit(MaxFileBytes + 1024 * 1024)]
        public async Task<ActionResult<DocumentResponse>> Upload(int projectId, IFormFile file)
        {
            var userId = User.GetUserId();
            if (userId is null) return Unauthorized();
            if (!await CanAccess(projectId, userId.Value)) return NotFound();
            if (file == null || file.Length == 0)
                return BadRequest(new { message = "Arquivo vazio." });
            if (file.Length > MaxFileBytes)
                return BadRequest(new { message = "O arquivo excede o limite de 10 MB." });

            var doc = new Document
            {
                ProjectId = projectId,
                Filename = Path.GetFileName(file.FileName),
                UploadedBy = userId.Value,
                UploadedAt = DateTime.UtcNow
            };
            _db.Documents.Add(doc);
            await _db.SaveChangesAsync(); // gera o Id usado como nome do arquivo em disco

            try
            {
                var path = FilePath(projectId, doc.Id);
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                await using var stream = System.IO.File.Create(path);
                await file.CopyToAsync(stream);
            }
            catch
            {
                _db.Documents.Remove(doc);
                await _db.SaveChangesAsync();
                throw;
            }

            return Created($"/Projects/{projectId}/documents", ToResponse(doc));
        }

        [HttpGet("{id:int}/download")]
        public async Task<IActionResult> Download(int projectId, int id)
        {
            var userId = User.GetUserId();
            if (userId is null) return Unauthorized();
            if (!await CanAccess(projectId, userId.Value)) return NotFound();

            var doc = await _db.Documents.FirstOrDefaultAsync(d => d.Id == id && d.ProjectId == projectId);
            var path = FilePath(projectId, id);
            if (doc == null || !System.IO.File.Exists(path)) return NotFound();

            return PhysicalFile(path, "application/octet-stream", doc.Filename);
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

            var path = FilePath(projectId, id);
            if (System.IO.File.Exists(path)) System.IO.File.Delete(path);
            return NoContent();
        }
    }
}
