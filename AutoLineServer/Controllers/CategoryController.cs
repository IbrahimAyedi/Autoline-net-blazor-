using AutoLineServer.Repositories;
using AutoLineSharedLibrary.Models;
using AutoLineSharedLibrary.Responses;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;

namespace AutoLineServer.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class CategoryController : ControllerBase
    {
        private readonly ICategory _ICategoryService;

        public CategoryController(ICategory categoryService)
        {
            _ICategoryService = categoryService ?? throw new ArgumentNullException(nameof(categoryService));
        }

      
        [HttpGet]
        public async Task<ActionResult<List<Category>>> GetAllCategories()
        {
            var categories = await _ICategoryService.GetAllCategories();
            return Ok(categories);
        }

        [HttpPost]
        [Authorize]  // Require authentication for POST operations
        public async Task<ActionResult<ServiceResponse>> AddCategory(Category model)
        {
            try
            {
                if (model is null)
                    return BadRequest(new ServiceResponse(false, "Category model cannot be null"));

                var response = await _ICategoryService.AddCategory(model);
                return Ok(response);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new ServiceResponse(false, $"Server error: {ex.Message}"));
            }
        }
    }
}
