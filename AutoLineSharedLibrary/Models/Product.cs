using System.ComponentModel.DataAnnotations;

namespace AutoLineSharedLibrary.Models
{
   
    public class Product
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Le nom du modèle est obligatoire.")]
        [MinLength(3, ErrorMessage = "Le nom doit contenir au moins 3 caractères.")]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "La marque est obligatoire.")]
        public string Brand { get; set; } = string.Empty;

        [Range(1970, 2025, ErrorMessage = "L'année doit être comprise entre 1970 et 2025.")]
        public int Year { get; set; }

        [Required(ErrorMessage = "La condition est obligatoire.")]
        public string Condition { get; set; } = string.Empty;

        [Range(1000, 100000000, ErrorMessage = "Le prix doit être supérieur à 1000DT.")]
        public decimal Price { get; set; }

        [Required(ErrorMessage = "La description est obligatoire.")]
        [MinLength(10, ErrorMessage = "La description doit contenir au moins 10 caractères.")]
        public string Description { get; set; } = string.Empty;

        [Required(ErrorMessage = "L'image est obligatoire.")]
        public string ImageUrl { get; set; } = string.Empty;

        [Range(0, 500000, ErrorMessage = "Le kilométrage doit être compris entre 0 et 500000.")]
        public int Mileage { get; set; }

        [Range(0, 2147483647, ErrorMessage = "La quantité doit être un entier positif ou nul.")]
        public int Quantity { get; set; } = 0;
        [Required(ErrorMessage = "Le type de carburant est obligatoire.")]
        public string FuelType { get; set; } = string.Empty;

        [Required(ErrorMessage = "La transmission est obligatoire.")]
        public string Transmission { get; set; } = string.Empty;

        public bool Available { get; set; } = true;

        public DateTime? DateUploaded { get; set; }

        // Relationship: many-to-one with Category
        public Category? Category { get; set; }
        public int CategoryId { get; set; }
    }
}
