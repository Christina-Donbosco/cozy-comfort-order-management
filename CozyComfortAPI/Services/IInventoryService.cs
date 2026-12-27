using CozyComfortAPI.Models;

namespace CozyComfortAPI.Services
{
    public interface IInventoryService
    {
        // For Distributors
        Task<Inventory?> GetDistributorStock(string userId, int productId);
        Task<List<Inventory>> GetAllDistributorStocks(string userId);
        Task<bool> UpdateDistributorStock(string userId, int productId, int quantity);
        Task<bool> CheckDistributorStock(string userId, int productId, int requestedQuantity);

        // For Manufacturer
        Task<Product?> GetProductDetails(int productId);
        Task<bool> UpdateManufacturerStock(int productId, int quantity);
        Task<bool> CheckManufacturerCapacity(int productId, int requestedQuantity);

        // Reorder alerts
        Task<List<Inventory>> GetLowStockAlerts(string userId);
        Task<bool> CreateReorderRequest(string userId, int productId, int quantity);

        // For Seller (ADD THESE MISSING METHODS)
        Task<List<Product>> GetAllProducts();
        Task<Inventory?> GetDistributorStock(string userId); // Overload without productId
    }
}