using System.ComponentModel.DataAnnotations;
using GestionDesArticles.Models;

namespace GestionDesArticles.ViewModels
{
    public class CreateViewModel
    {
        public int ProductId { get; set; }

        [Required]
        [StringLength(50, MinimumLength = 5)]
        [Display(Name = "Nom :")]
        public string Name { get; set; }

        [Required]
        [Display(Name = "Prix en dinar :")]
        public float Price { get; set; }

        [Required]
        [Display(Name = "Quantité en unité :")]
        public int QteStock { get; set; }

        public int CategoryId { get; set; }
        public Category? Category { get; set; }

        [Display(Name = "Image :")]
        public IFormFile? ImagePath { get; set; }
    }
}
