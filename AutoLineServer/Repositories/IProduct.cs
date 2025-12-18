using AutoLineSharedLibrary.Models;
using AutoLineSharedLibrary.Responses;

namespace AutoLineServer.Repositories
{
    public interface IProduct
    {
        Task<ServiceResponse> AddProduct(Product model);

        // Get products with optional server-side filters.
        Task<List<Product>> GetAllProducts(
            bool featuredProducts,
            string? search = null,
            string? category = null,
            string? fuelType = null,
            string? transmission = null,
            decimal? minPrice = null,
            decimal? maxPrice = null,
            int? minYear = null,
            int? maxYear = null
        );

        // Admin operations
        Task<List<Product>> GetAllProductsAsync(int page = 1, int pageSize = 50);
        Task<Product?> GetProductByIdAsync(int productId);
        Task<ServiceResponse> UpdateProductAsync(Product product);
        Task<ServiceResponse> DeleteProductAsync(int productId);
        Task<ServiceResponse> ReduceQuantityAsync(int productId, int amount);
        Task<int> GetTotalProductsCountAsync();
        Task<int> GetNewProductsThisWeekAsync();
    }
}
