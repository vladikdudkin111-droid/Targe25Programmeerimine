using TARge25Shop.Core.Domain;

namespace TARge25Shop.LibraryTest.Mock
{
    public class MockLibraryData
    {
        public Book BookA { get; } = new Book
        {
            Id = Guid.NewGuid(),
            Title = "Tarkvara testimine",
            Author = "Mari Tamm",
            PublishedYear = 2020,
            IsAvailable = true
        };

        public Book BookB { get; } = new Book
        {
            Id = Guid.NewGuid(),
            Title = "Andmebaaside alused",
            Author = "Jaan Kask",
            PublishedYear = 2010,
            IsAvailable = false
        };

        public Book BookC { get; } = new Book
        {
            Id = Guid.NewGuid(),
            Title = "Veebirakendused",
            Author = "Liis Saar",
            PublishedYear = 2020,
            IsAvailable = true
        };

        public Reader ReaderA { get; } = new Reader
        {
            Id = Guid.NewGuid(),
            FullName = "Kati Kask",
            Email = "kati.kask@example.test"
        };

        public Loan ActiveLoan { get; }

        public MockLibraryData()
        {
            ActiveLoan = new Loan
            {
                Id = Guid.NewGuid(),
                BookId = BookB.Id,
                ReaderId = ReaderA.Id,
                LoanDate = new DateTime(2025, 2, 10),
                ReturnDate = null
            };
        }
    }
}
