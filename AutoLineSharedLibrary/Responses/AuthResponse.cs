namespace AutoLineSharedLibrary.Responses
{
    public class RegisterRequest
    {
        public string? Name { get; set; }
        public string? Email { get; set; }
        public string? Password { get; set; }
        public string? PhoneNumber { get; set; }
    }

    public class LoginRequest
    {
        public string? Email { get; set; }
        public string? Password { get; set; }
    }

    public class AuthResponse
    {
        public bool Flag { get; set; }
        public string? Message { get; set; }
        public string? AccessToken { get; set; }
        public UserDTO? User { get; set; }
    }

    public class UserDTO
    {
        public int Id { get; set; }
        public string? Name { get; set; }
        public string? Email { get; set; }
        public string? PhoneNumber { get; set; }
        public string? Role { get; set; }
    }
}
