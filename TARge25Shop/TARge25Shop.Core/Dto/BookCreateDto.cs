using System.ComponentModel.DataAnnotations;

namespace TARge25Shop.Core.Dto
{
    public class BookCreateDto
    {
        [Display(Name = "Pealkiri")]
        [Required(ErrorMessage = "Sisesta raamatu pealkiri.")]
        public string Title { get; set; } = string.Empty;

        [Display(Name = "Autor")]
        [Required(ErrorMessage = "Sisesta raamatu autor.")]
        public string Author { get; set; } = string.Empty;

        [Display(Name = "Ilmumisaasta")]
        [Range(1, 9999, ErrorMessage = "Sisesta korrektne ilmumisaasta.")]
        public int PublishedYear { get; set; }
    }
}