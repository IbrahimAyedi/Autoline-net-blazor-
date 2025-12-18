using AutoLineSharedLibrary.Models;
using AutoLineSharedLibrary.Responses;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace AutoLineClient.Services
{
    public interface IOrderService
    {
       
        Task<ServiceResponse> PlaceOrder(OrderCreateDto orderDto);

      
        Task<List<OrderDto>> GetMyOrders();

        
        Task<OrderDto?> GetOrderById(int orderId);

       
        Task<List<OrderDto>> AdminGetOrders(int page = 1, int pageSize = 50);

        
        Task<OrderDto?> AdminGetOrderById(int orderId);

      
        Task<ServiceResponse> AdminConfirm(int orderId);

     
        Task<ServiceResponse> AdminReject(int orderId);
    }
}
