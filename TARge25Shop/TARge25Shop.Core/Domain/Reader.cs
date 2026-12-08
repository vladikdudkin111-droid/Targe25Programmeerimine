namespace TARge25Shop.Core.Domain
{
    public class Reader
    {
        public Guid Id { get; set; }
        public required string FullName { get; set; }
        public required string Email { get; set; }

        public ICollection<Loan> Loans { get; set; } = new List<Loan>();
    }
}