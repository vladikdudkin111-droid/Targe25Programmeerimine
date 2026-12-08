namespace TARge25Shop.Core.Domain
{
    public class Book
    {
        public Guid Id { get; set; }
        public required string Title { get; set; }
        public required string Author { get; set; }
        public int PublishedYear { get; set; }
        public bool IsAvailable { get; set; } = true;

        // Sama raamatut saab aja jooksul mitu korda laenutada.
        public ICollection<Loan> Loans { get; set; } = new List<Loan>();
    }
}