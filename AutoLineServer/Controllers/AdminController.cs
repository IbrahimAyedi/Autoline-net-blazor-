using AutoLineServer.Repositories;
using AutoLineSharedLibrary.Models;
using AutoLineSharedLibrary.Responses;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AutoLineServer.Controllers
{
   
    [Authorize(Roles = "Admin")]
    [ApiController]
    [Route("api/[controller]")]
    public class AdminController : ControllerBase
    {
        private readonly IUser _userRepository;
        private readonly IProduct _productRepository;
        private readonly ICategory _categoryRepository;
        private readonly IOrderRepository _orderRepository;

        public AdminController(IUser userRepository, IProduct productRepository, ICategory categoryRepository, IOrderRepository orderRepository)
        {
            _userRepository = userRepository ?? throw new ArgumentNullException(nameof(userRepository));
            _productRepository = productRepository ?? throw new ArgumentNullException(nameof(productRepository));
            _categoryRepository = categoryRepository ?? throw new ArgumentNullException(nameof(categoryRepository));
            _orderRepository = orderRepository ?? throw new ArgumentNullException(nameof(orderRepository));
        }

        // USERS 

        
        [HttpGet("users")]
        public async Task<ActionResult<List<User>>> GetAllUsers(int page = 1, int pageSize = 50)
        {
            try
            {
                var users = await _userRepository.GetAllUsersAsync(page, pageSize);
                return Ok(users);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new ServiceResponse(false, $"Server error: {ex.Message}"));
            }
        }

        [HttpGet("users/{id}")]
        public async Task<ActionResult<User>> GetUserById(int id)
        {
            try
            {
                var user = await _userRepository.GetUserByIdAsync(id);
                if (user == null)
                    return NotFound(new ServiceResponse(false, "User not found"));

                return Ok(user);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new ServiceResponse(false, $"Server error: {ex.Message}"));
            }
        }

   
        [HttpPut("users/{id}")]
        public async Task<ActionResult<ServiceResponse>> UpdateUser(int id, [FromBody] UserUpdateDto updateDto)
        {
            if (updateDto == null)
                return BadRequest(new ServiceResponse(false, "Request body cannot be empty"));

            try
            {
                var user = new User
                {
                    Id = id,
                    Name = updateDto.Name,
                    Email = updateDto.Email,
                    PhoneNumber = updateDto.PhoneNumber,
                    Role = updateDto.Role ?? "User",
                    IsActive = updateDto.IsActive
                };

                var response = await _userRepository.UpdateUserAsync(user);
                return Ok(response);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new ServiceResponse(false, $"Server error: {ex.Message}"));
            }
        }

       
        [HttpDelete("users/{id}")]
        public async Task<ActionResult<ServiceResponse>> DeleteUser(int id)
        {
            try
            {
                var response = await _userRepository.DeleteUserAsync(id);
                if (!response.Flag)
                    return BadRequest(response);

                return Ok(response);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new ServiceResponse(false, $"Server error: {ex.Message}"));
            }
        }

        //PRODUCTS 

    
        [HttpGet("products")]
        public async Task<ActionResult<List<Product>>> GetAllProducts(int page = 1, int pageSize = 50)
        {
            try
            {
                var products = await _productRepository.GetAllProductsAsync(page, pageSize);
                return Ok(products);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new ServiceResponse(false, $"Server error: {ex.Message}"));
            }
        }

        [HttpGet("products/{id}")]
        public async Task<ActionResult<Product>> GetProductById(int id)
        {
            try
            {
                var product = await _productRepository.GetProductByIdAsync(id);
                if (product == null)
                    return NotFound(new ServiceResponse(false, "Product not found"));

                return Ok(product);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new ServiceResponse(false, $"Server error: {ex.Message}"));
            }
        }

        [HttpPost("products")]
        public async Task<ActionResult<ServiceResponse>> CreateProduct([FromBody] Product product)
        {
            if (product == null)
                return BadRequest(new ServiceResponse(false, "Product cannot be null"));

            try
            {
                var response = await _productRepository.AddProduct(product);
                if (!response.Flag)
                    return BadRequest(response);

                return Ok(response);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new ServiceResponse(false, $"Server error: {ex.Message}"));
            }
        }

        [HttpPut("products/{id}")]
        public async Task<ActionResult<ServiceResponse>> UpdateProduct(int id, [FromBody] Product product)
        {
            if (product == null)
                return BadRequest(new ServiceResponse(false, "Product cannot be null"));

            product.Id = id;
            try
            {
                var response = await _productRepository.UpdateProductAsync(product);
                if (!response.Flag)
                    return BadRequest(response);

                return Ok(response);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new ServiceResponse(false, $"Server error: {ex.Message}"));
            }
        }


        [HttpPut("products/{id}/reduce-quantity")]
        public async Task<ActionResult<ServiceResponse>> ReduceProductQuantity(int id, [FromBody] int amount)
        {
            if (id <= 0)
                return BadRequest(new ServiceResponse(false, "Invalid product ID"));

            if (amount <= 0)
                return BadRequest(new ServiceResponse(false, "Amount must be greater than 0"));

            try
            {
                var response = await _productRepository.ReduceQuantityAsync(id, amount);
                if (!response.Flag)
                    return BadRequest(response);

                return Ok(response);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new ServiceResponse(false, $"Server error: {ex.Message}"));
            }
        }

    
        [HttpDelete("products/{id}")]
        public async Task<ActionResult<ServiceResponse>> DeleteProduct(int id)
        {
            
            if (id <= 0)
                return BadRequest(new ServiceResponse(false, "Invalid product ID"));
            
            try
            {
                
                var product = await _productRepository.GetProductByIdAsync(id);
                if (product == null)
                    return NotFound(new ServiceResponse(false, "Product not found"));
                
                var response = await _productRepository.DeleteProductAsync(id);
                if (!response.Flag)
                    return BadRequest(response);

                return Ok(response);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new ServiceResponse(false, $"Server error: {ex.Message}"));
            }
        }

        //CATEGORIES 

     
        [HttpGet("categories")]
        public async Task<ActionResult<List<Category>>> GetAllCategories()
        {
            try
            {
                var categories = await _categoryRepository.GetAllCategories(false);
                return Ok(categories);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new ServiceResponse(false, $"Server error: {ex.Message}"));
            }
        }

       
        [HttpGet("categories/{id}")]
        public async Task<ActionResult<Category>> GetCategoryById(int id)
        {
            try
            {
                var category = await _categoryRepository.GetCategoryByIdAsync(id);
                if (category == null)
                    return NotFound(new ServiceResponse(false, "Category not found"));

                return Ok(category);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new ServiceResponse(false, $"Server error: {ex.Message}"));
            }
        }

        
        [HttpPost("categories")]
        public async Task<ActionResult<ServiceResponse>> CreateCategory([FromBody] Category category)
        {
            if (category == null)
                return BadRequest(new ServiceResponse(false, "Category cannot be null"));

            try
            {
                var response = await _categoryRepository.AddCategory(category);
                if (!response.Flag)
                    return BadRequest(response);

                return Ok(response);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new ServiceResponse(false, $"Server error: {ex.Message}"));
            }
        }

       
        [HttpPut("categories/{id}")]
        public async Task<ActionResult<ServiceResponse>> UpdateCategory(int id, [FromBody] Category category)
        {
            if (category == null)
                return BadRequest(new ServiceResponse(false, "Category cannot be null"));

            category.Id = id;
            try
            {
                var response = await _categoryRepository.UpdateCategoryAsync(category);
                if (!response.Flag)
                    return BadRequest(response);

                return Ok(response);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new ServiceResponse(false, $"Server error: {ex.Message}"));
            }
        }


        [HttpDelete("categories/{id}")]
        public async Task<ActionResult<ServiceResponse>> DeleteCategory(int id)
        {
            try
            {
                var response = await _categoryRepository.DeleteCategoryAsync(id);
                if (!response.Flag)
                    return BadRequest(response);

                return Ok(response);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new ServiceResponse(false, $"Server error: {ex.Message}"));
            }
        }

        //STATISTICS


        [HttpGet("stats/overview")]
        public async Task<ActionResult<AdminStatsDto>> GetStatsOverview()
        {
            try
            {
                var totalUsers = await _userRepository.GetTotalUsersCountAsync();
                var newUsersThisWeek = await _userRepository.GetNewUsersThisWeekAsync();
                var totalProducts = await _productRepository.GetTotalProductsCountAsync();
                var newProductsThisWeek = await _productRepository.GetNewProductsThisWeekAsync();
                var totalCategories = await _categoryRepository.GetTotalCategoriesCountAsync();
                var totalOrders = await _orderRepository.GetTotalOrdersCountAsync();
                var newOrdersThisWeek = await _orderRepository.GetNewOrdersThisWeekAsync();
                var pendingOrders = await _orderRepository.GetPendingOrdersAsync(10);
                var pendingDtos = pendingOrders.Select(MapToOrderDto).ToList();

                var stats = new AdminStatsDto
                {
                    TotalUsers = totalUsers,
                    NewUsersThisWeek = newUsersThisWeek,
                    TotalProducts = totalProducts,
                    NewProductsThisWeek = newProductsThisWeek,
                    TotalCategories = totalCategories,
                    TotalOrders = totalOrders,
                    NewOrdersThisWeek = newOrdersThisWeek,
                    PendingOrders = pendingDtos,
                    GeneratedAt = DateTime.UtcNow
                };

                return Ok(stats);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new ServiceResponse(false, $"Server error: {ex.Message}"));
            }
        }
        // Mapping helper
        private static OrderDto MapToOrderDto(Order order)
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

    // DTOs
    public class UserUpdateDto
    {
        public string? Name { get; set; }
        public string? Email { get; set; }
        public string? PhoneNumber { get; set; }
        public string? Role { get; set; }
        public bool IsActive { get; set; } = true;
    }
}
