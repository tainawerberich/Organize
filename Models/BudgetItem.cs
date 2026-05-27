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
        
        // Novo campo para classificar entre custeio e capital
        public string ItemType { get; set; } = "custeio";

        public ICollection<Transaction> Transactions { get; set; } = new List<Transaction>();
    }
}
