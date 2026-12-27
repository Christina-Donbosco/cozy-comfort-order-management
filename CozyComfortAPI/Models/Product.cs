using System.ComponentModel.DataAnnotations;

namespace CozyComfortAPI.Models
{
    public class Product
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public string? ProductName { get; set; }  // Use ProductName consistently

        public string? Category { get; set; }
        public string? Material { get; set; }
        public decimal Price { get; set; }
        public int StockQuantity { get; set; }
        public string? Description { get; set; }

        // Manufacturer fields
        public int ProductionCapacity { get; set; }
        public int LeadTimeDays { get; set; }
    }
}