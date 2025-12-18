using AutoLineServer.Data;

using AutoLineSharedLibrary.Models;
using AutoLineSharedLibrary.Responses;
using Microsoft.EntityFrameworkCore;

namespace AutoLineServer.Repositories
{
  
    public class ProductRepository : IProduct
    {
        private readonly AppDbContext _appDbContext;

        public ProductRepository(AppDbContext appDbContext)
        {
            _appDbContext = appDbContext ?? throw new ArgumentNullException(nameof(appDbContext));
        }

       
        public async Task<ServiceResponse> AddProduct(Product model)
        {
            try
            {
                if (model is null)
                    return new ServiceResponse(false, "Model is null");
                // Validate category exists to avoid FK constraint violations
                var categoryExists = await _appDbContext.Categories
                    .AnyAsync(c => c.Id == model.CategoryId);

                if (!categoryExists)
                    return new ServiceResponse(false, "Specified category does not exist");

                var result = await CheckName(model.Name!);
                if (!result.Flag)
                    return new ServiceResponse(false, result.Message);

                // Set DateUploaded if not already set
                if (!model.DateUploaded.HasValue)
                    model.DateUploaded = DateTime.Now;

                // Validate quantity
                if (model.Quantity < 0)
                    return new ServiceResponse(false, "Quantity cannot be negative");

                _appDbContext.Products.Add(model);
                await Commit();

                return new ServiceResponse(true, "Product Saved Successfully");
            }
            catch (DbUpdateException dbEx)
            {
                var innerException = dbEx.InnerException?.Message ?? dbEx.Message;
                return new ServiceResponse(false, $"Database error: {innerException}");
            }
            catch (Exception ex)
            {
                return new ServiceResponse(false, $"Unexpected error: {ex.Message}");
            }
        }

        /// <param name="featuredProducts">If true, returns only products uploaded within the last 7 days and marked as available.</param>
        public async Task<List<Product>> GetAllProducts(bool featuredProducts, string? search = null, string? category = null, string? fuelType = null, string? transmission = null, decimal? minPrice = null, decimal? maxPrice = null, int? minYear = null, int? maxYear = null)
        {
            var query = _appDbContext.Products
                .Include(p => p.Category)
                .AsQueryable();

            if (featuredProducts)
            {
                var sevenDaysAgo = DateTime.Now.AddDays(-7);
                query = query.Where(p => p.DateUploaded >= sevenDaysAgo && p.Available);
            }

            // Apply server-side filters
            if (!string.IsNullOrWhiteSpace(search))
            {
                var lowered = search.Trim().ToLower();
                query = query.Where(p =>
                    p.Name.ToLower().Contains(lowered) ||
                    p.Brand.ToLower().Contains(lowered) ||
                    (p.Category != null && p.Category.Name != null && p.Category.Name.ToLower().Contains(lowered))
                );
            }

            if (!string.IsNullOrWhiteSpace(category))
            {
                var catLower = category.Trim().ToLower();
                query = query.Where(p => p.Category != null && p.Category.Name != null && p.Category.Name.ToLower() == catLower);
            }

            if (!string.IsNullOrWhiteSpace(fuelType))
            {
                var fLower = fuelType.Trim().ToLower();
                query = query.Where(p => p.FuelType != null && p.FuelType.ToLower() == fLower);
            }

            if (!string.IsNullOrWhiteSpace(transmission))
            {
                var tLower = transmission.Trim().ToLower();
                query = query.Where(p => p.Transmission != null && p.Transmission.ToLower() == tLower);
            }

            if (minPrice.HasValue && minPrice.Value > 0)
            {
                query = query.Where(p => p.Price >= minPrice.Value);
            }

            if (maxPrice.HasValue && maxPrice.Value > 0)
            {
                query = query.Where(p => p.Price <= maxPrice.Value);
            }

            if (minYear.HasValue && minYear.Value > 0)
            {
                query = query.Where(p => p.Year >= minYear.Value);
            }

            if (maxYear.HasValue && maxYear.Value > 0)
            {
                query = query.Where(p => p.Year <= maxYear.Value);
            }

            return await query.OrderByDescending(p => p.DateUploaded).ToListAsync();
        }

       
        private async Task<ServiceResponse> CheckName(string name)
        {
            var lowered = name.ToLower();
            var product = await _appDbContext.Products
                .FirstOrDefaultAsync(x => x.Name.ToLower() == lowered);

            return product is null
                ? new ServiceResponse(true, string.Empty)
                : new ServiceResponse(false, "Product with this name already exists");
        }

      
        private async Task Commit()
        {
            await _appDbContext.SaveChangesAsync();
        }

       
        public async Task<List<Product>> GetAllProductsAsync(int page = 1, int pageSize = 50)
        {
            if (page < 1) page = 1;
            if (pageSize < 1) pageSize = 50;
            if (pageSize > 500) pageSize = 500;

            var skip = (page - 1) * pageSize;
            return await _appDbContext.Products
                .Include(p => p.Category)
                .OrderByDescending(p => p.DateUploaded)
                .Skip(skip)
                .Take(pageSize)
                .ToListAsync();
        }

     
        public async Task<Product?> GetProductByIdAsync(int productId)
        {
            return await _appDbContext.Products
                .Include(p => p.Category)
                .FirstOrDefaultAsync(p => p.Id == productId);
        }

     
        public async Task<ServiceResponse> UpdateProductAsync(Product product)
        {
            if (product == null || product.Id <= 0)
                return new ServiceResponse(false, "Invalid product");

            try
            {
                var existingProduct = await _appDbContext.Products.FindAsync(product.Id);
                if (existingProduct == null)
                    return new ServiceResponse(false, "Product not found");

                // Validate category exists
                var categoryExists = await _appDbContext.Categories
                    .AnyAsync(c => c.Id == product.CategoryId);
                if (!categoryExists)
                    return new ServiceResponse(false, "Specified category does not exist");

                // Update fields
                existingProduct.Name = product.Name ?? existingProduct.Name;
                existingProduct.Brand = product.Brand ?? existingProduct.Brand;
                existingProduct.Year = product.Year;
                existingProduct.Condition = product.Condition ?? existingProduct.Condition;
                existingProduct.Price = product.Price;
                existingProduct.Description = product.Description ?? existingProduct.Description;
                existingProduct.ImageUrl = product.ImageUrl ?? existingProduct.ImageUrl;
                existingProduct.Mileage = product.Mileage;
                existingProduct.FuelType = product.FuelType ?? existingProduct.FuelType;
                existingProduct.Transmission = product.Transmission ?? existingProduct.Transmission;
                existingProduct.Available = product.Available;
                if (product.Quantity < 0)
                    return new ServiceResponse(false, "Quantity cannot be negative");
                existingProduct.Quantity = product.Quantity;
                existingProduct.CategoryId = product.CategoryId;

                await _appDbContext.SaveChangesAsync();
                return new ServiceResponse(true, "Product updated successfully");
            }
            catch (Exception ex)
            {
                return new ServiceResponse(false, $"Error updating product: {ex.Message}");
            }
        }

      
        public async Task<ServiceResponse> ReduceQuantityAsync(int productId, int amount)
        {
            if (productId <= 0)
                return new ServiceResponse(false, "Invalid product ID");

            if (amount <= 0)
                return new ServiceResponse(false, "Amount must be greater than 0");

            try
            {
                var product = await _appDbContext.Products.FindAsync(productId);
                if (product == null)
                    return new ServiceResponse(false, "Product not found");

                if (product.Quantity < amount)
                    return new ServiceResponse(false, "Insufficient stock");

                product.Quantity -= amount;
                await _appDbContext.SaveChangesAsync();

                return new ServiceResponse(true, "Quantity reduced successfully");
            }
            catch (DbUpdateException dbEx)
            {
                var innerException = dbEx.InnerException?.Message ?? dbEx.Message;
                return new ServiceResponse(false, $"Database error: {innerException}");
            }
            catch (Exception ex)
            {
                return new ServiceResponse(false, $"Error reducing quantity: {ex.Message}");
            }
        }

       
        public async Task<ServiceResponse> DeleteProductAsync(int productId)
        {
            if (productId <= 0)
                return new ServiceResponse(false, "Invalid product ID");

            try
            {
                var product = await _appDbContext.Products.FindAsync(productId);
                if (product == null)
                    return new ServiceResponse(false, "Product not found");

                // Hard delete: permanently remove product from database
                _appDbContext.Products.Remove(product);
                await _appDbContext.SaveChangesAsync();
                
                return new ServiceResponse(true, "Product permanently deleted");
            }
            catch (DbUpdateException dbEx)
            {
                var innerException = dbEx.InnerException?.Message ?? dbEx.Message;
                return new ServiceResponse(false, $"Database error: {innerException}");
            }
            catch (Exception ex)
            {
                return new ServiceResponse(false, $"Error deleting product: {ex.Message}");
            }
        }

     
        public async Task<int> GetTotalProductsCountAsync()
        {
            return await _appDbContext.Products.CountAsync();
        }

  
        public async Task<int> GetNewProductsThisWeekAsync()
        {
            var weekAgo = DateTime.Now.AddDays(-7);
            return await _appDbContext.Products
                .Where(p => p.DateUploaded >= weekAgo)
                .CountAsync();
        }
    }
}
