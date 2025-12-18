using AutoLineServer.Data;
using AutoLineSharedLibrary.Models;
using AutoLineSharedLibrary.Responses;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace AutoLineServer.Repositories
{
    public class CategoryRepository : ICategory
    {
        private readonly AppDbContext _appDbContext;

        public CategoryRepository(AppDbContext appDbContext)
        {
            _appDbContext = appDbContext ?? throw new ArgumentNullException(nameof(appDbContext));
        }

        // Add a new category
        public async Task<ServiceResponse> AddCategory(Category model)
        {
            if (model is null)
                return new ServiceResponse(false, "Model is null");

            var result = await CheckName(model.Name!);
            if (!result.Flag)
                return new ServiceResponse(false, result.Message);

            // Set DateUploaded if not already set
            if (!model.DateUploaded.HasValue)
                model.DateUploaded = DateTime.Now;

            _appDbContext.Categories.Add(model);
            await Commit();

            return new ServiceResponse(true, "Category saved successfully");
        }

        // Get all categories; optional filter for recent categories
        public async Task<List<Category>> GetAllCategories(bool featuredCategories = false)
        {
            var query = _appDbContext.Categories.AsQueryable();

            if (featuredCategories)
            {
                var sevenDaysAgo = DateTime.Now.AddDays(-7);
                query = query.Where(c => c.DateUploaded >= sevenDaysAgo);
            }

            return await query
                .OrderByDescending(c => c.DateUploaded)
                .ToListAsync();
        }

        // Check if category name is unique
        private async Task<ServiceResponse> CheckName(string name)
        {
            var lowered = name.ToLower();
            var category = await _appDbContext.Categories
                .FirstOrDefaultAsync(x => x.Name!.ToLower() == lowered);

            return category is null
                ? new ServiceResponse(true, string.Empty)
                : new ServiceResponse(false, "Category with this name already exists");
        }

        // Commit changes to DB
        private async Task Commit()
        {
            await _appDbContext.SaveChangesAsync();
        }

        // Admin operations

 
        public async Task<Category?> GetCategoryByIdAsync(int categoryId)
        {
            return await _appDbContext.Categories
                .FirstOrDefaultAsync(c => c.Id == categoryId);
        }

  
        public async Task<ServiceResponse> UpdateCategoryAsync(Category category)
        {
            if (category == null || category.Id <= 0)
                return new ServiceResponse(false, "Invalid category");

            try
            {
                var existingCategory = await _appDbContext.Categories.FindAsync(category.Id);
                if (existingCategory == null)
                    return new ServiceResponse(false, "Category not found");

                // Check for duplicate name
                var duplicate = await _appDbContext.Categories
                    .FirstOrDefaultAsync(c => c.Id != category.Id && c.Name!.ToLower() == category.Name!.ToLower());
                if (duplicate != null)
                    return new ServiceResponse(false, "Category with this name already exists");

                existingCategory.Name = category.Name ?? existingCategory.Name;
                await _appDbContext.SaveChangesAsync();
                return new ServiceResponse(true, "Category updated successfully");
            }
            catch (Exception ex)
            {
                return new ServiceResponse(false, $"Error updating category: {ex.Message}");
            }
        }

      
        public async Task<ServiceResponse> DeleteCategoryAsync(int categoryId)
        {
            if (categoryId <= 0)
                return new ServiceResponse(false, "Invalid category ID");

            try
            {
                var category = await _appDbContext.Categories.FindAsync(categoryId);
                if (category == null)
                    return new ServiceResponse(false, "Category not found");

                // Check if category has products
                var hasProducts = await _appDbContext.Products
                    .AnyAsync(p => p.CategoryId == categoryId);
                if (hasProducts)
                    return new ServiceResponse(false, "Cannot delete category with products");

                _appDbContext.Categories.Remove(category);
                await _appDbContext.SaveChangesAsync();
                return new ServiceResponse(true, "Category deleted successfully");
            }
            catch (Exception ex)
            {
                return new ServiceResponse(false, $"Error deleting category: {ex.Message}");
            }
        }

        public async Task<int> GetTotalCategoriesCountAsync()
        {
            return await _appDbContext.Categories.CountAsync();
        }
    }
}
