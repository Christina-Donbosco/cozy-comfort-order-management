using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using CozyComfortAPI.Services;
using CozyComfortAPI.Models; 
using Microsoft.AspNetCore.Identity;

namespace CozyComfortAPI.Controllers
{
    [Authorize(Roles = "Distributor")]
    [Route("api/[controller]")]
    [ApiController]
    public class DistributorController : ControllerBase
    {
        private readonly IInventoryService _inventoryService;
        private readonly IOrderService _orderService;
        private readonly ILogger<DistributorController> _logger;

        public DistributorController(
            IInventoryService inventoryService,
            IOrderService orderService,
            ILogger<DistributorController> logger)
        {
            _inventoryService = inventoryService;
            _orderService = orderService;
            _logger = logger;
        }

        private string GetUserId()
        {
            return User.FindFirstValue(ClaimTypes.NameIdentifier);
        }

        [HttpGet("incoming-orders")]
        public async Task<IActionResult> GetIncomingOrders()
        {
            var userId = GetUserId();
            var orders = await _orderService.GetOrdersForUser(userId, "SellerToDistributor");
            return Ok(orders);
        }

        [HttpGet("my-inventory")]
        public async Task<IActionResult> GetMyInventory()
        {
            var userId = GetUserId();
            var inventory = await _inventoryService.GetAllDistributorStocks(userId);
            return Ok(inventory);
        }

        [HttpGet("low-stock-alerts")]
        public async Task<IActionResult> GetLowStockAlerts()
        {
            var userId = GetUserId();
            var alerts = await _inventoryService.GetLowStockAlerts(userId);
            return Ok(alerts);
        }

        [HttpPost("process-order/{orderId}")]
        public async Task<IActionResult> ProcessOrder(int orderId, [FromBody] ProcessOrderDto model)
        {
            try
            {
                var order = await _orderService.GetOrderDetails(orderId);
                if (order == null)
                    return NotFound();

                // Ensure order is for this distributor
                if (order.ToUserId != GetUserId())
                    return Unauthorized();

                if (model.Approve)
                {
                    // Check if we have stock
                    var hasStock = await _inventoryService.CheckDistributorStock(
                        GetUserId(),
                        order.ProductId,
                        order.Quantity);

                    if (hasStock)
                    {
                        // Approve and update inventory
                        await _orderService.ApproveOrder(orderId, GetUserId());

                        // Update inventory (deduct stock)
                        var inventory = await _inventoryService.GetDistributorStock(GetUserId(), order.ProductId);
                        await _inventoryService.UpdateDistributorStock(
                            GetUserId(),
                            order.ProductId,
                            inventory.StockQuantity - order.Quantity);

                        return Ok(new { Message = "Order approved and inventory updated" });
                    }
                    else
                    {
                        // Create manufacturer order
                        var mfgOrder = await _orderService.CreateDistributorOrder(
                            GetUserId(),
                            order.ProductId,
                            order.Quantity);

                        // Link orders
                        order.ParentOrderId = mfgOrder.Id;
                        order.Status = "PendingManufacturer";
                        await _orderService.UpdateOrder(order);

                        return Ok(new
                        {
                            Message = "Stock not available. Order placed with manufacturer.",
                            ManufacturerOrder = mfgOrder
                        });
                    }
                }
                else
                {
                    await _orderService.RejectOrder(orderId, model.Reason ?? "Order rejected by distributor");
                    return Ok(new { Message = "Order rejected" });
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing order");
                return BadRequest(new { Message = ex.Message });
            }
        }

        [HttpPost("reorder-from-manufacturer")]
        public async Task<IActionResult> ReorderFromManufacturer([FromBody] ReorderDto model)
        {
            try
            {
                var userId = GetUserId();

                // Check if we need to reorder (low stock)
                var hasStock = await _inventoryService.CheckDistributorStock(userId, model.ProductId, model.Quantity);
                if (hasStock)
                {
                    return BadRequest(new { Message = "Stock is sufficient. No need to reorder." });
                }

                // Create manufacturer order
                var order = await _orderService.CreateDistributorOrder(
                    userId,
                    model.ProductId,
                    model.Quantity);

                return Ok(new
                {
                    Message = "Reorder request sent to manufacturer",
                    Order = order
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating reorder");
                return BadRequest(new { Message = ex.Message });
            }
        }
    }

    // DTO Classes - Make sure these are INSIDE the namespace but OUTSIDE the controller class
    public class ProcessOrderDto
    {
        public bool Approve { get; set; }
        public string? Reason { get; set; }
    }

    public class ReorderDto
    {
        public int ProductId { get; set; }
        public int Quantity { get; set; }
        public string? Reason { get; set; }
    }
}