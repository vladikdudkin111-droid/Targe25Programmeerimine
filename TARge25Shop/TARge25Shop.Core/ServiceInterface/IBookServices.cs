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
    }
}