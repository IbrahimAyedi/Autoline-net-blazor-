using AutoLineServer.Repositories;
using AutoLineServer.Services;
using AutoLineSharedLibrary.Responses;
using Microsoft.AspNetCore.Mvc;
using System.Threading.Tasks;

namespace AutoLineServer.Controllers
{

    [Route("api/[controller]")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        private readonly IUser _userRepository;
        private readonly IPasswordHasher _passwordHasher;
        private readonly ITokenService _tokenService;
        private readonly ILogger<AuthController> _logger;
        private readonly IWebHostEnvironment _env;

        public AuthController(IUser userRepository, IPasswordHasher passwordHasher, ITokenService tokenService, ILogger<AuthController> logger, IWebHostEnvironment env)
        {
            _userRepository = userRepository ?? throw new ArgumentNullException(nameof(userRepository));
            _passwordHasher = passwordHasher ?? throw new ArgumentNullException(nameof(passwordHasher));
            _tokenService = tokenService ?? throw new ArgumentNullException(nameof(tokenService));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _env = env ?? throw new ArgumentNullException(nameof(env));
        }

      
        [HttpPost("register")]
        public async Task<ActionResult<AuthResponse>> Register([FromBody] RegisterRequest request)
        {
            try
            {
                if (request is null)
                    return BadRequest(new AuthResponse { Flag = false, Message = "Request body cannot be empty" });

                if (string.IsNullOrWhiteSpace(request.Email))
                    return BadRequest(new AuthResponse { Flag = false, Message = "Email is required" });

                if (string.IsNullOrWhiteSpace(request.Password))
                    return BadRequest(new AuthResponse { Flag = false, Message = "Password is required" });

                if (request.Password.Length < 6)
                    return BadRequest(new AuthResponse { Flag = false, Message = "Password must be at least 6 characters" });

                // Check if email already exists
                var emailExists = await _userRepository.EmailExistsAsync(request.Email);
                if (emailExists)
                    return BadRequest(new AuthResponse { Flag = false, Message = "Email already registered" });

                // Hash password
                var passwordHash = _passwordHasher.HashPassword(request.Password);

                // Register user
                var response = await _userRepository.RegisterAsync(
                    request.Name ?? string.Empty,
                    request.Email,
                    passwordHash,
                    request.PhoneNumber ?? string.Empty
                );

                if (!response.Flag)
                    return BadRequest(new AuthResponse { Flag = false, Message = response.Message });

                return Ok(new AuthResponse { Flag = true, Message = "Registration successful. Please log in." });
            }
            catch (Exception ex)
            {
                // Log via ILogger
                _logger.LogError(ex, "Unhandled exception in Register");

                // Also write to server_errors.log for a persistent trace
                try
                {
                    var logPath = System.IO.Path.Combine(AppContext.BaseDirectory, "..", "server_errors.log");
                    var entry = $"{DateTime.UtcNow:o} [Register] {ex}\n";
                    System.IO.File.AppendAllText(logPath, entry);
                }
                catch
                {
                    // ignore logging failures
                }

                // In development, include full exception text for faster debugging
                if (_env.IsDevelopment())
                    return StatusCode(500, new AuthResponse { Flag = false, Message = $"Server error: {ex}\n" });

                return StatusCode(500, new AuthResponse { Flag = false, Message = "Server error occurred. Check server logs." });
            }
        }

        
        [HttpPost("login")]
        public async Task<ActionResult<AuthResponse>> Login([FromBody] LoginRequest request)
        {
            try
            {
                if (request is null)
                    return BadRequest(new AuthResponse { Flag = false, Message = "Request body cannot be empty" });

                if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
                    return BadRequest(new AuthResponse { Flag = false, Message = "Email and password are required" });

                // Retrieve user
                var user = await _userRepository.GetUserByEmailAsync(request.Email);
                if (user is null)
                    return Unauthorized(new AuthResponse { Flag = false, Message = "Invalid email or password" });

                // Verify password
                var isValidPassword = _passwordHasher.VerifyPassword(request.Password, user.PasswordHash ?? string.Empty);
                if (!isValidPassword)
                    return Unauthorized(new AuthResponse { Flag = false, Message = "Invalid email or password" });

                // Generate JWT token
                var token = _tokenService.GenerateToken(user);

                var userDto = new UserDTO
                {
                    Id = user.Id,
                    Name = user.Name,
                    Email = user.Email,
                    PhoneNumber = user.PhoneNumber,
                    Role = user.Role
                };

                return Ok(new AuthResponse
                {
                    Flag = true,
                    Message = "Login successful",
                    AccessToken = token,
                    User = userDto
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new AuthResponse { Flag = false, Message = $"Server error: {ex.Message}" });
            }
        }
    }
}
