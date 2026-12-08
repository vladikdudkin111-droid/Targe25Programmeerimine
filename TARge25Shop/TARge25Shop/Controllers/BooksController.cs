using Microsoft.AspNetCore.Mvc;
using TARge25Shop.Core.Dto;
using TARge25Shop.Core.ServiceInterface;
using TARge25Shop.Models.Library;

namespace TARge25Shop.Controllers
{
    public class BooksController : Controller
    {
        private readonly IBookServices _bookServices;

        public BooksController(IBookServices bookServices)
        {
            _bookServices = bookServices;
        }

        // Loeb otsinguvormilt filtrid ja küsib teenuselt sobivad raamatud.
        // Valikuloendi jaoks küsib ka lugejate nimekirja. Kui kasutaja on lugeja valinud,
        // lisab mudelisse tema laenutused ning saadab kõik tulemused Index-vaatele.
        [HttpGet]
        public async Task<IActionResult> Index(
            int? year, string? title, bool onlyOnLoan, Guid? readerId)
        {
            var model = new LibrarySearchViewModel
            {
                Year = year,
                Title = title,
                OnlyOnLoan = onlyOnLoan,
                ReaderId = readerId,
                Books = await _bookServices.SearchBooks(year, title, onlyOnLoan),
                Readers = await _bookServices.GetReaders()
            };

            if (readerId.HasValue)
            {
                model.Loans = await _bookServices.GetReaderLoans(readerId.Value);
            }

            return View(model);
        }

        // GET-päring tehakse siis, kui kasutaja avab lehe „Lisa raamat“.
        // Anname vormile esialgse mudeli ja pakume ilmumisaastaks käesolevat aastat.
        [HttpGet]
        public IActionResult Create()
        {
            return View(new BookCreateDto
            {
                PublishedYear = DateTime.Today.Year
            });
        }

        // POST-päring tehakse siis, kui kasutaja vajutab nuppu „Salvesta raamat“.
        // ASP.NET Core võtab vormiväljade väärtused ja täidab nendega BookCreateDto objekti.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(BookCreateDto dto)
        {
            // Mudeli valideerimisel kontrollitakse muu hulgas DTO reegleid Required ja Range.
            // Vea korral kuvame sama vormi koos sisestatud andmete ja veateadetega.
            if (!ModelState.IsValid)
            {
                return View(dto);
            }

            // Kontroller annab kontrollitud andmed teenusele, mis tegeleb salvestamisega.
            var book = await _bookServices.Create(dto);

            // TempData hoiab teadet järgmise päringuni, et see oleks nähtav pärast ümbersuunamist.
            TempData["BookMessage"] =
                $"Raamat „{book.Title}” on lisatud ja laenutamiseks saadaval.";

            // Avame vormi uuesti GET-päringuga. Nii ei saada lehe värskendamine sama vormi uuesti.
            return RedirectToAction(nameof(Create));
        }
    }
}