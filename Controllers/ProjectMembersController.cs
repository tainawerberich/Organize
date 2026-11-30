using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Organize.Data;
using Organize.Extensions;
using Organize.Models;

namespace Organize.Controllers
{
    [ApiController]
    [Route("Projects/{projectId:int}/members")]
    [Authorize]
    public class ProjectMembersController : ControllerBase
    {
        private readonly AppDbContext _db;

        public ProjectMembersController(AppDbContext db) => _db = db;

        public record AddMemberRequest(string Email, string? Role);
        public record MemberResponse(int Id, int UserId, string Name, string Email, string Role, DateTime JoinedAt);

        private Task<bool> CanAccess(int projectId, int userId) =>
            _db.Projects.AnyAsync(p => p.Id == projectId &&
                (p.OwnerId == userId || p.Members.Any(m => m.UserId == userId)));

        [HttpGet]
        public async Task<ActionResult<IEnumerable<MemberResponse>>> Get(int projectId)
        {
            var userId = User.GetUserId();
            if (userId is null) return Unauthorized();
            if (!await CanAccess(projectId, userId.Value)) return NotFound();

            return await _db.ProjectMembers
                .Where(m => m.ProjectId == projectId)
                .Select(m => new MemberResponse(m.Id, m.UserId, m.User!.Name, m.User.Email, m.Role, m.JoinedAt))
                .ToListAsync();
        }

        // Somente o dono do projeto associa membros (RF04)
        [HttpPost]
        public async Task<ActionResult<MemberResponse>> Post(int projectId, AddMemberRequest req)
        {
            var userId = User.GetUserId();
            if (userId is null) return Unauthorized();

            var project = await _db.Projects.FirstOrDefaultAsync(p => p.Id == projectId);
            if (project == null || !await CanAccess(projectId, userId.Value)) return NotFound();
            if (project.OwnerId != userId.Value) return Forbid();

            var email = req.Email.Trim().ToLower();
            var user = await _db.Users.FirstOrDefaultAsync(u => u.Email.ToLower() == email);
            if (user == null) return NotFound(new { message = "Usuário não encontrado." });
            if (user.Id == project.OwnerId ||
                await _db.ProjectMembers.AnyAsync(m => m.ProjectId == projectId && m.UserId == user.Id))
                return Conflict(new { message = "Usuário já participa do projeto." });

            var member = new ProjectMember
            {
                ProjectId = projectId,
                UserId = user.Id,
                Role = string.IsNullOrWhiteSpace(req.Role) ? "member" : req.Role!.Trim(),
                JoinedAt = DateTime.UtcNow
            };
            _db.ProjectMembers.Add(member);
            await _db.SaveChangesAsync();

            return Created($"/Projects/{projectId}/members",
                new MemberResponse(member.Id, user.Id, user.Name, user.Email, member.Role, member.JoinedAt));
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int projectId, int id)
        {
            var userId = User.GetUserId();
            if (userId is null) return Unauthorized();

            var project = await _db.Projects.FirstOrDefaultAsync(p => p.Id == projectId);
            if (project == null || !await CanAccess(projectId, userId.Value)) return NotFound();
            if (project.OwnerId != userId.Value) return Forbid();

            var member = await _db.ProjectMembers.FirstOrDefaultAsync(m => m.Id == id && m.ProjectId == projectId);
            if (member == null) return NotFound();
            _db.ProjectMembers.Remove(member);
            await _db.SaveChangesAsync();
            return NoContent();
        }
    }
}
