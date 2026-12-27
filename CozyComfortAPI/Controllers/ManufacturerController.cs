using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;  // ← CRITICAL: Add this!
using System.Security.Claims;
using CozyComfortAPI.Services;
using CozyComfortAPI.Models;
using CozyComfortAPI.Data;  // ← Add this

namespace CozyComfortAPI.Controllers
{
    [Authorize(Roles = "Manufacturer")]
    [Route("api/[controller]")]
    [ApiController]
    public class ManufacturerController : ControllerBase
    {
        private readonly IInventoryService _inventoryService;
        private readonly IOrderService _orderService;
        private readonly ILogger<ManufacturerController> _logger;
        private readonly AppDbContext _context;  // ← Add this

        public ManufacturerController(
            IInventoryService inventoryService,
            IOrderService orderService,
            ILogger<ManufacturerController> logger,
            AppDbContext context)  // ← Add context parameter
        {
            _inventoryService = inventoryService;
            _orderService = orderService;
            _logger = logger;
            _context = context;  // ← Initialize
        }

        private string GetUserId()
        {
            return User.FindFirstValue(ClaimTypes.NameIdentifier);
        }

        // ========== PRODUCT MANAGEMENT ==========
        [HttpGet("products")]
        public async Task<IActionResult> GetAllProducts()
        {
            var products = await _inventoryService.GetAllProducts();
            return Ok(products);
        }

        [HttpGet("product/{id}")]
        public async Task<IActionResult> GetProduct(int id)
        {
            var product = await _inventoryService.GetProductDetails(id);
            if (product == null)
                return NotFound();
            return Ok(product);
        }

        [HttpPost("product")]
        public async Task<IActionResult> CreateProduct([FromBody] Product product)
        {
            try
            {
                _context.Products.Add(product);
                await _context.SaveChangesAsync();
                return Ok(new { Message = "Product created successfully", Product = product });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating product");
                return BadRequest(new { Message = ex.Message });
            }
        }

        [HttpPut("product/{id}")]
        public async Task<IActionResult> UpdateProduct(int id, [FromBody] Product updatedProduct)
        {
            try
            {
                var product = await _context.Products.FindAsync(id);
                if (product == null)
                    return NotFound();

                // Use ProductName instead of Name
                product.ProductName = updatedProduct.ProductName;
                product.Price = updatedProduct.Price;
                product.Material = updatedProduct.Material;
                product.ProductionCapacity = updatedProduct.ProductionCapacity;
                product.LeadTimeDays = updatedProduct.LeadTimeDays;

                await _context.SaveChangesAsync();
                return Ok(new { Message = "Product updated successfully" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating product");
                return BadRequest(new { Message = ex.Message });
            }
        }

        // ========== PRODUCTION MANAGEMENT ==========
        [HttpGet("production-capacity")]
        public async Task<IActionResult> GetProductionCapacity()
        {
            var products = await _context.Products.ToListAsync();  // Now works with EF Core
            var totalCapacity = products.Sum(p => p.ProductionCapacity);
            var currentLoad = await _context.Orders
                .Where(o => o.Status == "Processing" || o.Status == "Pending")
                .SumAsync(o => o.Quantity);  // Now works with EF Core

            return Ok(new
            {
                TotalCapacity = totalCapacity,
                CurrentLoad = currentLoad,
                AvailableCapacity = totalCapacity - currentLoad,
                UtilizationPercentage = totalCapacity > 0
                    ? (currentLoad * 100 / totalCapacity)
                    : 0
            });
        }

        [HttpPut("update-capacity/{productId}")]
        public async Task<IActionResult> UpdateProductionCapacity(int productId, [FromBody] int newCapacity)
        {
            try
            {
                var result = await _inventoryService.UpdateManufacturerStock(productId, newCapacity);
                if (!result)
                    return NotFound();

                return Ok(new { Message = "Production capacity updated successfully" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating capacity");
                return BadRequest(new { Message = ex.Message });
            }
        }

        // ========== ORDER MANAGEMENT ==========
        [HttpGet("incoming-orders")]
        public async Task<IActionResult> GetIncomingOrders()
        {
            var userId = GetUserId();
            var orders = await _orderService.GetOrdersForUser(userId, "DistributorToManufacturer");
            return Ok(orders);
        }

        [HttpPost("process-order/{orderId}")]
        public async Task<IActionResult> ProcessOrder(int orderId, [FromBody] ProcessManufacturerOrderDto model)
        {
            try
            {
                var order = await _orderService.GetOrderDetails(orderId);
                if (order == null)
                    return NotFound();

                if (model.Approve)
                {
                    var hasCapacity = await _inventoryService.CheckManufacturerCapacity(
                        order.ProductId,
                        order.Quantity);

                    if (hasCapacity)
                    {
                        order.Status = "Processing";
                        order.ExpectedDeliveryDate = DateTime.Now.AddDays(
                            await GetLeadTime(order.ProductId));

                        await _context.SaveChangesAsync();

                        return Ok(new
                        {
                            Message = "Order approved and in production",
                            ExpectedDelivery = order.ExpectedDeliveryDate
                        });
                    }
                    else
                    {
                        return BadRequest(new
                        {
                            Message = "Insufficient production capacity",
                            AvailableCapacity = await GetAvailableCapacity(order.ProductId)
                        });
                    }
                }
                else
                {
                    order.Status = "Rejected";
                    order.Notes = model.Reason ?? "Order rejected by manufacturer";
                    await _context.SaveChangesAsync();
                    return Ok(new { Message = "Order rejected" });
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing order");
                return BadRequest(new { Message = ex.Message });
            }
        }

        [HttpPost("fulfill-order/{orderId}")]
        public async Task<IActionResult> FulfillOrder(int orderId)
        {
            try
            {
                var order = await _orderService.GetOrderDetails(orderId);
                if (order == null)
                    return NotFound();

                order.Status = "Shipped";
                order.ShippedDate = DateTime.Now;
                await _context.SaveChangesAsync();

                if (order.ParentOrderId != null)
                {
                    var parentOrder = await _context.Orders.FindAsync(order.ParentOrderId);
                    if (parentOrder != null)
                    {
                        parentOrder.Status = "Ready";
                        await _context.SaveChangesAsync();
                    }
                }

                return Ok(new { Message = "Order fulfilled and shipped" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fulfilling order");
                return BadRequest(new { Message = ex.Message });
            }
        }

        // ========== MATERIAL MANAGEMENT ==========
        [HttpGet("materials")]
        public async Task<IActionResult> GetMaterials()
        {
            var materials = await _context.Products
                .Select(p => p.Material)
                .Distinct()
                .ToListAsync();  // Now works with EF Core

            return Ok(materials);
        }

        // ========== REPORTS ==========
        [HttpGet("production-report")]
        public async Task<IActionResult> GetProductionReport()
        {
            var totalOrders = await _context.Orders
                .Where(o => o.OrderType == "DistributorToManufacturer")
                .CountAsync();  // Now works with EF Core

            var completedOrders = await _context.Orders
                .Where(o => o.OrderType == "DistributorToManufacturer"
                    && o.Status == "Shipped")
                .CountAsync();  // Now works with EF Core

            var pendingOrders = await _context.Orders
                .Where(o => o.OrderType == "DistributorToManufacturer"
                    && o.Status == "Pending")
                .CountAsync();  // Now works with EF Core

            var totalQuantity = await _context.Orders
                .Where(o => o.OrderType == "DistributorToManufacturer")
                .SumAsync(o => o.Quantity);  // Now works with EF Core

            return Ok(new
            {
                TotalOrders = totalOrders,
                CompletedOrders = completedOrders,
                PendingOrders = pendingOrders,
                TotalQuantity = totalQuantity,
                CompletionRate = totalOrders > 0
                    ? (completedOrders * 100 / totalOrders)
                    : 0
            });
        }

        // ========== HELPER METHODS ==========
        private async Task<int> GetLeadTime(int productId)
        {
            var product = await _context.Products.FindAsync(productId);
            return product?.LeadTimeDays ?? 7;
        }

        private async Task<int> GetAvailableCapacity(int productId)
        {
            var product = await _context.Products.FindAsync(productId);
            if (product == null) return 0;

            var currentLoad = await _context.Orders
                .Where(o => o.ProductId == productId
                    && (o.Status == "Processing" || o.Status == "Pending"))
                .SumAsync(o => o.Quantity);

            return product.ProductionCapacity - currentLoad;
        }
    }

    public class ProcessManufacturerOrderDto
    {
        public bool Approve { get; set; }
        public string? Reason { get; set; }
    }
}