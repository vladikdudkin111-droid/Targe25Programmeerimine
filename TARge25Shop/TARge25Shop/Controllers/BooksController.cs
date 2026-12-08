using Microsoft.AspNetCore.Mvc;
using TARge25Shop.Core.Dto;
using TARge25Shop.Core.ServiceInterface;

namespace TARge25Shop.Controllers
{
    public class BooksController : Controller
    {
        private readonly IBookServices _bookServices;

        public BooksController(IBookServices bookServices)
        {
            _bookServices = bookServices;
        }

        [HttpGet]
        public IActionResult Create()
        {
            return View(new BookCreateDto
            {
                PublishedYear = DateTime.Today.Year
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(BookCreateDto dto)
        {
            if (!ModelState.IsValid)
            {
                return View(dto);
            }

            var book = await _bookServices.Create(dto);

            TempData["BookMessage"] =
                $"Raamat „{book.Title}” on lisatud ja laenutamiseks saadaval.";

            return RedirectToAction(nameof(Create));
        }
    }
}