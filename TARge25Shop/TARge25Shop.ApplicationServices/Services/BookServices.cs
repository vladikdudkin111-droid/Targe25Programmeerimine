using TARge25Shop.Core.Domain;
using TARge25Shop.Core.Dto;
using TARge25Shop.Core.ServiceInterface;
using TARge25Shop.Data;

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
            var book = new Book
            {
                Id = Guid.NewGuid(),
                Title = dto.Title.Trim(),
                Author = dto.Author.Trim(),
                PublishedYear = dto.PublishedYear,
                IsAvailable = true
            };

            _context.Books.Add(book);
            await _context.SaveChangesAsync();

            return book;
        }
    }
}