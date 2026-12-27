using Microsoft.EntityFrameworkCore;
using CozyComfortAPI.Data;
using CozyComfortAPI.Models;
using Microsoft.Extensions.Logging;

namespace CozyComfortAPI.Services
{
    public class OrderService : IOrderService
    {
        private readonly AppDbContext _context;
        private readonly IInventoryService _inventoryService;
        private readonly ILogger<OrderService> _logger;

        public OrderService(
            AppDbContext context,
            IInventoryService inventoryService,
            ILogger<OrderService> logger)
        {
            _context = context;
            _inventoryService = inventoryService;
            _logger = logger;
        }

        public async Task<Order> CreateSellerOrder(string sellerId, int productId, int quantity,
            string customerName, string customerAddress, string customerPhone)
        {
            var distributor = await GetDistributorForSeller(sellerId);
            var product = await _context.Products.FindAsync(productId);

            var order = new Order
            {
                OrderNumber = $"ORD-{DateTime.Now:yyyyMMdd}-{new Random().Next(1000, 9999)}",
                ProductId = productId,
                ProductName = product?.ProductName,
                Quantity = quantity,
                TotalPrice = await CalculateTotalPrice(productId, quantity),
                OrderType = "SellerToDistributor",
                Status = "Pending",
                FromUserId = sellerId,
                ToUserId = distributor?.Id,
                CustomerName = customerName,
                CustomerAddress = customerAddress,
                CustomerPhone = customerPhone,
                OrderDate = DateTime.Now
            };

            _context.Orders.Add(order);
            await _context.SaveChangesAsync();

            var result = await CheckAndFulfillOrder(order);

            if (!result.available && result.upstreamOrder != null)
            {
                order.ParentOrderId = result.upstreamOrder.Id;
                order.Status = "Backorder";
                await _context.SaveChangesAsync();
            }

            return order;
        }

        public async Task<Order> UpdateOrder(int orderId, string status)
        {
            var order = await _context.Orders.FindAsync(orderId);
            if (order != null)
            {
                order.Status = status;
                await _context.SaveChangesAsync();
            }
            return order;
        }

        public async Task<Order> UpdateOrder(Order order)
        {
            _context.Orders.Update(order);
            await _context.SaveChangesAsync();
            return order;
        }

        public async Task<Order> ProcessOrder(int orderId)
        {
            var order = await _context.Orders
                .Include(o => o.Product)
                .FirstOrDefaultAsync(o => o.Id == orderId);

            if (order == null)
                throw new Exception("Order not found");

            await CheckAndFulfillOrder(order);
            return order;
        }

        public async Task<Order> ApproveOrder(int orderId, string approverId)
        {
            var order = await _context.Orders.FindAsync(orderId);
            if (order == null)
                throw new Exception("Order not found");

            order.Status = "Approved";
            await _context.SaveChangesAsync();
            return order;
        }

        public async Task<Order> RejectOrder(int orderId, string reason)
        {
            var order = await _context.Orders.FindAsync(orderId);
            if (order == null)
                throw new Exception("Order not found");

            order.Status = "Rejected";
            order.Notes = reason;
            await _context.SaveChangesAsync();
            return order;
        }

        public async Task<Order> ShipOrder(int orderId)
        {
            var order = await _context.Orders.FindAsync(orderId);
            if (order == null)
                throw new Exception("Order not found");

            order.Status = "Shipped";
            order.ShippedDate = DateTime.Now;
            await _context.SaveChangesAsync();
            return order;
        }

        public async Task<Order> DeliverOrder(int orderId)
        {
            var order = await _context.Orders.FindAsync(orderId);
            if (order == null)
                throw new Exception("Order not found");

            order.Status = "Delivered";
            order.DeliveredDate = DateTime.Now;
            await _context.SaveChangesAsync();
            return order;
        }

        public async Task<List<Order>> GetOrdersForUser(string userId, string? orderType = null)
        {
            var query = _context.Orders
                .Include(o => o.Product)
                .Where(o => o.FromUserId == userId || o.ToUserId == userId);

            if (!string.IsNullOrEmpty(orderType))
                query = query.Where(o => o.OrderType == orderType);

            return await query.OrderByDescending(o => o.OrderDate).ToListAsync();
        }

        public async Task<Order?> GetOrderDetails(int orderId)
        {
            return await _context.Orders
                .Include(o => o.Product)
                .FirstOrDefaultAsync(o => o.Id == orderId);
        }

        public async Task<Order> CreateDistributorOrder(string distributorId, int productId, int quantity)
        {
            var manufacturer = await GetManufacturer();
            var product = await _context.Products.FindAsync(productId);

            var order = new Order
            {
                OrderNumber = $"MFG-{DateTime.Now:yyyyMMdd}-{new Random().Next(1000, 9999)}",
                ProductId = productId,
                ProductName = product?.ProductName,
                Quantity = quantity,
                TotalPrice = await CalculateTotalPrice(productId, quantity),
                OrderType = "DistributorToManufacturer",
                Status = "Pending",
                FromUserId = distributorId,
                ToUserId = manufacturer?.Id,
                OrderDate = DateTime.Now
            };

            _context.Orders.Add(order);
            await _context.SaveChangesAsync();
            return order;
        }

        public async Task<(bool available, string message, Order? upstreamOrder)> CheckAndFulfillOrder(Order order)
        {
            try
            {
                order.IsStockChecked = true;

                if (order.OrderType == "SellerToDistributor")
                {
                    var hasStock = await _inventoryService.CheckDistributorStock(
                        order.ToUserId,
                        order.ProductId,
                        order.Quantity);

                    if (hasStock)
                    {
                        var inventory = await _inventoryService.GetDistributorStock(order.ToUserId, order.ProductId);
                        if (inventory != null)
                        {
                            await _inventoryService.UpdateDistributorStock(
                                order.ToUserId,
                                order.ProductId,
                                inventory.StockQuantity - order.Quantity);
                        }

                        order.IsStockAvailable = true;
                        order.Status = "Approved";
                        order.StockCheckMessage = "Stock available. Order approved.";
                        await _context.SaveChangesAsync();

                        return (true, "Stock available. Order fulfilled.", null);
                    }
                    else
                    {
                        order.IsStockAvailable = false;
                        order.Status = "PendingDistributorReorder";
                        await _context.SaveChangesAsync();

                        var mfgOrder = await CreateDistributorOrder(
                            order.ToUserId,
                            order.ProductId,
                            order.Quantity);

                        return (false, "Stock not available. Order placed with manufacturer.", mfgOrder);
                    }
                }

                return (true, "Checked", null);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking stock for order {OrderId}", order.Id);
                return (false, $"Error: {ex.Message}", null);
            }
        }

        // Helper methods
        private async Task<ApplicationUser?> GetDistributorForSeller(string sellerId)
        {
            return await _context.Users.FirstOrDefaultAsync(u => u.Role == "Distributor");
        }

        private async Task<ApplicationUser?> GetManufacturer()
        {
            return await _context.Users.FirstOrDefaultAsync(u => u.Role == "Manufacturer");
        }

        private async Task<decimal> CalculateTotalPrice(int productId, int quantity)
        {
            var product = await _context.Products.FindAsync(productId);
            return product != null ? product.Price * quantity : 0;
        }
    }
}