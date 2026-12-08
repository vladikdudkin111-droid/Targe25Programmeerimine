using TARge25Shop.Core.Domain;
using TARge25Shop.Core.Dto;
using TARge25Shop.Core.ServiceInterface;
using TARge25Shop.Data;
using Microsoft.EntityFrameworkCore;

namespace TARge25Shop.ApplicationServices.Services
{
    public class BookServices : IBookServices
    {
        private readonly TARge25ShopContext _context;

        public BookServices(TARge25ShopContext context)
        {
            _context = context;
        }

        public async Task<Book> Create(BookCreateDto dto)
        {
            // Loome raamatu vormilt saadud andmetest.
            var book = new Book
            {
                Id = Guid.NewGuid(),
                Title = dto.Title.Trim(),
                Author = dto.Author.Trim(),
                PublishedYear = dto.PublishedYear,

                // Uus raamat on kohe laenutamiseks saadaval.
                IsAvailable = true
            };

            // Add märgib raamatu lisatavaks, SaveChangesAsync salvestab selle.
            _context.Books.Add(book);
            await _context.SaveChangesAsync();

            return book;
        }

        public async Task<List<Book>> SearchBooks(int? year, string? title, bool onlyOnLoan)
        {
            // AsNoTracking sobib otsinguks, sest tulemusi ainult kuvatakse.
            var books = _context.Books.AsNoTracking();

            // Aasta järgi filtreerime ainult siis, kui aasta on sisestatud.
            if (year.HasValue)
            {
                books = books.Where(book => book.PublishedYear == year.Value);
            }

            // Trim eemaldab äärtest tühikud, seejärel otsime täpset pealkirja.
            if (!string.IsNullOrWhiteSpace(title))
            {
                var searchTitle = title.Trim();
                books = books.Where(book => book.Title == searchTitle);
            }

            // Märgitud ruudu korral kuvame ainult laenutuses olevaid raamatuid.
            if (onlyOnLoan)
            {
                books = books.Where(book => !book.IsAvailable);
            }

            // ToListAsync käivitab päringu kõigi valitud filtritega.
            return await books
                .OrderBy(book => book.Title)
                .ThenBy(book => book.Author)
                .ToListAsync();
        }

        public async Task<List<Reader>> GetReaders()
        {
            // Valikuloendis järjestame lugejad nime, sama nime korral e-posti järgi.
            return await _context.Readers
                .AsNoTracking()
                .OrderBy(reader => reader.FullName)
                .ThenBy(reader => reader.Email)
                .ToListAsync();
        }

        public async Task<List<Loan>> GetReaderLoans(Guid readerId)
        {
            // Leiame valitud lugeja laenutused, uuemad enne.
            return await _context.Loans
                .AsNoTracking()
                .Where(loan => loan.ReaderId == readerId)
                // Include laadib ka raamatu, et saaksime kuvada selle pealkirja.
                .Include(loan => loan.Book)
                .OrderByDescending(loan => loan.LoanDate)
                .ToListAsync();
        }

        public async Task<bool> UpdateTitle(Guid bookId, string title)
        {
            // Tühi pealkiri ei sobi ka siis, kui see saadetakse otse serverile.
            if (string.IsNullOrWhiteSpace(title))
            {
                return false;
            }

            var book = await _context.Books.FindAsync(bookId);
            if (book == null)
            {
                return false;
            }

            // Muudame ainult pealkirja.
            book.Title = title.Trim();
            await _context.SaveChangesAsync();

            return true;
        }

        public async Task<bool> BorrowBook(Guid bookId, Guid readerId)
        {
            // Kontrollime, et valitud lugeja on olemas.
            if (!await _context.Readers.AnyAsync(reader => reader.Id == readerId))
            {
                return false;
            }

            // Raamatu staatus ja laenutus salvestatakse koos.
            await using var transaction = await _context.Database.BeginTransactionAsync();

            // Ainult saadaval oleva raamatu saab märkida laenutatuks.
            var updated = await _context.Books
                .Where(book => book.Id == bookId && book.IsAvailable)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(book => book.IsAvailable, false));

            if (updated == 0)
            {
                return false;
            }

            var loan = new Loan
            {
                Id = Guid.NewGuid(),
                BookId = bookId,
                ReaderId = readerId,
                LoanDate = DateTime.Now,
                ReturnDate = null
            };

            _context.Loans.Add(loan);
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return true;
        }

        public async Task<bool> ReturnLoan(Guid loanId)
        {
            // Tagastamise kuupäev ja raamatu saadavus salvestatakse koos.
            await using var transaction = await _context.Database.BeginTransactionAsync(
                System.Data.IsolationLevel.Serializable);

            var loan = await _context.Loans
                .Include(loan => loan.Book)
                .FirstOrDefaultAsync(loan => loan.Id == loanId);

            // Korduv vajutus ei tohi varasemat tagastamise kuupäeva muuta.
            if (loan == null || loan.ReturnDate.HasValue)
            {
                return false;
            }

            loan.ReturnDate = DateTime.Now;

            // Raamat on saadaval, kui sellel pole teisi aktiivseid laenutusi.
            var hasOtherActiveLoan = await _context.Loans.AnyAsync(other =>
                other.BookId == loan.BookId &&
                other.Id != loan.Id &&
                other.ReturnDate == null);

            loan.Book.IsAvailable = !hasOtherActiveLoan;

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return true;
        }

        public async Task<bool> DeleteBook(Guid bookId)
        {
            // Ka tagastatud laenutused kuuluvad lugeja ajalukku.
            // Kustutame ainult raamatu, mida pole kordagi laenutatud.
            var deletedRows = await _context.Books
                .Where(book => book.Id == bookId && !book.Loans.Any())
                .ExecuteDeleteAsync();

            return deletedRows == 1;
        }

        public async Task AddReader(string fullName, string email)
        {
            // Loome lugeja vormilt saadud andmetest.
            var reader = new Reader
            {
                Id = Guid.NewGuid(),
                FullName = fullName.Trim(),
                Email = email.Trim()
            };

            _context.Readers.Add(reader);
            await _context.SaveChangesAsync();
        }
    }
}