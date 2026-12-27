using Microsoft.EntityFrameworkCore;
using CozyComfortAPI.Data;
using CozyComfortAPI.Models;

namespace CozyComfortAPI.Services
{
    public class InventoryService : IInventoryService
    {
        private readonly AppDbContext _context;

        public InventoryService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<Inventory?> GetDistributorStock(string userId, int productId)
        {
            return await _context.Inventories
                .Include(i => i.Product)
                .FirstOrDefaultAsync(i => i.UserId == userId && i.ProductId == productId);
        }

        public async Task<Inventory?> GetDistributorStock(string userId)
        {
            // Get first inventory item for this user (for Seller's my-stock)
            return await _context.Inventories
                .Include(i => i.Product)
                .FirstOrDefaultAsync(i => i.UserId == userId);
        }

        public async Task<List<Inventory>> GetAllDistributorStocks(string userId)
        {
            return await _context.Inventories
                .Include(i => i.Product)
                .Where(i => i.UserId == userId)
                .ToListAsync();
        }

        public async Task<bool> UpdateDistributorStock(string userId, int productId, int quantity)
        {
            var inventory = await GetDistributorStock(userId, productId);
            if (inventory == null)
            {
                inventory = new Inventory
                {
                    UserId = userId,
                    ProductId = productId,
                    StockQuantity = quantity,
                    ReorderLevel = 10,
                    ReorderQuantity = 50,
                    LastUpdated = DateTime.Now
                };
                _context.Inventories.Add(inventory);
            }
            else
            {
                inventory.StockQuantity = quantity;
                inventory.LastUpdated = DateTime.Now;
            }

            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> CheckDistributorStock(string userId, int productId, int requestedQuantity)
        {
            var inventory = await GetDistributorStock(userId, productId);
            if (inventory == null)
                return false;

            return inventory.StockQuantity >= requestedQuantity;
        }

        public async Task<Product?> GetProductDetails(int productId)
        {
            return await _context.Products.FindAsync(productId);
        }

        public async Task<List<Product>> GetAllProducts()
        {
            return await _context.Products.ToListAsync();
        }

        public async Task<bool> UpdateManufacturerStock(int productId, int quantity)
        {
            var product = await _context.Products.FindAsync(productId);
            if (product == null)
                return false;

            product.ProductionCapacity = quantity;
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> CheckManufacturerCapacity(int productId, int requestedQuantity)
        {
            var product = await _context.Products.FindAsync(productId);
            if (product == null)
                return false;

            return product.ProductionCapacity >= requestedQuantity;
        }

        public async Task<List<Inventory>> GetLowStockAlerts(string userId)
        {
            return await _context.Inventories
                .Include(i => i.Product)
                .Where(i => i.UserId == userId && i.StockQuantity <= i.ReorderLevel)
                .ToListAsync();
        }

        public async Task<bool> CreateReorderRequest(string userId, int productId, int quantity)
        {
            var order = new Order
            {
                OrderNumber = $"REQ-{DateTime.Now:yyyyMMdd}-{new Random().Next(1000, 9999)}",
                ProductId = productId,
                Quantity = quantity,
                OrderType = "DistributorToManufacturer",
                Status = "Pending",
                FromUserId = userId,
                Notes = "Auto-generated reorder request due to low stock",
                OrderDate = DateTime.Now
            };

            _context.Orders.Add(order);
            await _context.SaveChangesAsync();
            return true;
        }
    }
}