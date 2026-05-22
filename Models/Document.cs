namespace Organize.Models
{
    public class Document
    {
        public int Id { get; set; }
        public int ProjectId { get; set; }
        public Project Project { get; set; } = null!;
        public string Filename { get; set; } = null!;
        public string? Url { get; set; }
        public int? UploadedBy { get; set; }
        public User? UploadedByUser { get; set; }
        public DateTime UploadedAt { get; set; } = DateTime.UtcNow;
    }
}
