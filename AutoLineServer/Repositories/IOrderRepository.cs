using AutoLineSharedLibrary.Models;
using AutoLineSharedLibrary.Responses;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace AutoLineServer.Repositories
{
    public interface IOrderRepository
    {
       
        Task<ServiceResponse> CreateOrderAsync(Order order);

       
        Task<List<Order>> GetOrdersByUserAsync(int userId);

    
        Task<List<Order>> GetAllOrdersAsync(int page = 1, int pageSize = 50);

        
        Task<Order?> GetOrderByIdAsync(int orderId);

        Task<ServiceResponse> ConfirmOrderAsync(int orderId);

  
        Task<ServiceResponse> RejectOrderAsync(int orderId);

 
        Task<int> GetTotalOrdersCountAsync();

        Task<int> GetNewOrdersThisWeekAsync();

     
        Task<List<Order>> GetPendingOrdersAsync(int take = 10);
    }
}
