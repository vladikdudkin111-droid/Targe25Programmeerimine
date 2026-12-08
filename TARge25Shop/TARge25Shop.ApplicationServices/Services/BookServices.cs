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
    }
}