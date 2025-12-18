using AutoLineServer.Repositories;
using AutoLineSharedLibrary.Models;
using AutoLineSharedLibrary.Responses;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AutoLineServer.Data;

namespace AutoLineServer.Services
{
    public class PaymentService : IPaymentService
    {
        private readonly IPaymentRepository _paymentRepo;
        private readonly IOrderRepository _orderRepo;
        private readonly AppDbContext _db;

        public PaymentService(IPaymentRepository paymentRepo, IOrderRepository orderRepo, AppDbContext db)
        {
            _paymentRepo = paymentRepo;
            _orderRepo = orderRepo;
            _db = db;
        }

        public async Task<PaymentResponseDto> CreatePaymentAsync(CreatePaymentDto dto, int requesterUserId)
        {
            if (dto == null) throw new ArgumentNullException(nameof(dto));

            var order = await _orderRepo.GetOrderByIdAsync(dto.OrderId);
            if (order == null) throw new InvalidOperationException("Commande introuvable.");

            if (order.UserId != requesterUserId) throw new UnauthorizedAccessException("Vous n'êtes pas propriétaire de la commande.");

            if (order.Status != OrderStatus.Confirmed.ToString()) throw new InvalidOperationException("Le paiement ne peut être créé que pour une commande confirmée.");

            var existing = await _paymentRepo.GetByOrderIdAsync(dto.OrderId);
            if (existing != null) throw new InvalidOperationException("Un paiement existe déjà pour cette commande.");

            var payment = new Payment
            {
                OrderId = dto.OrderId,
                Amount = dto.Amount,
                PaymentMethod = dto.PaymentMethod,
                PaymentStatus = PaymentStatus.Pending,
                CreatedAt = DateTime.UtcNow
            };

            using (var tx = await _db.Database.BeginTransactionAsync())
            {
                try
                {
                    await _paymentRepo.AddAsync(payment);
                    await _paymentRepo.SaveChangesAsync();

                    // commit
                    await tx.CommitAsync();

                    return Map(payment);
                }
                catch
                {
                    await tx.RollbackAsync();
                    throw;
                }
            }
        }

        public async Task<IEnumerable<PaymentResponseDto>> GetUserPaymentsAsync(int userId)
        {
            var list = await _paymentRepo.GetByUserIdAsync(userId);
            return list.Select(Map);
        }

        public async Task<IEnumerable<PaymentResponseDto>> GetAllPaymentsAsync()
        {
            var list = await _paymentRepo.GetAllAsync();
            return list.Select(Map);
        }

        public async Task<PaymentResponseDto> UpdatePaymentStatusAsync(int paymentId, UpdatePaymentStatusDto dto)
        {
            var payment = await _paymentRepo.GetByIdAsync(paymentId) ?? throw new KeyNotFoundException("Paiement introuvable.");

            using (var tx = await _db.Database.BeginTransactionAsync())
            {
                try
                {
                    payment.PaymentStatus = dto.NewStatus;
                    _paymentRepo.Update(payment);
                    await _paymentRepo.SaveChangesAsync();

                    if (dto.NewStatus == PaymentStatus.Paid)
                    {
                        var order = await _orderRepo.GetOrderByIdAsync(payment.OrderId) ?? throw new InvalidOperationException("Commande liée introuvable.");
                        order.Status = OrderStatus.Completed.ToString();
                        order.DateUpdated = DateTime.UtcNow;
                      
                        var dbOrder = await _db.Orders.FindAsync(order.Id);
                        if (dbOrder != null)
                        {
                            dbOrder.Status = OrderStatus.Completed.ToString();
                            dbOrder.DateUpdated = DateTime.UtcNow;
                            await _db.SaveChangesAsync();
                        }
                    }

                    if (dto.NewStatus == PaymentStatus.Refunded)
                    {
                        // Business decision: set order back to Confirmed
                        var dbOrder = await _db.Orders.FindAsync(payment.OrderId);
                        if (dbOrder != null)
                        {
                            dbOrder.Status = OrderStatus.Confirmed.ToString();
                            dbOrder.DateUpdated = DateTime.UtcNow;
                            await _db.SaveChangesAsync();
                        }
                    }

                    await tx.CommitAsync();
                    return Map(payment);
                }
                catch
                {
                    await tx.RollbackAsync();
                    throw;
                }
            }
        }

        public async Task<PaymentResponseDto?> GetByIdAsync(int id)
        {
            var p = await _paymentRepo.GetByIdAsync(id);
            return p == null ? null : Map(p);
        }

        private PaymentResponseDto Map(Payment p) => new PaymentResponseDto
        {
            Id = p.Id,
            OrderId = p.OrderId,
            Amount = p.Amount,
            PaymentMethod = p.PaymentMethod.ToString(),
            PaymentStatus = p.PaymentStatus.ToString(),
            TransactionReference = p.TransactionReference,
            CreatedAt = p.CreatedAt
        };
    }
}
