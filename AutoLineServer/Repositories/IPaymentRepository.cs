using AutoLineSharedLibrary.Models;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace AutoLineServer.Repositories
{
    public interface IPaymentRepository
    {
        Task<Payment?> GetByIdAsync(int id);
        Task<Payment?> GetByOrderIdAsync(int orderId);
        Task<List<Payment>> GetAllAsync();
        Task<List<Payment>> GetByUserIdAsync(int userId);
        Task AddAsync(Payment payment);
        void Update(Payment payment);
        void Remove(Payment payment);
        Task SaveChangesAsync();
    }
}
