using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CozyComfortAPI.Models
{
    public class Order
    {
        [Key]
        public int Id { get; set; }

        public string? OrderNumber { get; set; }

        [Required]
        public int ProductId { get; set; }

        [ForeignKey("ProductId")]
        public Product? Product { get; set; }

        // IMPORTANT: Add ProductName for backward compatibility
        public string? ProductName { get; set; }

        [Required]
        public int Quantity { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal TotalPrice { get; set; }

        public string? OrderType { get; set; }
        public string? Status { get; set; }

        public string? FromUserId { get; set; }

        [ForeignKey("FromUserId")]
        public ApplicationUser? FromUser { get; set; }

        public string? ToUserId { get; set; }

        [ForeignKey("ToUserId")]
        public ApplicationUser? ToUser { get; set; }

        public bool IsStockChecked { get; set; } = false;
        public bool IsStockAvailable { get; set; } = false;
        public string? StockCheckMessage { get; set; }

        public int? ParentOrderId { get; set; }

        [ForeignKey("ParentOrderId")]
        public Order? ParentOrder { get; set; }

        public DateTime OrderDate { get; set; } = DateTime.Now;
        public DateTime? ExpectedDeliveryDate { get; set; }
        public DateTime? ShippedDate { get; set; }
        public DateTime? DeliveredDate { get; set; }

        public string? CustomerName { get; set; }
        public string? CustomerAddress { get; set; }
        public string? CustomerPhone { get; set; }

        public string? Notes { get; set; }
    }
}