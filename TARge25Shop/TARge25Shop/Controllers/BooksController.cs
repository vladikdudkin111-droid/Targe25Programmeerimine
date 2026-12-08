using Microsoft.AspNetCore.Mvc;
using TARge25Shop.Core.Dto;
using TARge25Shop.Core.ServiceInterface;
using TARge25Shop.Models.Library;
using System.ComponentModel.DataAnnotations;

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

        // Võtab vormilt raamatu ID ja uue pealkirja.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateTitle(Guid bookId, string title)
        {
            var updated = await _bookServices.UpdateTitle(bookId, title);

            TempData["LibraryMessage"] = updated
                ? "Raamatu pealkiri on muudetud."
                : "Kontrolli pealkirja ja veendu, et raamat on olemas.";

            return RedirectToAction(nameof(Index));
        }

        // Vorm saadab valitud raamatu ja lugeja ID.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Borrow(Guid bookId, Guid readerId)
        {
            var borrowed = await _bookServices.BorrowBook(bookId, readerId);

            TempData["LibraryMessage"] = borrowed
                ? "Raamat on lugejale laenutatud."
                : "Laenutamine ebaõnnestus. Kontrolli lugejat ja raamatu saadavust.";

            // Pärast laenutamist kuvame sama lugeja ajaloo.
            return RedirectToAction(nameof(Index), new { readerId });
        }

        // Tagastame konkreetse laenutuse selle ID järgi.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ReturnLoan(Guid loanId, Guid readerId)
        {
            var returned = await _bookServices.ReturnLoan(loanId);

            TempData["LibraryMessage"] = returned
                ? "Raamat on tagastatud."
                : "Laenutust ei leitud või raamat on juba tagastatud.";

            // Pärast tagastamist jääb avatuks sama lugeja ajalugu.
            return RedirectToAction(nameof(Index), new { readerId });
        }

        // Teenus kontrollib enne kustutamist raamatu laenutusajalugu.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(Guid bookId)
        {
            var deleted = await _bookServices.DeleteBook(bookId);

            TempData["LibraryMessage"] = deleted
                ? "Raamat on kustutatud."
                : "Raamatut ei leitud või sellel on laenutusajalugu.";

            return RedirectToAction(nameof(Index));
        }

        // Kontrollime lugeja nime ja e-posti enne salvestamist.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddReader(
            [Required] string fullName,
            [Required, EmailAddress] string email)
        {
            if (!ModelState.IsValid)
            {
                TempData["LibraryMessage"] = "Sisesta lugeja nimi ja korrektne e-posti aadress.";
                return RedirectToAction(nameof(Index));
            }

            await _bookServices.AddReader(fullName, email);
            TempData["LibraryMessage"] = "Lugeja on lisatud.";

            return RedirectToAction(nameof(Index));
        }
    }
}