using AutoLineSharedLibrary.Models;
using AutoLineSharedLibrary.Responses;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace AutoLineClient.Services
{
    public interface IProductService
    {
        Action? ProductAction { get; set; }

        Task<ServiceResponse> AddProduct(Product model);
        Task<List<Product>> GetAllProducts(bool featuredProducts);
        Task<Product?> GetProductById(int id);


        // Ensure client-side cache is populated from server
        Task LoadAllProducts();

        Task<ServiceResponse> PurchaseProduct(int productId, int amount);

        List<Product> AllProducts { get; set; }
        List<Product> FeaturedProducts { get; set; }
    }
}
