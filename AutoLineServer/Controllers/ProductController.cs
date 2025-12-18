using AutoLineServer.Repositories;
using AutoLineSharedLibrary.Models;
using AutoLineSharedLibrary.Responses;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;

namespace AutoLineServer.Controllers
{
  
    [Route("api/[controller]")]
    [ApiController]
    public class ProductController : ControllerBase
    {
        private readonly IProduct _productRepository;

        public ProductController(IProduct productRepository)
        {
            _productRepository = productRepository ?? throw new ArgumentNullException(nameof(productRepository));
        }

       
        [HttpGet]
        public async Task<ActionResult<List<Product>>> GetAllProducts(
            bool featured = false,
            string? search = null,
            string? category = null,
            string? fuelType = null,
            string? transmission = null,
            decimal? minPrice = null,
            decimal? maxPrice = null,
            int? minYear = null,
            int? maxYear = null)
        {
            var products = await _productRepository.GetAllProducts(featured, search, category, fuelType, transmission, minPrice, maxPrice, minYear, maxYear);
            return Ok(products);
        }

        
        [HttpGet("{id:int}")]
        public async Task<ActionResult<Product>> GetProductById(int id)
        {
            if (id <= 0) return BadRequest(new ServiceResponse(false, "Invalid product id"));

            var product = await _productRepository.GetProductByIdAsync(id);
            if (product == null) return NotFound(new ServiceResponse(false, "Product not found"));

            return Ok(product);
        }

        [HttpPost]
        [Authorize]  // Require authentication for POST operations
        public async Task<ActionResult<ServiceResponse>> AddProduct(Product model)
        {
            try
            {
                if (model is null)
                    return BadRequest(new ServiceResponse(false, "Product model cannot be null"));

                var response = await _productRepository.AddProduct(model);
                return Ok(response);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new ServiceResponse(false, $"Server error: {ex.Message}"));
            }
        }

        [HttpPost("products/{id}/purchase")]
        [Authorize]
        public async Task<ActionResult<ServiceResponse>> PurchaseProduct(int id, [FromBody] int amount)
        {
            if (id <= 0) return BadRequest(new ServiceResponse(false, "Invalid product ID"));
            if (amount <= 0) return BadRequest(new ServiceResponse(false, "Amount must be greater than 0"));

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
    }
}
