using AutoLineClient.Services;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Syncfusion.Blazor;

namespace AutoLineClient
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            var builder = WebAssemblyHostBuilder.CreateDefault(args);

            // Add root components
            builder.RootComponents.Add<App>("#app");
            builder.RootComponents.Add<HeadOutlet>("head::after");

          
            builder.Services.AddScoped(sp => new HttpClient 
            { 
                BaseAddress = new Uri("http://localhost:5158/"),  
                Timeout = TimeSpan.FromSeconds(30)               
            });
         

            // Register services
            builder.Services.AddScoped<IProductService, ClientService>();
            builder.Services.AddScoped<ICategoryService, ClientService>();
            // LocalStorage service (pure C# wrapper around IJSRuntime)
            builder.Services.AddScoped<ILocalStorageService, LocalStorageService>();
            builder.Services.AddScoped<IAuthService, AuthService>();
            // Admin service for calling /api/admin/* endpoints
            builder.Services.AddScoped<IAdminService, AdminService>();
            // Order service for calling /api/order/* endpoints
            builder.Services.AddScoped<IOrderService, OrderService>();
            // Payment service for calling /api/payments endpoints
            builder.Services.AddScoped<PaymentApiService>();
            // Authentication state provider and authorization
            builder.Services.AddOptions();
            builder.Services.AddAuthorizationCore();
            builder.Services.AddScoped<Microsoft.AspNetCore.Components.Authorization.AuthenticationStateProvider, ClientAuthStateProvider>();
            builder.Services.AddSyncfusionBlazor();

            var host = builder.Build();

            await host.RunAsync();
        }
    }
}
