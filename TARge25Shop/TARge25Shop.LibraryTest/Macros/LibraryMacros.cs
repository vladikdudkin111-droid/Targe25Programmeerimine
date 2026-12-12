using TARge25Shop.Core.Domain;
using TARge25Shop.Data;
using TARge25Shop.LibraryTest.Mock;

namespace TARge25Shop.LibraryTest.Macros
{
    public class LibraryMacros : IMacros
    {
        private readonly TARge25ShopContext _context;

        public LibraryMacros(TARge25ShopContext context)
        {
            _context = context;
        }

        // Iga testi alguses on Kati käes raamat B.
        public MockLibraryData AddLibraryData()
        {
            var data = new MockLibraryData();
            _context.Books.AddRange(data.BookA, data.BookB, data.BookC);
            _context.Readers.Add(data.ReaderA);
            _context.Loans.Add(data.ActiveLoan);
            _context.SaveChanges();
            _context.ChangeTracker.Clear();
            return data;
        }

        public Loan AddReturnedLoan(MockLibraryData data)
        {
            var loan = new Loan
            {
                Id = Guid.NewGuid(),
                BookId = data.BookA.Id,
                ReaderId = data.ReaderA.Id,
                LoanDate = new DateTime(2025, 1, 5),
                ReturnDate = new DateTime(2025, 1, 12)
            };

            _context.Loans.Add(loan);
            _context.SaveChanges();
            _context.ChangeTracker.Clear();
            return loan;
        }

        public Loan AddOtherReaderLoan(MockLibraryData data)
        {
            var reader = new Reader
            {
                Id = Guid.NewGuid(),
                FullName = "Mati Mets",
                Email = "mati.mets@example.test"
            };
            var book = _context.Books.Single(b => b.Id == data.BookC.Id);
            book.IsAvailable = false;

            var loan = new Loan
            {
                Id = Guid.NewGuid(),
                BookId = book.Id,
                ReaderId = reader.Id,
                LoanDate = new DateTime(2025, 2, 15),
                ReturnDate = null
            };

            _context.Readers.Add(reader);
            _context.Loans.Add(loan);
            _context.SaveChanges();
            _context.ChangeTracker.Clear();
            return loan;
        }
    }
}
