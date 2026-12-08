using TARge25Shop.Core.Domain;

namespace TARge25Shop.Models.Library
{
    public class LibrarySearchViewModel
    {
        public int? Year { get; set; }
        public string? Title { get; set; }
        public bool OnlyOnLoan { get; set; }
        public Guid? ReaderId { get; set; }

        public List<Book> Books { get; set; } = new();
        public List<Reader> Readers { get; set; } = new();
        public List<Loan> Loans { get; set; } = new();
    }
}