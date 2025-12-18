using AutoLineSharedLibrary.Models;
using AutoLineSharedLibrary.Responses;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace AutoLineServer.Repositories
{
    public interface ICategory
    {
        // Add a new category
        // Add a new category
        Task<ServiceResponse> AddCategory(Category model);

        // Get all categories; optionally filter "recent" ones
        Task<List<Category>> GetAllCategories(bool featuredCategories = false);
       
        // Admin operations
        Task<Category?> GetCategoryByIdAsync(int categoryId);
        Task<ServiceResponse> UpdateCategoryAsync(Category category);
        Task<ServiceResponse> DeleteCategoryAsync(int categoryId);
        Task<int> GetTotalCategoriesCountAsync();
    }
}
