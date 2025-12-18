using AutoLineServer.Data;
using AutoLineSharedLibrary.Models;
using AutoLineSharedLibrary.Responses;
using Microsoft.EntityFrameworkCore;
using System;
using System.Threading.Tasks;

namespace AutoLineServer.Repositories
{
    public class UserRepository : IUser
    {
        private readonly AppDbContext _appDbContext;

        public UserRepository(AppDbContext appDbContext)
        {
            _appDbContext = appDbContext ?? throw new ArgumentNullException(nameof(appDbContext));
        }

        public async Task<ServiceResponse> RegisterAsync(string name, string email, string passwordHash, string phoneNumber)
        {
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(passwordHash))
                return new ServiceResponse(false, "Email and password are required");

            // Check if email already exists
            var existingUser = await GetUserByEmailAsync(email);
            if (existingUser != null)
                return new ServiceResponse(false, "Email already registered");

            var user = new User
            {
                Name = name?.Trim() ?? string.Empty,
                Email = email.Trim().ToLower(),
                PasswordHash = passwordHash,
                PhoneNumber = phoneNumber?.Trim(),
                DateCreated = DateTime.Now,
                IsActive = true
            };

            _appDbContext.Users.Add(user);
            try
            {
                await _appDbContext.SaveChangesAsync();
            }
            catch (Microsoft.EntityFrameworkCore.DbUpdateException dbEx)
            {
                // Handle database update exceptions (e.g., constraint violations)
                return new ServiceResponse(false, $"Database error: {dbEx.InnerException?.Message ?? dbEx.Message}");
            }
            catch (Exception ex)
            {
                return new ServiceResponse(false, $"Unexpected error: {ex.Message}");
            }

            return new ServiceResponse(true, "User registered successfully");
        }

        public async Task<User?> GetUserByEmailAsync(string email)
        {
            if (string.IsNullOrWhiteSpace(email))
                return null;

            var user = await _appDbContext.Users
                .FirstOrDefaultAsync(u => u.Email != null && u.Email.ToLower() == email.ToLower());

            return user;
        }

   
        public async Task<User?> GetUserByIdAsync(int id)
        {
            return await _appDbContext.Users.FindAsync(id);
        }


        public async Task<bool> EmailExistsAsync(string email)
        {
            if (string.IsNullOrWhiteSpace(email))
                return false;

            return await _appDbContext.Users
                .AnyAsync(u => u.Email != null && u.Email.ToLower() == email.ToLower());
        }

  
        public async Task<List<User>> GetAllUsersAsync(int page = 1, int pageSize = 50)
        {
            if (page < 1) page = 1;
            if (pageSize < 1) pageSize = 50;
            if (pageSize > 500) pageSize = 500; // Cap page size

            var skip = (page - 1) * pageSize;
            return await _appDbContext.Users
                .OrderByDescending(u => u.DateCreated)
                .Skip(skip)
                .Take(pageSize)
                .ToListAsync();
        }

   
        public async Task<ServiceResponse> UpdateUserAsync(User user)
        {
            if (user == null || user.Id <= 0)
                return new ServiceResponse(false, "Invalid user");

            try
            {
                var existingUser = await _appDbContext.Users.FindAsync(user.Id);
                if (existingUser == null)
                    return new ServiceResponse(false, "User not found");

                // Update allowed fields
                existingUser.Name = user.Name ?? existingUser.Name;
                existingUser.Email = user.Email ?? existingUser.Email;
                existingUser.PhoneNumber = user.PhoneNumber ?? existingUser.PhoneNumber;
                existingUser.Role = user.Role ?? existingUser.Role;
                existingUser.IsActive = user.IsActive;

                await _appDbContext.SaveChangesAsync();
                return new ServiceResponse(true, "User updated successfully");
            }
            catch (Exception ex)
            {
                return new ServiceResponse(false, $"Error updating user: {ex.Message}");
            }
        }

        public async Task<ServiceResponse> DeleteUserAsync(int userId)
        {
            if (userId <= 0)
                return new ServiceResponse(false, "Invalid user ID");

            try
            {
                var user = await _appDbContext.Users.FindAsync(userId);
                if (user == null)
                    return new ServiceResponse(false, "User not found");

                user.IsActive = false;
                await _appDbContext.SaveChangesAsync();
                return new ServiceResponse(true, "User deleted successfully");
            }
            catch (Exception ex)
            {
                return new ServiceResponse(false, $"Error deleting user: {ex.Message}");
            }
        }

        public async Task<int> GetTotalUsersCountAsync()
        {
            return await _appDbContext.Users.CountAsync();
        }


        public async Task<int> GetNewUsersThisWeekAsync()
        {
            var weekAgo = DateTime.UtcNow.AddDays(-7);
            return await _appDbContext.Users
                .Where(u => u.DateCreated >= weekAgo)
                .CountAsync();
        }
    }
}
