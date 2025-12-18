
using AutoLineServer.Data;
using AutoLineServer.Repositories;
using AutoLineServer.Services;
using System.IO;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using AutoLineSharedLibrary.Models;
using Microsoft.Extensions.DependencyInjection;

namespace AutoLineServer
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Add services to the container
            builder.Services.AddControllersWithViews();
            builder.Services.AddRazorPages();
            builder.Services.AddControllers()
                .AddJsonOptions(options =>
                {
                    options.JsonSerializerOptions.PropertyNameCaseInsensitive = true;
                    options.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
                    options.JsonSerializerOptions.AllowTrailingCommas = true;
                    options.JsonSerializerOptions.UnmappedMemberHandling = JsonUnmappedMemberHandling.Skip;
                });

            // Swagger/OpenAPI configuration
            builder.Services.AddEndpointsApiExplorer();
            builder.Services.AddSwaggerGen();

          
            builder.Services.AddCors(options =>
            {
                options.AddPolicy("AllowBlazorClient", policy =>
                {
                    policy
                        .WithOrigins(
                            "http://localhost:5283",      // Development frontend (Blazor client)
                            "https://localhost:7283",     // HTTPS development frontend
                            "http://localhost:3000",      // Alternative frontend port
                            "http://localhost:4200"       // Alternative frontend port
                        )
                        .AllowAnyMethod()                 // Allow GET, POST, PUT, DELETE, OPTIONS
                        .AllowAnyHeader()                 // Allow any headers (Content-Type, Authorization, etc.)
                        .AllowCredentials();              // Allow cookies/credentials for JWT authentication
                });
            });
           

            // Database context configuration
            builder.Services.AddDbContext<AppDbContext>(options =>
            {
                options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")
                    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found"));
            });

            // Register repositories and services
            builder.Services.AddScoped<IProduct, ProductRepository>();
            builder.Services.AddScoped<ICategory, CategoryRepository>();
            builder.Services.AddScoped<IUser, UserRepository>();
            builder.Services.AddScoped<IOrderRepository, OrderRepository>();
            builder.Services.AddScoped<IPaymentRepository, PaymentRepository>();

            // Register authentication services
            builder.Services.AddScoped<IPasswordHasher, PasswordHasher>();
            builder.Services.AddScoped<ITokenService, TokenService>();
            builder.Services.AddScoped<IPaymentService, PaymentService>();

            // Configure JWT Authentication
            var jwtSettings = builder.Configuration.GetSection("JwtSettings");
            var secretKey = jwtSettings["SecretKey"];

            if (string.IsNullOrWhiteSpace(secretKey))
                throw new InvalidOperationException("JwtSettings:SecretKey is not configured in appsettings.json");

            var key = Encoding.UTF8.GetBytes(secretKey);

            builder.Services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
            })
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(key),
                    ValidateIssuer = !string.IsNullOrWhiteSpace(jwtSettings["Issuer"]),
                    ValidIssuer = jwtSettings["Issuer"],
                    ValidateAudience = !string.IsNullOrWhiteSpace(jwtSettings["Audience"]),
                    ValidAudience = jwtSettings["Audience"],
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.Zero,
                    RoleClaimType = System.Security.Claims.ClaimTypes.Role
                };
            });

            var app = builder.Build();

          
            app.Use(async (context, next) =>
            {
                try
                {
                    await next();
                }
                catch (Exception ex)
                {
                    try
                    {
                        var logPath = Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "server_errors.log");
                        var entry = $"{DateTime.UtcNow:o} - Unhandled exception: {ex}\n";
                        File.AppendAllText(logPath, entry);
                    }
                    catch
                    {
                        // Swallow any logging failure to avoid masking the original exception
                    }

                    throw; // rethrow so normal error handling still occurs
                }
            });

            // Configure the HTTP request pipeline
            if (app.Environment.IsDevelopment())
            {
                app.UseSwagger();
                app.UseSwaggerUI();
                app.UseWebAssemblyDebugging();
            }
            
           
            app.Use(async (context, next) =>
            {
                var path = context.Request.Path.Value ?? "";
                // Block Browser Link requests and signalR connections
                if (path.Contains("browserLink", StringComparison.OrdinalIgnoreCase) ||
                    path.Contains("BrowserLink", StringComparison.OrdinalIgnoreCase) ||
                    path.Contains("__browserLink", StringComparison.OrdinalIgnoreCase) ||
                    path.Contains("SignalR", StringComparison.OrdinalIgnoreCase) && path.Contains("browserLink", StringComparison.OrdinalIgnoreCase))
                {
                    context.Response.StatusCode = 404;
                    await context.Response.WriteAsync("Browser Link disabled");
                    return;
                }
                
                // Remove Browser Link from HTML responses
                if (context.Response.ContentType?.Contains("text/html") == true)
                {
                    var originalBodyStream = context.Response.Body;
                    using var responseBody = new MemoryStream();
                    context.Response.Body = responseBody;
                    
                    await next();
                    
                    responseBody.Seek(0, SeekOrigin.Begin);
                    var html = await new StreamReader(responseBody).ReadToEndAsync();
                    
                    // Remove Browser Link script tags and initialization data
                    html = System.Text.RegularExpressions.Regex.Replace(html, 
                        @"<script[^>]*browserLink[^>]*>.*?</script>", 
                        "", 
                        System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.Singleline);
                    html = System.Text.RegularExpressions.Regex.Replace(html, 
                        @"<script[^>]*BrowserLink[^>]*>.*?</script>", 
                        "", 
                        System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.Singleline);
                    html = System.Text.RegularExpressions.Regex.Replace(html, 
                        @"<[^>]*id=[""']__browserLink[^>]*>.*?</[^>]*>", 
                        "", 
                        System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.Singleline);
                    
                    var bytes = System.Text.Encoding.UTF8.GetBytes(html);
                    context.Response.ContentLength = bytes.Length;
                    await originalBodyStream.WriteAsync(bytes);
                    return;
                }
                
                await next();
            });
            // ===========================================

            app.UseHttpsRedirection();
            app.UseBlazorFrameworkFiles();
            app.UseStaticFiles();

            // ========== APPLY CORS POLICY FIRST ==========
            // IMPORTANT: CORS must be applied BEFORE authentication/authorization
            app.UseCors("AllowBlazorClient");
            // =============================================

            // Use authentication and authorization middleware
            app.UseAuthentication();
            app.UseAuthorization();

            // Map routes
            app.MapRazorPages();
            app.MapControllers();
            app.MapFallbackToFile("index.html");

            // Seed standard categories if missing (Berline, SUV, Hatchback, Coupé, Break, Minivan, Convertible)
            using (var scope = app.Services.CreateScope())
            {
                try
                {
                    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

                    // Ensure the DateUploaded column exists (some older DBs may lack it)
                    try
                    {
                        db.Database.ExecuteSqlRaw(@"IF COL_LENGTH('dbo.Categories','DateUploaded') IS NULL BEGIN ALTER TABLE dbo.Categories ADD DateUploaded datetime2 NULL END");
                    }
                    catch
                    {
                        // Ignore failures modifying schema during startup; seeding will still proceed if possible.
                    }

                    var standardCategories = new[] { "Berline", "SUV", "Hatchback", "Coupé", "Break", "Minivan", "Convertible" };

                    foreach (var name in standardCategories)
                    {
                        var exists = db.Categories.Any(c => c.Name != null && c.Name.ToLower() == name.ToLower());
                        if (!exists)
                        {
                            // Use nullable DateUploaded (column may have just been added)
                            db.Categories.Add(new Category { Name = name, DateUploaded = DateTime.Now });
                        }
                    }

                    // ========== SEED INITIAL ADMIN USER ==========
                    // lehna kifeh sn3et admin
                    var adminEmail = Environment.GetEnvironmentVariable("INITIAL_ADMIN_EMAIL");
                    var adminPassword = Environment.GetEnvironmentVariable("INITIAL_ADMIN_PASSWORD");
                    var adminName = Environment.GetEnvironmentVariable("INITIAL_ADMIN_NAME") ?? "Administrator";

                    if (!string.IsNullOrWhiteSpace(adminEmail) && !string.IsNullOrWhiteSpace(adminPassword))
                    {
                        var adminExists = db.Users.Any(u => u.Email!.ToLower() == adminEmail.ToLower());
                        if (!adminExists)
                        {
                            var passwordHasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();
                            var hashedPassword = passwordHasher.HashPassword(adminPassword);

                            db.Users.Add(new User
                            {
                                Name = adminName,
                                Email = adminEmail.ToLower(),
                                PasswordHash = hashedPassword,
                                PhoneNumber = string.Empty,
                                Role = "Admin",
                                IsActive = true,
                                DateCreated = DateTime.UtcNow
                            });
                        }
                    }
                

                    db.SaveChanges();
                }
                catch
                {
                    // Swallow exceptions during seeding to avoid breaking startup in development.
                }
            }

            app.Run();
        }
    }
}