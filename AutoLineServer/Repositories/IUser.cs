using AutoLineSharedLibrary.Models;
using AutoLineSharedLibrary.Responses;
using System.Threading.Tasks;

namespace AutoLineServer.Repositories
{
    public interface IUser
    {
        Task<ServiceResponse> RegisterAsync(string name, string email, string passwordHash, string phoneNumber);
        Task<User?> GetUserByEmailAsync(string email);
        Task<User?> GetUserByIdAsync(int id);
        Task<bool> EmailExistsAsync(string email);
        
        // Admin operations
        Task<List<User>> GetAllUsersAsync(int page = 1, int pageSize = 50);
        Task<ServiceResponse> UpdateUserAsync(User user);
        Task<ServiceResponse> DeleteUserAsync(int userId);
        Task<int> GetTotalUsersCountAsync();
        Task<int> GetNewUsersThisWeekAsync();
    }
}
