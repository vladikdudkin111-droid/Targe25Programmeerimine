using TARge25Shop.Core.Domain;
using TARge25Shop.Core.Dto;

namespace TARge25Shop.Core.ServiceInterface
{
    public interface IBookServices
    {
        Task<Book> Create(BookCreateDto dto);
        Task<List<Book>> SearchBooks(int? year, string? title, bool onlyOnLoan);
        Task<List<Reader>> GetReaders();
        Task<List<Loan>> GetReaderLoans(Guid readerId);
        Task<bool> UpdateTitle(Guid bookId, string title);
        Task<bool> ReturnLoan(Guid loanId);
        Task<bool> DeleteBook(Guid bookId);
        Task AddReader(string fullName, string email);

        // Laenutab valitud raamatu lugejale.
        Task<bool> BorrowBook(Guid bookId, Guid readerId);
    }
}