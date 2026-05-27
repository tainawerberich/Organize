namespace Organize.Models
{
    public class Transaction
    {
        public int Id { get; set; }
        public int ProjectId { get; set; }
        public Project Project { get; set; } = null!;
        public int? BudgetItemId { get; set; }
        public BudgetItem? BudgetItem { get; set; }
        public decimal Amount { get; set; }
        public DateTime Date { get; set; } = DateTime.UtcNow;
        public string? Description { get; set; }
        public string Type { get; set; } = "expense"; // "expense" or "revenue"
        public int RecordedById { get; set; }
        public User RecordedBy { get; set; } = null!;
    }
}
