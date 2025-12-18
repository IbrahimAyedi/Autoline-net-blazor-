using AutoLineSharedLibrary.Models;
using AutoLineSharedLibrary.Responses;
using System.Net.Http.Json;

namespace AutoLineClient.Services
{
    public interface IAdminService
    {
        Task<AdminStatsDto?> GetStatsAsync();
        Task<List<User>?> GetUsersAsync(int page = 1, int pageSize = 50);
        Task<User?> GetUserByIdAsync(int id);
        Task<ServiceResponse?> UpdateUserAsync(int id, User user);
        Task<ServiceResponse?> DeleteUserAsync(int id);

        Task<List<Product>?> GetProductsAsync(int page = 1, int pageSize = 50);
        Task<Product?> GetProductByIdAsync(int id);
        Task<ServiceResponse?> CreateProductAsync(Product product);
        Task<ServiceResponse?> UpdateProductAsync(int id, Product product);
        Task<ServiceResponse?> DeleteProductAsync(int id);
        Task<ServiceResponse?> ReduceQuantityAsync(int id, int amount);

        Task<List<Category>?> GetCategoriesAsync();
        Task<ServiceResponse?> CreateCategoryAsync(Category category);
        Task<ServiceResponse?> UpdateCategoryAsync(int id, Category category);
        Task<ServiceResponse?> DeleteCategoryAsync(int id);
    }

    public class AdminService : IAdminService
    {
        private readonly HttpClient _httpClient;
        private readonly IAuthService _authService;
        private const string AdminUrl = "api/admin";

        public AdminService(HttpClient httpClient, IAuthService authService)
        {
            _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
            _authService = authService ?? throw new ArgumentNullException(nameof(authService));
        }

        private async Task AttachTokenAsync()
        {
            var token = await _authService.GetTokenAsync();
            if (!string.IsNullOrWhiteSpace(token))
            {
                _httpClient.DefaultRequestHeaders.Authorization =
                    new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
            }
            else
            {
                _httpClient.DefaultRequestHeaders.Authorization = null;
            }
        }

        public async Task<AdminStatsDto?> GetStatsAsync()
        {
            await AttachTokenAsync();
            var resp = await _httpClient.GetAsync($"{AdminUrl}/stats/overview");
            if (!resp.IsSuccessStatusCode) return null;
            return await resp.Content.ReadFromJsonAsync<AdminStatsDto>();
        }

        // USERS
        public async Task<List<User>?> GetUsersAsync(int page = 1, int pageSize = 50)
        {
            await AttachTokenAsync();
            var resp = await _httpClient.GetAsync($"{AdminUrl}/users?page={page}&pageSize={pageSize}");
            if (!resp.IsSuccessStatusCode) return null;
            return await resp.Content.ReadFromJsonAsync<List<User>>();
        }

        public async Task<User?> GetUserByIdAsync(int id)
        {
            await AttachTokenAsync();
            var resp = await _httpClient.GetAsync($"{AdminUrl}/users/{id}");
            if (!resp.IsSuccessStatusCode) return null;
            return await resp.Content.ReadFromJsonAsync<User>();
        }

        public async Task<ServiceResponse?> UpdateUserAsync(int id, User user)
        {
            await AttachTokenAsync();
            var resp = await _httpClient.PutAsJsonAsync($"{AdminUrl}/users/{id}", new {
                name = user.Name,
                email = user.Email,
                phoneNumber = user.PhoneNumber,
                role = user.Role,
                isActive = user.IsActive
            });
            if (!resp.IsSuccessStatusCode) return null;
            return await resp.Content.ReadFromJsonAsync<ServiceResponse>();
        }

        public async Task<ServiceResponse?> DeleteUserAsync(int id)
        {
            await AttachTokenAsync();
            var resp = await _httpClient.DeleteAsync($"{AdminUrl}/users/{id}");
            if (!resp.IsSuccessStatusCode) return null;
            return await resp.Content.ReadFromJsonAsync<ServiceResponse>();
        }

        // PRODUCTS
        public async Task<List<Product>?> GetProductsAsync(int page = 1, int pageSize = 50)
        {
            await AttachTokenAsync();
            var resp = await _httpClient.GetAsync($"{AdminUrl}/products?page={page}&pageSize={pageSize}");
            if (!resp.IsSuccessStatusCode) return null;
            return await resp.Content.ReadFromJsonAsync<List<Product>>();
        }

        public async Task<Product?> GetProductByIdAsync(int id)
        {
            await AttachTokenAsync();
            var resp = await _httpClient.GetAsync($"{AdminUrl}/products/{id}");
            if (!resp.IsSuccessStatusCode) return null;
            return await resp.Content.ReadFromJsonAsync<Product>();
        }

        public async Task<ServiceResponse?> UpdateProductAsync(int id, Product product)
        {
            await AttachTokenAsync();
            var resp = await _httpClient.PutAsJsonAsync($"{AdminUrl}/products/{id}", product);
            if (!resp.IsSuccessStatusCode) return null;
            return await resp.Content.ReadFromJsonAsync<ServiceResponse>();
        }

        public async Task<ServiceResponse?> ReduceQuantityAsync(int id, int amount)
        {
            await AttachTokenAsync();
            var resp = await _httpClient.PutAsJsonAsync($"{AdminUrl}/products/{id}/reduce-quantity", amount);
            if (!resp.IsSuccessStatusCode) return null;
            return await resp.Content.ReadFromJsonAsync<ServiceResponse>();
        }

        public async Task<ServiceResponse?> DeleteProductAsync(int id)
        {
            await AttachTokenAsync();
            try
            {
                var resp = await _httpClient.DeleteAsync($"{AdminUrl}/products/{id}");
                
                // Handle all status codes
                if (resp.StatusCode == System.Net.HttpStatusCode.Unauthorized)
                {
                    return new ServiceResponse(false, "Unauthorized - Please log in again");
                }
                
                if (resp.StatusCode == System.Net.HttpStatusCode.Forbidden)
                {
                    return new ServiceResponse(false, "Forbidden - Admin rights required");
                }
                
                if (!resp.IsSuccessStatusCode)
                {
                    var errorContent = await resp.Content.ReadAsStringAsync();
                    return new ServiceResponse(false, $"Delete failed: {resp.StatusCode} - {errorContent}");
                }
                
                return await resp.Content.ReadFromJsonAsync<ServiceResponse>();
            }
            catch (HttpRequestException ex)
            {
                return new ServiceResponse(false, $"Network error: {ex.Message}");
            }
            catch (Exception ex)
            {
                return new ServiceResponse(false, $"Unexpected error: {ex.Message}");
            }
        }

        // CREATE
        public async Task<ServiceResponse?> CreateProductAsync(Product product)
        {
            await AttachTokenAsync();
            var resp = await _httpClient.PostAsJsonAsync($"{AdminUrl}/products", product);
            if (!resp.IsSuccessStatusCode) return null;
            return await resp.Content.ReadFromJsonAsync<ServiceResponse>();
        }

        // CATEGORIES
        public async Task<List<Category>?> GetCategoriesAsync()
        {
            await AttachTokenAsync();
            var resp = await _httpClient.GetAsync($"{AdminUrl}/categories");
            if (!resp.IsSuccessStatusCode) return null;
            return await resp.Content.ReadFromJsonAsync<List<Category>>();
        }

        public async Task<ServiceResponse?> CreateCategoryAsync(Category category)
        {
            await AttachTokenAsync();
            var resp = await _httpClient.PostAsJsonAsync($"{AdminUrl}/categories", category);
            if (!resp.IsSuccessStatusCode) return null;
            return await resp.Content.ReadFromJsonAsync<ServiceResponse>();
        }

        public async Task<ServiceResponse?> UpdateCategoryAsync(int id, Category category)
        {
            await AttachTokenAsync();
            var resp = await _httpClient.PutAsJsonAsync($"{AdminUrl}/categories/{id}", category);
            if (!resp.IsSuccessStatusCode) return null;
            return await resp.Content.ReadFromJsonAsync<ServiceResponse>();
        }

        public async Task<ServiceResponse?> DeleteCategoryAsync(int id)
        {
            await AttachTokenAsync();
            var resp = await _httpClient.DeleteAsync($"{AdminUrl}/categories/{id}");
            if (!resp.IsSuccessStatusCode) return null;
            return await resp.Content.ReadFromJsonAsync<ServiceResponse>();
        }
    }
}
