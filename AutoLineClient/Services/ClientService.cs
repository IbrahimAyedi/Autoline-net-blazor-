using AutoLineSharedLibrary.Models;
using AutoLineSharedLibrary.Responses;
using System.Net.Http.Json;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Linq;
using System;

namespace AutoLineClient.Services
{
    public class ClientService : IProductService, ICategoryService
    {
        private readonly HttpClient _httpClient;
        private readonly IAuthService _authService;

        private const string ProductUrl = "api/product";
        private const string CategoryUrl = "api/category";

        public Action? ProductAction { get; set; }
        public Action? CategoryAction { get; set; }

        public List<Product> AllProducts { get; set; } = new();
        public List<Product> FeaturedProducts { get; set; } = new();
        public List<Category> AllCategories { get; set; } = new();

        public ClientService(HttpClient httpClient, IAuthService authService)
        {
            _httpClient = httpClient;
            _authService = authService;
        }
        public async Task<ServiceResponse> AddProduct(Product model)
        {
            await AttachTokenAsync();
            var response = await _httpClient.PostAsJsonAsync(ProductUrl, model);
            var check = await ReadAndCheckResponse(response);

            if (!check.IsSuccess)
                return new ServiceResponse(false, check.ErrorMessage);

            await LoadAllProducts();

            var content = await ReadContent(response);
            var apiResp = General.DeserializeObject<ServiceResponse>(content);

            return apiResp ?? new ServiceResponse(true, string.Empty);
        }

        public async Task<ServiceResponse> PurchaseProduct(int productId, int amount)
        {
            await AttachTokenAsync();
            try
            {
                var resp = await _httpClient.PostAsJsonAsync($"{ProductUrl}/products/{productId}/purchase", amount);
                var check = await ReadAndCheckResponse(resp);
                if (!check.IsSuccess)
                    return new ServiceResponse(false, check.ErrorMessage);

                var content = await ReadContent(resp);
                var apiResp = General.DeserializeObject<ServiceResponse>(content);
                // Refresh products cache to show updated quantities
                await LoadAllProducts();
                return apiResp ?? new ServiceResponse(true, string.Empty);
            }
            catch (Exception ex)
            {
                return new ServiceResponse(false, $"Error: {ex.Message}");
            }
        }

        public Task<List<Product>> GetAllProducts(bool featured)
        {
            if (featured)
                return Task.FromResult(FeaturedProducts);

            return Task.FromResult(AllProducts);
        }

        public async Task<Product?> GetProductById(int id)
        {
            try
            {
                var response = await _httpClient.GetAsync($"{ProductUrl}/{id}");
                var check = await ReadAndCheckResponse(response);
                if (!check.IsSuccess)
                    return null;

                return await response.Content.ReadFromJsonAsync<Product>();
            }
            catch
            {
                return null;
            }
        }

        public async Task LoadAllProducts()
        {
            AllProducts = await FetchProducts(false);
            FeaturedProducts = await FetchProducts(true);

            ProductAction?.Invoke();
        }

        private async Task<List<Product>> FetchProducts(bool featured)
        {
            try
            {
                var url = $"{ProductUrl}?featured={featured}";
                
                // DEBUG: Show what URL we're actually calling
                System.Diagnostics.Debug.WriteLine("=== FETCH PRODUCTS DEBUG ===");
                System.Diagnostics.Debug.WriteLine($"[ClientService] HttpClient BaseAddress: {_httpClient.BaseAddress}");
                System.Diagnostics.Debug.WriteLine($"[ClientService] Request URL (relative): {url}");
                System.Diagnostics.Debug.WriteLine($"[ClientService] Full URL will be: {_httpClient.BaseAddress}{url}");
                System.Diagnostics.Debug.WriteLine($"[ClientService] Featured: {featured}");
                
                var response = await _httpClient.GetAsync(url);
                
                System.Diagnostics.Debug.WriteLine($"[ClientService] Response Status: {response.StatusCode}");
                
                if (!response.IsSuccessStatusCode)
                {
                    var errorContent = await response.Content.ReadAsStringAsync();
                    System.Diagnostics.Debug.WriteLine($"[ClientService] ❌ API Error ({response.StatusCode})");
                    System.Diagnostics.Debug.WriteLine($"[ClientService] Response body: {errorContent}");
                    return new List<Product>();
                }

                var json = await ReadContent(response);
                System.Diagnostics.Debug.WriteLine($"[ClientService] ✅ Successfully fetched data ({json.Length} characters)");
                
                var products = General.DeserializeJsonStringList<Product>(json).ToList();
                System.Diagnostics.Debug.WriteLine($"[ClientService] ✅ Deserialized {products.Count} products");
                System.Diagnostics.Debug.WriteLine("=== END DEBUG ===\n");
                
                return products;
            }
            catch (HttpRequestException ex)
            {
                System.Diagnostics.Debug.WriteLine("=== FETCH PRODUCTS ERROR ===");
                System.Diagnostics.Debug.WriteLine($"[ClientService] ❌ HTTP Request Exception: {ex.Message}");
                System.Diagnostics.Debug.WriteLine($"[ClientService] Inner Exception: {ex.InnerException?.Message}");
                System.Diagnostics.Debug.WriteLine($"[ClientService] Stack trace: {ex.StackTrace}");
                System.Diagnostics.Debug.WriteLine("=== END ERROR ===\n");
                return new List<Product>();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("=== FETCH PRODUCTS EXCEPTION ===");
                System.Diagnostics.Debug.WriteLine($"[ClientService] ❌ Exception: {ex.GetType().Name} - {ex.Message}");
                System.Diagnostics.Debug.WriteLine($"[ClientService] Stack trace: {ex.StackTrace}");
                System.Diagnostics.Debug.WriteLine("=== END EXCEPTION ===\n");
                return new List<Product>();
            }
        }
        public async Task<ServiceResponse> AddCategory(Category model)
        {
            var response = await _httpClient.PostAsJsonAsync(CategoryUrl, model);
            var check = await ReadAndCheckResponse(response);

            if (!check.IsSuccess)
                return new ServiceResponse(false, check.ErrorMessage);

            await RefreshCategories();

            var content = await ReadContent(response);
            var apiResp = General.DeserializeObject<ServiceResponse>(content);

            return apiResp ?? new ServiceResponse(true, string.Empty);
        }

        public Task<List<Category>> GetAllCategories()
        {
            return Task.FromResult(AllCategories);
        }

        public async Task RefreshCategories()
        {
            try
            {
                var url = CategoryUrl;
                System.Diagnostics.Debug.WriteLine("=== FETCH CATEGORIES DEBUG ===");
                System.Diagnostics.Debug.WriteLine($"[ClientService] HttpClient BaseAddress: {_httpClient.BaseAddress}");
                System.Diagnostics.Debug.WriteLine($"[ClientService] Request URL: {url}");
                System.Diagnostics.Debug.WriteLine($"[ClientService] Full URL will be: {_httpClient.BaseAddress}{url}");
                
                var response = await _httpClient.GetAsync(url);
                System.Diagnostics.Debug.WriteLine($"[ClientService] Response Status: {response.StatusCode}");
                
                var check = await ReadAndCheckResponse(response);

                if (!check.IsSuccess)
                {
                    System.Diagnostics.Debug.WriteLine($"[ClientService] ❌ Failed to fetch categories: {check.ErrorMessage}");
                    System.Diagnostics.Debug.WriteLine("=== END DEBUG ===\n");
                    return;
                }

                var json = await ReadContent(response);
                AllCategories = General.DeserializeJsonStringList<Category>(json).ToList();
                System.Diagnostics.Debug.WriteLine($"[ClientService] ✅ Successfully loaded {AllCategories.Count} categories");
                System.Diagnostics.Debug.WriteLine("=== END DEBUG ===\n");
                
                CategoryAction?.Invoke();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("=== FETCH CATEGORIES ERROR ===");
                System.Diagnostics.Debug.WriteLine($"[ClientService] ❌ Exception: {ex.GetType().Name} - {ex.Message}");
                System.Diagnostics.Debug.WriteLine($"[ClientService] Stack trace: {ex.StackTrace}");
                System.Diagnostics.Debug.WriteLine("=== END ERROR ===\n");
                AllCategories = new();
            }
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

        private static async Task<string> ReadContent(HttpResponseMessage response)
            => await response.Content.ReadAsStringAsync();

        private static async Task<(bool IsSuccess, string ErrorMessage)> ReadAndCheckResponse(HttpResponseMessage response)
        {
            if (response.IsSuccessStatusCode)
                return (true, string.Empty);

            string body = await response.Content.ReadAsStringAsync();
            var message = !string.IsNullOrWhiteSpace(body)
                ? $"Server error: {response.StatusCode} - {body}"
                : $"Server error: {response.StatusCode}";

            return (false, message);
        }
    }
}
