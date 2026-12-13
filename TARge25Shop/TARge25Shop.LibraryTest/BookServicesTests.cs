using Microsoft.EntityFrameworkCore;
using TARge25Shop.Core.Dto;
using TARge25Shop.Core.ServiceInterface;
using TARge25Shop.Data;
using TARge25Shop.LibraryTest.Macros;

namespace TARge25Shop.LibraryTest
{
    public class BookServicesTests : TestBase
    {
        // X1. Uus raamat salvestub ja on kohe saadaval.
        [Fact]
        public async Task Should_SaveAvailableBook_WhenBookIsCreated()
        {
            //arrange
            BookCreateDto dto = MockBookData();
            var db = Svc<TARge25ShopContext>();

            //act
            var result = await Svc<IBookServices>().Create(dto);

            //assert
            var saved = await db.Books.AsNoTracking().SingleAsync(b => b.Id == result.Id);
            Assert.NotEqual(Guid.Empty, saved.Id);
            Assert.Equal(dto.Title, saved.Title);
            Assert.Equal(dto.Author, saved.Author);
            Assert.Equal(dto.PublishedYear, saved.PublishedYear);
            Assert.True(saved.IsAvailable);
        }

        // X2. Aastal 2020 ilmusid ainult raamatud A ja C.
        [Fact]
        public async Task Should_ReturnBooksAAndC_WhenSearchByYear2020()
        {
            //arrange
            int year = 2020;

            //act
            var result = await Svc<IBookServices>().SearchBooks(year, null, false);

            //assert
            Assert.Equal(2, result.Count);
            Assert.Contains(result, b => b.Id == Data.BookA.Id);
            Assert.Contains(result, b => b.Id == Data.BookC.Id);
            Assert.DoesNotContain(result, b => b.Id == Data.BookB.Id);
        }

        // X3. Olemasolev pealkiri annab õige raamatu, puuduv pealkiri tühja nimekirja.
        [Theory]
        [InlineData("Andmebaaside alused", true)]
        [InlineData("Puuduv raamat", false)]
        public async Task Should_ReturnMatchingBookOrEmptyList_WhenSearchByTitle(string title, bool bookExists)
        {
            //arrange
            var service = Svc<IBookServices>();

            //act
            var result = await service.SearchBooks(null, title, false);

            //assert
            if (bookExists)
            {
                var book = Assert.Single(result);
                Assert.Equal(Data.BookB.Id, book.Id);
                Assert.Equal(title, book.Title);
            }
            else
            {
                Assert.Empty(result);
            }
        }

        // X4. Tagastatud raamat jääb ajalukku, kuid ei ole enam laenutuses.
        [Fact]
        public async Task Should_ReturnOnlyBorrowedBooks_WhenOnlyOnLoanIsTrue()
        {
            //arrange
            var returned = Svc<LibraryMacros>().AddReturnedLoan(Data);

            //act
            var books = await Svc<IBookServices>().SearchBooks(null, null, true);
            var history = await Svc<IBookServices>().GetReaderLoans(Data.ReaderA.Id);

            //assert
            var book = Assert.Single(books);
            Assert.Equal(Data.BookB.Id, book.Id);
            Assert.False(book.IsAvailable);
            var active = Assert.Single(history, l => l.BookId == book.Id);
            Assert.Equal(Data.ActiveLoan.Id, active.Id);
            Assert.Null(active.ReturnDate);
            Assert.Contains(history, l => l.Id == returned.Id && l.ReturnDate != null);
            Assert.DoesNotContain(books, b => b.Id == returned.BookId);
        }

        // X5. Pealkirja muutmisel jääb autor samaks.
        [Fact]
        public async Task Should_SaveNewTitle_WhenBookTitleIsUpdated()
        {
            //arrange
            var bookId = Data.BookA.Id;
            string newTitle = "Tarkvara testimise käsiraamat";
            var db = Svc<TARge25ShopContext>();

            //act
            var result = await Svc<IBookServices>().UpdateTitle(bookId, newTitle);

            //assert
            Assert.True(result);
            var saved = await db.Books.AsNoTracking().SingleAsync(b => b.Id == bookId);
            Assert.Equal(newTitle, saved.Title);
            Assert.Equal(Data.BookA.Author, saved.Author);
        }

        // X6. Tagastamisel salvestub kuupäev ja raamat on jälle saadaval.
        [Fact]
        public async Task Should_SetReturnDateAndMakeBookAvailable_WhenLoanIsReturned()
        {
            //arrange
            var loanId = Data.ActiveLoan.Id;
            var db = Svc<TARge25ShopContext>();
            var before = DateTime.Now;

            //act
            var result = await Svc<IBookServices>().ReturnLoan(loanId);

            //assert
            Assert.True(result);
            var loan = await db.Loans.AsNoTracking().Include(l => l.Book)
                .SingleAsync(l => l.Id == loanId);
            Assert.NotNull(loan.ReturnDate);
            Assert.InRange(loan.ReturnDate.Value, before, DateTime.Now);
            Assert.Equal(Data.BookB.Id, loan.BookId);
            Assert.True(loan.Book.IsAvailable);
        }

        // X7. Lisatud lugeja on lugejate nimekirjas.
        [Fact]
        public async Task Should_FindNewReader_WhenReaderIsAdded()
        {
            //arrange
            string name = "Peeter Saar";
            string email = "peeter.saar@example.test";

            //act
            await Svc<IBookServices>().AddReader(name, email);
            var result = await Svc<IBookServices>().GetReaders();

            //assert
            var added = Assert.Single(result, r => r.Email == email);
            Assert.Equal(name, added.FullName);
            Assert.NotEqual(Guid.Empty, added.Id);
            Assert.Contains(result, r => r.Id == Data.ReaderA.Id);
        }

        // X8. Aktiivse laenutusega raamatut ei saa kustutada.
        [Fact]
        public async Task ShouldNot_DeleteBook_WhenLoanIsActive()
        {
            //arrange
            var bookId = Data.BookB.Id;
            var db = Svc<TARge25ShopContext>();

            //act
            var result = await Svc<IBookServices>().DeleteBook(bookId);

            //assert
            Assert.False(result);
            Assert.True(await db.Books.AnyAsync(b => b.Id == bookId && !b.IsAvailable));
            var loan = await db.Loans.AsNoTracking().SingleAsync(l => l.Id == Data.ActiveLoan.Id);
            Assert.Equal(bookId, loan.BookId);
            Assert.Equal(Data.ReaderA.Id, loan.ReaderId);
            Assert.Null(loan.ReturnDate);
        }

        // X8. Seosteta raamatu kustutamine jätab teised raamatud alles.
        [Fact]
        public async Task Should_DeleteOnlySelectedBook_WhenBookHasNoLoans()
        {
            //arrange
            var bookId = Data.BookC.Id;
            var db = Svc<TARge25ShopContext>();

            //act
            var result = await Svc<IBookServices>().DeleteBook(bookId);

            //assert
            Assert.True(result);
            var ids = await db.Books.Select(b => b.Id).ToListAsync();
            Assert.DoesNotContain(bookId, ids);
            Assert.Contains(Data.BookA.Id, ids);
            Assert.Contains(Data.BookB.Id, ids);
        }

        // X8. Teenus kaitseb ka juba tagastatud raamatu laenutusajalugu.
        [Fact]
        public async Task ShouldNot_DeleteBook_WhenBookHasReturnedLoan()
        {
            //arrange
            var returned = Svc<LibraryMacros>().AddReturnedLoan(Data);
            var db = Svc<TARge25ShopContext>();

            //act
            var result = await Svc<IBookServices>().DeleteBook(returned.BookId);

            //assert
            Assert.False(result);
            Assert.True(await db.Books.AnyAsync(b => b.Id == returned.BookId));
            var loan = await db.Loans.AsNoTracking().SingleAsync(l => l.Id == returned.Id);
            Assert.Equal(returned.BookId, loan.BookId);
            Assert.Equal(returned.ReturnDate, loan.ReturnDate);
        }

        // X9. Kati näeb oma aktiivset ja tagastatud laenutust, aga mitte Mati oma.
        [Fact]
        public async Task Should_ReturnOnlySelectedReadersLoans_WhenTwoReadersHaveLoans()
        {
            //arrange
            var macros = Svc<LibraryMacros>();
            var returned = macros.AddReturnedLoan(Data);
            var otherLoan = macros.AddOtherReaderLoan(Data);

            //act
            var result = await Svc<IBookServices>().GetReaderLoans(Data.ReaderA.Id);

            //assert
            Assert.Equal(2, result.Count);
            Assert.All(result, l => Assert.Equal(Data.ReaderA.Id, l.ReaderId));
            Assert.Contains(result, l => l.Id == Data.ActiveLoan.Id && l.ReturnDate == null);
            Assert.Contains(result, l => l.Id == returned.Id && l.ReturnDate == returned.ReturnDate);
            Assert.DoesNotContain(result, l => l.Id == otherLoan.Id);
        }

        // X12. Uus laenutus on seotud valitud raamatu ja lugejaga.
        [Fact]
        public async Task Should_LinkCorrectBookAndReader_WhenBookIsBorrowed()
        {
            //arrange
            var bookId = Data.BookC.Id;
            var readerId = Data.ReaderA.Id;
            var db = Svc<TARge25ShopContext>();

            //act
            var result = await Svc<IBookServices>().BorrowBook(bookId, readerId);

            //assert
            Assert.True(result);
            var loan = await db.Loans.AsNoTracking().Include(l => l.Book).Include(l => l.Reader)
                .SingleAsync(l => l.Id != Data.ActiveLoan.Id);
            Assert.Equal(bookId, loan.BookId);
            Assert.Equal(readerId, loan.ReaderId);
            Assert.Equal(loan.BookId, loan.Book.Id);
            Assert.Equal(loan.ReaderId, loan.Reader.Id);
            Assert.Equal(Data.BookC.Title, loan.Book.Title);
            Assert.Equal(Data.ReaderA.Email, loan.Reader.Email);
            Assert.Null(loan.ReturnDate);
            Assert.False(loan.Book.IsAvailable);
        }

        // Lisatest. Sama raamatut ei saa korraga kaks korda laenutada.
        [Fact]
        public async Task ShouldNot_CreateSecondLoan_WhenBookIsAlreadyBorrowed()
        {
            //arrange
            var bookId = Data.BookB.Id;
            var db = Svc<TARge25ShopContext>();

            //act
            var result = await Svc<IBookServices>().BorrowBook(bookId, Data.ReaderA.Id);

            //assert
            Assert.False(result);
            var loan = await db.Loans.AsNoTracking().SingleAsync(l => l.BookId == bookId);
            Assert.Equal(Data.ActiveLoan.Id, loan.Id);
            Assert.Null(loan.ReturnDate);
        }

        private BookCreateDto MockBookData()
        {
            return new BookCreateDto
            {
                Title = "Programmeerimise alused",
                Author = "Karl Sepp",
                PublishedYear = 2023
            };
        }
    }
}
