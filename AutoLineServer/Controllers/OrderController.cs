using AutoLineServer.Repositories;
using AutoLineSharedLibrary.Models;
using AutoLineSharedLibrary.Responses;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace AutoLineServer.Controllers
{
  
    [Route("api/orders")]
    [ApiController]
    [Authorize]
    public class OrderController : ControllerBase
    {
        private readonly IOrderRepository _orderRepository;

        public OrderController(IOrderRepository orderRepository)
        {
            _orderRepository = orderRepository ?? throw new ArgumentNullException(nameof(orderRepository));
        }

       
        [HttpPost]
        public async Task<ActionResult<ServiceResponse>> CreateOrder([FromBody] OrderCreateDto orderDto)
        {
            try
            {
                if (orderDto == null)
                    return BadRequest(new ServiceResponse(false, "Order data cannot be null"));

                if (!ModelState.IsValid)
                {
                    var errors = ModelState.Values
                        .SelectMany(v => v.Errors)
                        .Select(e => e.ErrorMessage)
                        .Where(e => !string.IsNullOrWhiteSpace(e));

                    return BadRequest(new ServiceResponse(false, $"Validation failed: {string.Join("; ", errors)}"));
                }

                // Get the current user's ID from the JWT claim
                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                // Server-side role guard: Admin users are not allowed to create orders
                if (User.IsInRole("Admin"))
                    return Unauthorized(new ServiceResponse(false, "Admins are not allowed to place orders."));
                if (!int.TryParse(userIdClaim, out var userId))
                    return Unauthorized(new ServiceResponse(false, "Unable to determine user ID"));

                // Create order entity
                var order = new Order
                {
                    ProductId = orderDto.ProductId,
                    UserId = userId,
                    CustomerName = orderDto.CustomerName,
                    CustomerPhone = orderDto.CustomerPhone ?? string.Empty, // Convert null to empty string for database compatibility
                    Note = orderDto.Note
                };

                var response = await _orderRepository.CreateOrderAsync(order);
                if (!response.Flag)
                    return BadRequest(response);

                return Ok(response);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new ServiceResponse(false, $"Server error: {ex.Message}"));
            }
        }

        [HttpGet("my")]
        public async Task<ActionResult<List<OrderDto>>> GetUserOrders()
        {
            try
            {
                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (!int.TryParse(userIdClaim, out var userId))
                    return Unauthorized(new ServiceResponse(false, "Unable to determine user ID"));

                var orders = await _orderRepository.GetOrdersByUserAsync(userId);
                var orderDtos = orders.Select(o => MapToOrderDto(o)).ToList();

                return Ok(orderDtos);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new ServiceResponse(false, $"Server error: {ex.Message}"));
            }
        }

   
        [HttpGet("{id:int}")]
        public async Task<ActionResult<OrderDto>> GetOrderById(int id)
        {
            try
            {
                if (id <= 0)
                    return BadRequest(new ServiceResponse(false, "Invalid order ID"));

                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (!int.TryParse(userIdClaim, out var userId))
                    return Unauthorized(new ServiceResponse(false, "Unable to determine user ID"));

                var order = await _orderRepository.GetOrderByIdAsync(id);
                if (order == null)
                    return NotFound(new ServiceResponse(false, "Order not found"));

                if (order.UserId != userId)
                    return Forbid();

                return Ok(MapToOrderDto(order));
            }
            catch (Exception ex)
            {
                return StatusCode(500, new ServiceResponse(false, $"Server error: {ex.Message}"));
            }
        }

       
        [HttpGet("/api/admin/orders")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<List<OrderDto>>> GetAllOrders(int page = 1, int pageSize = 50)
        {
            try
            {
                var orders = await _orderRepository.GetAllOrdersAsync(page, pageSize);
                var orderDtos = orders.Select(o => MapToOrderDto(o)).ToList();

                return Ok(orderDtos);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new ServiceResponse(false, $"Server error: {ex.Message}"));
            }
        }

    
        [HttpGet("/api/admin/orders/{id:int}")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<OrderDto>> GetAdminOrderById(int id)
        {
            if (id <= 0)
                return BadRequest(new ServiceResponse(false, "Invalid order ID"));

            try
            {
                var order = await _orderRepository.GetOrderByIdAsync(id);
                if (order == null)
                    return NotFound(new ServiceResponse(false, "Order not found"));

                return Ok(MapToOrderDto(order));
            }
            catch (Exception ex)
            {
                return StatusCode(500, new ServiceResponse(false, $"Server error: {ex.Message}"));
            }
        }

        [HttpPut("/api/admin/orders/{id}/confirm")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ServiceResponse>> ConfirmOrder(int id)
        {
            try
            {
                if (id <= 0)
                    return BadRequest(new ServiceResponse(false, "Invalid order ID"));

                var response = await _orderRepository.ConfirmOrderAsync(id);
                if (!response.Flag)
                    return BadRequest(response);

                return Ok(response);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new ServiceResponse(false, $"Server error: {ex.Message}"));
            }
        }

   
        [HttpPut("/api/admin/orders/{id}/reject")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ServiceResponse>> RejectOrder(int id)
        {
            try
            {
                if (id <= 0)
                    return BadRequest(new ServiceResponse(false, "Invalid order ID"));

                var response = await _orderRepository.RejectOrderAsync(id);
                if (!response.Flag)
                    return BadRequest(response);

                return Ok(response);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new ServiceResponse(false, $"Server error: {ex.Message}"));
            }
        }

        private OrderDto MapToOrderDto(Order order)
        {
            return new OrderDto
            {
                Id = order.Id,
                ProductId = order.ProductId,
                UserId = order.UserId,
                CustomerName = order.CustomerName,
                CustomerPhone = order.CustomerPhone ?? string.Empty,
                Note = order.Note,
                Status = order.Status,
                DateCreated = order.DateCreated,
                DateUpdated = order.DateUpdated,
                ProductName = order.Product?.Name ?? string.Empty,
                ProductImageUrl = order.Product?.ImageUrl ?? string.Empty,
                ProductPrice = order.Product?.Price ?? 0m,
                ProductBrand = order.Product?.Brand ?? string.Empty
            };
        }
    }
}
