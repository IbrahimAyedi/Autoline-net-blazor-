using AutoLineSharedLibrary.Responses;
using Microsoft.AspNetCore.Components.Authorization;
using System.Security.Claims;
using System.Text.Json;
using System.IdentityModel.Tokens.Jwt;

namespace AutoLineClient.Services
{
    public class ClientAuthStateProvider : AuthenticationStateProvider
    {
        private readonly ILocalStorageService _localStorage;
        private const string TokenKey = "authToken";
        private const string UserKey = "authUser";
        private event Func<Task>? AuthStateChanged;

        public ClientAuthStateProvider(ILocalStorageService localStorage)
        {
            _localStorage = localStorage ?? throw new ArgumentNullException(nameof(localStorage));
        }

        public IDisposable NotifyAuthStateChanges(Func<Task> callback)
        {
            AuthStateChanged += callback;
            return new AuthStateUnsubscriber(this, callback);
        }

        private class AuthStateUnsubscriber : IDisposable
        {
            private readonly ClientAuthStateProvider _provider;
            private readonly Func<Task> _callback;

            public AuthStateUnsubscriber(ClientAuthStateProvider provider, Func<Task> callback)
            {
                _provider = provider;
                _callback = callback;
            }

            public void Dispose()
            {
                _provider.AuthStateChanged -= _callback;
            }
        }
        private bool IsTokenExpired(string? token)
        {
            if (string.IsNullOrWhiteSpace(token))
                return true;

            try
            {
                var handler = new JwtSecurityTokenHandler();
                if (!handler.CanReadToken(token))
                    return true;

                var jwtToken = handler.ReadJwtToken(token);
                var expClaim = jwtToken.Claims.FirstOrDefault(c => c.Type == "exp");
                
                if (expClaim == null)
                    return true;

                var expValue = expClaim.Value;
                if (long.TryParse(expValue, out var expUnix))
                {
                    var expDateTime = DateTimeOffset.FromUnixTimeSeconds(expUnix).DateTime;
                    return expDateTime <= DateTime.UtcNow;
                }

                return true;
            }
            catch
            {
                return true;
            }
        }

        public override async Task<AuthenticationState> GetAuthenticationStateAsync()
        {
            try
            {
                var token = await _localStorage.GetItemAsync(TokenKey);
                var userJson = await _localStorage.GetItemAsync(UserKey);

                // Check if token exists and is not expired
                if (string.IsNullOrWhiteSpace(token) || string.IsNullOrWhiteSpace(userJson) || IsTokenExpired(token))
                {
                    // Token expired or missing - clear storage and return anonymous
                    if (!string.IsNullOrWhiteSpace(token))
                    {
                        await _localStorage.RemoveItemAsync(TokenKey);
                        await _localStorage.RemoveItemAsync(UserKey);
                    }
                    
                    var anonymous = new ClaimsPrincipal(new ClaimsIdentity());
                    return new AuthenticationState(anonymous);
                }

                UserDTO? user = null;
                try 
                { 
                    user = JsonSerializer.Deserialize<UserDTO>(userJson!, new JsonSerializerOptions { PropertyNameCaseInsensitive = true }); 
                } 
                catch { }

                var claims = new List<Claim>();
                if (user != null)
                {
                    if (user.Id != 0)
                        claims.Add(new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()));
                    if (!string.IsNullOrWhiteSpace(user.Name))
                        claims.Add(new Claim(ClaimTypes.Name, user.Name!));
                    if (!string.IsNullOrWhiteSpace(user.Email))
                        claims.Add(new Claim(ClaimTypes.Email, user.Email!));
                    if (!string.IsNullOrWhiteSpace(user.Role))
                        claims.Add(new Claim(ClaimTypes.Role, user.Role!));
                }

                // Create authenticated identity
                var identity = new ClaimsIdentity(claims, "apiauth_type");
                var principal = new ClaimsPrincipal(identity);
                return new AuthenticationState(principal);
            }
            catch
            {
                var anonymous = new ClaimsPrincipal(new ClaimsIdentity());
                return new AuthenticationState(anonymous);
            }
        }

        public void MarkUserAsAuthenticated(UserDTO? user)
        {
            var claims = new List<Claim>();
            if (user != null)
            {
                if (user.Id != 0)
                    claims.Add(new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()));
                if (!string.IsNullOrWhiteSpace(user.Name))
                    claims.Add(new Claim(ClaimTypes.Name, user.Name!));
                if (!string.IsNullOrWhiteSpace(user.Email))
                    claims.Add(new Claim(ClaimTypes.Email, user.Email!));
                if (!string.IsNullOrWhiteSpace(user.Role))
                    claims.Add(new Claim(ClaimTypes.Role, user.Role!));
            }

            var identity = new ClaimsIdentity(claims, "apiauth_type");
            var principal = new ClaimsPrincipal(identity);

            NotifyAuthenticationStateChanged(Task.FromResult(new AuthenticationState(principal)));
            _ = RaiseAuthStateChangedAsync();
        }

        public void MarkUserAsLoggedOut()
        {
            var anonymous = new ClaimsPrincipal(new ClaimsIdentity());
            NotifyAuthenticationStateChanged(Task.FromResult(new AuthenticationState(anonymous)));
            _ = RaiseAuthStateChangedAsync();
        }

        private async Task RaiseAuthStateChangedAsync()
        {
            if (AuthStateChanged != null)
            {
                try
                {
                    foreach (var handler in AuthStateChanged.GetInvocationList().Cast<Func<Task>>())
                    {
                        await handler();
                    }
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Error raising auth state change: {ex.Message}");
                }
            }
        }
    }
}
