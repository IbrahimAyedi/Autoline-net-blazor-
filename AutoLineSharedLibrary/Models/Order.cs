using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AutoLineSharedLibrary.Models
{
 
    public class Order
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int ProductId { get; set; }

        [Required]
        public int UserId { get; set; }

        [Required(ErrorMessage = "Customer name is required")]
        [MinLength(3, ErrorMessage = "Customer name must be at least 3 characters")]
        public string CustomerName { get; set; } = string.Empty;

        public string? CustomerPhone { get; set; }

        [MaxLength(500, ErrorMessage = "Note cannot exceed 500 characters")]
        public string? Note { get; set; }

        [Required]
        [Column(TypeName = "nvarchar(20)")]
        public string Status { get; set; } = OrderStatus.Pending.ToString();

        [Required]
        public DateTime DateCreated { get; set; } = DateTime.UtcNow;

        public DateTime? DateUpdated { get; set; }

        // Foreign Key Relationships
        [ForeignKey(nameof(ProductId))]
        public virtual Product? Product { get; set; }

        [ForeignKey(nameof(UserId))]
        public virtual User? User { get; set; }
        // Navigation to Payment (0..1)
        public virtual Payment? Payment { get; set; }

    }

   
    public enum OrderStatus
    {
        Pending = 0,
        Confirmed = 1,
        Rejected = 2,
        Completed = 3
    }
}
