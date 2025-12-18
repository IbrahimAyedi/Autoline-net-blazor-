using AutoLineSharedLibrary.Responses;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace AutoLineServer.Services
{
    public interface IPaymentService
    {
        Task<PaymentResponseDto> CreatePaymentAsync(CreatePaymentDto dto, int requesterUserId);
        Task<IEnumerable<PaymentResponseDto>> GetUserPaymentsAsync(int userId);
        Task<IEnumerable<PaymentResponseDto>> GetAllPaymentsAsync();
        Task<PaymentResponseDto> UpdatePaymentStatusAsync(int paymentId, UpdatePaymentStatusDto dto);
        Task<PaymentResponseDto?> GetByIdAsync(int id);
    }
}
