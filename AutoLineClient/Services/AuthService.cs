using AutoLineSharedLibrary.Responses;
using Microsoft.AspNetCore.Components.Authorization;
using System.Net.Http.Json;
using System.Text.Json;

namespace AutoLineClient.Services
{
    public interface IAuthService
    {
        Task<AuthResponse> RegisterAsync(RegisterRequest request);
        Task<AuthResponse> LoginAsync(LoginRequest request);
        Task LogoutAsync();
        Task<string?> GetTokenAsync();
        Task<UserDTO?> GetCurrentUserAsync();
        Task<bool> IsAuthenticatedAsync();
    }

    public class AuthService : IAuthService
    {
        private readonly HttpClient _httpClient;
        private readonly ILocalStorageService _localStorage;
        private readonly AuthenticationStateProvider _authStateProvider;
        private const string TokenKey = "authToken";
        private const string UserKey = "authUser";
        private const string AuthUrl = "api/auth";

        public AuthService(HttpClient httpClient, ILocalStorageService localStorage, AuthenticationStateProvider authStateProvider)
        {
            _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
            _localStorage = localStorage ?? throw new ArgumentNullException(nameof(localStorage));
            _authStateProvider = authStateProvider ?? throw new ArgumentNullException(nameof(authStateProvider));
        }


        public async Task<AuthResponse> RegisterAsync(RegisterRequest request)
        {
            try
            {
                var response = await _httpClient.PostAsJsonAsync($"{AuthUrl}/register", request);
                var content = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                    return new AuthResponse { Flag = false, Message = "Registration failed. Please try again." };

                return ParseAuthResponse(content);
            }
            catch (Exception ex)
            {
                return new AuthResponse { Flag = false, Message = $"Error: {ex.Message}" };
            }
        }

        public async Task<AuthResponse> LoginAsync(LoginRequest request)
        {
            try
            {
                var response = await _httpClient.PostAsJsonAsync($"{AuthUrl}/login", request);
                var content = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    var errorResp = ParseAuthResponse(content);
                    return errorResp;
                }

                var result = ParseAuthResponse(content);
                if (result.Flag && !string.IsNullOrWhiteSpace(result.AccessToken))
                {
                    // Store token and user in localStorage
                    await StoreTokenAsync(result.AccessToken);
                    if (result.User != null)
                        await StoreUserAsync(result.User);
                    // Set HttpClient Authorization header for subsequent requests
                    _httpClient.DefaultRequestHeaders.Authorization = 
                        new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", result.AccessToken);
                    // Notify Blazor auth state provider (if present)
                    if (_authStateProvider is ClientAuthStateProvider clientProvider)
                    {
                        clientProvider.MarkUserAsAuthenticated(result.User);
                    }
                }

                return result;
            }
            catch (Exception ex)
            {
                return new AuthResponse { Flag = false, Message = $"Error: {ex.Message}" };
            }
        }

        public async Task LogoutAsync()
        {
            await ClearTokenAsync();
            await ClearUserAsync();
            // Clear HttpClient Authorization header
            _httpClient.DefaultRequestHeaders.Authorization = null;
            // Notify Blazor auth state provider
            if (_authStateProvider is ClientAuthStateProvider cp)
                cp.MarkUserAsLoggedOut();
        }

    
        public async Task<string?> GetTokenAsync()
        {
            return await GetFromLocalStorageAsync(TokenKey);
        }

        public async Task<UserDTO?> GetCurrentUserAsync()
        {
            var userJson = await GetFromLocalStorageAsync(UserKey);
            if (string.IsNullOrWhiteSpace(userJson))
                return null;

            try
            {
                return JsonSerializer.Deserialize<UserDTO>(userJson);
            }
            catch
            {
                return null;
            }
        }

        public async Task<bool> IsAuthenticatedAsync()
        {
            var token = await GetTokenAsync();
            return !string.IsNullOrWhiteSpace(token);
        }
        private AuthResponse ParseAuthResponse(string jsonContent)
        {
            try
            {
                return JsonSerializer.Deserialize<AuthResponse>(
                    jsonContent,
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true }
                ) ?? new AuthResponse { Flag = false, Message = "Unknown error" };
            }
            catch
            {
                return new AuthResponse { Flag = false, Message = "Failed to parse response" };
            }
        }

        private async Task StoreTokenAsync(string token)
        {
            await _localStorage.SetItemAsync(TokenKey, token);
        }

        private async Task ClearTokenAsync()
        {
            await _localStorage.RemoveItemAsync(TokenKey);
        }

        private async Task StoreUserAsync(UserDTO user)
        {
            var userJson = JsonSerializer.Serialize(user);
            await _localStorage.SetItemAsync(UserKey, userJson);
        }

        private async Task ClearUserAsync()
        {
            await _localStorage.RemoveItemAsync(UserKey);
        }

        private async Task<string?> GetFromLocalStorageAsync(string key)
        {
            return await _localStorage.GetItemAsync(key);
        }
    }
}
