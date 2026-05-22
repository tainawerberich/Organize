namespace Organize.Models
{
    public class BudgetItem
    {
        public int Id { get; set; }
        public int ProjectId { get; set; }
        public Project Project { get; set; } = null!;
        public string Title { get; set; } = null!;
        public decimal AmountPlanned { get; set; }
        public string? Category { get; set; }
        public string? Notes { get; set; }

        public ICollection<Transaction> Transactions { get; set; } = new List<Transaction>();
    }
}
