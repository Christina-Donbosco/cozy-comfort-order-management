using CozyComfortAPI.Models;

namespace CozyComfortAPI.Services
{
    public interface IOrderService
    {
        // Seller orders to Distributor
        Task<Order> CreateSellerOrder(string sellerId, int productId, int quantity,
            string customerName, string customerAddress, string customerPhone);

        // Distributor orders to Manufacturer
        Task<Order> CreateDistributorOrder(string distributorId, int productId, int quantity);

        // Order workflow
        Task<Order> ProcessOrder(int orderId);
        Task<Order> ApproveOrder(int orderId, string approverId);
        Task<Order> RejectOrder(int orderId, string reason);
        Task<Order> ShipOrder(int orderId);
        Task<Order> DeliverOrder(int orderId);

        // Order queries
        Task<List<Order>> GetOrdersForUser(string userId, string? orderType = null);
        Task<Order?> GetOrderDetails(int orderId);

        // Stock check workflow
        Task<(bool available, string message, Order? upstreamOrder)> CheckAndFulfillOrder(Order order);

        // UPDATE METHODS
        Task<Order> UpdateOrder(int orderId, string status);  // For status updates
        Task<Order> UpdateOrder(Order order);  // For full order updates
    }
}