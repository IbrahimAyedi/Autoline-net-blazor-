using AutoLineServer.Data;
using AutoLineSharedLibrary.Models;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace AutoLineServer.Repositories
{
    public class PaymentRepository : IPaymentRepository
    {
        private readonly AppDbContext _db;
        public PaymentRepository(AppDbContext db) => _db = db;

        public async Task AddAsync(Payment payment) => await _db.Payments.AddAsync(payment);

        public async Task<List<Payment>> GetAllAsync() => await _db.Payments.Include(p => p.Order).ToListAsync();

        public async Task<Payment?> GetByIdAsync(int id) => await _db.Payments.Include(p => p.Order).FirstOrDefaultAsync(p => p.Id == id);

        public async Task<Payment?> GetByOrderIdAsync(int orderId) => await _db.Payments.FirstOrDefaultAsync(p => p.OrderId == orderId);

        public async Task<List<Payment>> GetByUserIdAsync(int userId) => await _db.Payments.Include(p => p.Order).Where(p => p.Order != null && p.Order.UserId == userId).ToListAsync();

        public void Remove(Payment payment) => _db.Payments.Remove(payment);

        public void Update(Payment payment) => _db.Payments.Update(payment);

        public Task SaveChangesAsync() => _db.SaveChangesAsync();
    }
}
