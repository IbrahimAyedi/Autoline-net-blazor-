using System;
using System.ComponentModel.DataAnnotations;

namespace AutoLineSharedLibrary.Responses
{
   
    public class OrderCreateDto
    {
        [Range(1, int.MaxValue, ErrorMessage = "Product is required")]
        public int ProductId { get; set; }

        [Required(ErrorMessage = "Customer name is required")]
        [MinLength(3, ErrorMessage = "Customer name must be at least 3 characters")]
        [MaxLength(100, ErrorMessage = "Customer name cannot exceed 100 characters")]
        public string CustomerName { get; set; } = string.Empty;

        [MaxLength(30, ErrorMessage = "Phone number is too long")]
        public string? CustomerPhone { get; set; }

        [MaxLength(500, ErrorMessage = "Note cannot exceed 500 characters")]
        public string? Note { get; set; }
    }

    
    public class OrderDto
    {
        public int Id { get; set; }
        public int ProductId { get; set; }
        public int UserId { get; set; }
        public string CustomerName { get; set; } = string.Empty;
        public string CustomerPhone { get; set; } = string.Empty;
        public string? Note { get; set; }
        public string Status { get; set; } = string.Empty;
        public DateTime DateCreated { get; set; }
        public DateTime? DateUpdated { get; set; }

        // Product information (denormalized)
        public string ProductName { get; set; } = string.Empty;
        public string ProductImageUrl { get; set; } = string.Empty;
        public decimal ProductPrice { get; set; }
        public string ProductBrand { get; set; } = string.Empty;
    }
}
