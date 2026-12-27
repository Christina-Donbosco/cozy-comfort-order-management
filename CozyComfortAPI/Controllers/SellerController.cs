using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using CozyComfortAPI.Services;
using CozyComfortAPI.Models;

namespace CozyComfortAPI.Controllers
{
   // [Authorize(Roles = "Seller")] //
    [Route("api/[controller]")]
    [ApiController]
    public class SellerController : ControllerBase
    {
        private readonly IInventoryService _inventoryService;
        private readonly IOrderService _orderService;
        private readonly ILogger<SellerController> _logger;

        public SellerController(
            IInventoryService inventoryService,
            IOrderService orderService,
            ILogger<SellerController> logger)
        {
            _inventoryService = inventoryService;
            _orderService = orderService;
            _logger = logger;
        }

        private string GetUserId()
        {
            return User.FindFirstValue(ClaimTypes.NameIdentifier);
        }

        [HttpGet("products")]
        public async Task<IActionResult> GetAllProducts()
        {
            var products = await _inventoryService.GetAllProducts();
            return Ok(products);
        }

        [HttpGet("my-stock")]
        public async Task<IActionResult> GetMyStock()
        {
            var userId = GetUserId();
            var stock = await _inventoryService.GetDistributorStock(userId);

            if (stock == null)
            {
                return Ok(new { Message = "No stock found" });
            }

            return Ok(stock);
        }

        [HttpPost("create-order")]
        public async Task<IActionResult> CreateOrder([FromBody] CreateSellerOrderDto model)
        {
            try
            {
                var userId = GetUserId();
                var order = await _orderService.CreateSellerOrder(
                    userId,
                    model.ProductId,
                    model.Quantity,
                    model.CustomerName ?? "",
                    model.CustomerAddress ?? "",
                    model.CustomerPhone ?? "");

                return Ok(new
                {
                    Message = order.Status == "Backorder"
                        ? "Order placed. Some items are on backorder."
                        : "Order created successfully!",
                    Order = order,
                    Status = order.Status
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating order");
                return BadRequest(new { Message = ex.Message });
            }
        }

        [HttpGet("my-orders")]
        public async Task<IActionResult> GetMyOrders()
        {
            var userId = GetUserId();
            var orders = await _orderService.GetOrdersForUser(userId, "SellerToDistributor");
            return Ok(orders);
        }

        [HttpGet("order/{id}")]
        public async Task<IActionResult> GetOrderDetails(int id)
        {
            var order = await _orderService.GetOrderDetails(id);
            if (order == null)
                return NotFound();

            if (order.FromUserId != GetUserId())
                return Unauthorized();

            return Ok(order);
        }
    }

    public class CreateSellerOrderDto
    {
        public int ProductId { get; set; }
        public int Quantity { get; set; }
        public string? CustomerName { get; set; }
        public string? CustomerAddress { get; set; }
        public string? CustomerPhone { get; set; }
    }
}