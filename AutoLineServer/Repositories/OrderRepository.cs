using AutoLineServer.Data;
using AutoLineSharedLibrary.Models;
using AutoLineSharedLibrary.Responses;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace AutoLineServer.Repositories
{
    
    public class OrderRepository : IOrderRepository
    {
        private readonly AppDbContext _appDbContext;

        public OrderRepository(AppDbContext appDbContext)
        {
            _appDbContext = appDbContext ?? throw new ArgumentNullException(nameof(appDbContext));
        }

        
        public async Task<ServiceResponse> CreateOrderAsync(Order order)
        {
            try
            {
                if (order == null)
                    return new ServiceResponse(false, "Order cannot be null");

                if (order.ProductId <= 0)
                    return new ServiceResponse(false, "Invalid product ID");

                if (order.UserId <= 0)
                    return new ServiceResponse(false, "Invalid user ID");

                if (string.IsNullOrWhiteSpace(order.CustomerName))
                    return new ServiceResponse(false, "Customer name is required");

                // Verify product exists
                var product = await _appDbContext.Products.FindAsync(order.ProductId);
                if (product == null)
                    return new ServiceResponse(false, "Product not found");

                // Verify product has available quantity
                if (product.Quantity <= 0)
                    return new ServiceResponse(false, "Product is out of stock");

                // Verify user exists
                var user = await _appDbContext.Users.FindAsync(order.UserId);
                if (user == null)
                    return new ServiceResponse(false, "User not found");

                // Set initial status and timestamps
                order.Status = OrderStatus.Pending.ToString();
                order.DateCreated = DateTime.UtcNow;
                order.DateUpdated = null;

                _appDbContext.Orders.Add(order);
                await _appDbContext.SaveChangesAsync();

                return new ServiceResponse(true, $"Order created successfully. Order ID: {order.Id}");
            }
            catch (DbUpdateException dbEx)
            {
                var innerException = dbEx.InnerException?.Message ?? dbEx.Message;
                return new ServiceResponse(false, $"Database error: {innerException}");
            }
            catch (Exception ex)
            {
                return new ServiceResponse(false, $"Error creating order: {ex.Message}");
            }
        }

        public async Task<List<Order>> GetOrdersByUserAsync(int userId)
        {
            try
            {
                return await _appDbContext.Orders
                    .Where(o => o.UserId == userId)
                    .Include(o => o.Product)
                    .Include(o => o.User)
                    .OrderByDescending(o => o.DateCreated)
                    .ToListAsync();
            }
            catch
            {
                return new List<Order>();
            }
        }

        public async Task<List<Order>> GetAllOrdersAsync(int page = 1, int pageSize = 50)
        {
            try
            {
                if (page < 1) page = 1;
                if (pageSize < 1) pageSize = 50;
                if (pageSize > 500) pageSize = 500;

                var skip = (page - 1) * pageSize;

                return await _appDbContext.Orders
                    .Include(o => o.Product)
                    .Include(o => o.User)
                    .OrderByDescending(o => o.DateCreated)
                    .Skip(skip)
                    .Take(pageSize)
                    .ToListAsync();
            }
            catch
            {
                return new List<Order>();
            }
        }

       
        public async Task<Order?> GetOrderByIdAsync(int orderId)
        {
            try
            {
                return await _appDbContext.Orders
                    .Include(o => o.Product)
                    .Include(o => o.User)
                    .FirstOrDefaultAsync(o => o.Id == orderId);
            }
            catch
            {
                return null;
            }
        }

        public async Task<ServiceResponse> ConfirmOrderAsync(int orderId)
        {
            using (var transaction = await _appDbContext.Database.BeginTransactionAsync())
            {
                try
                {
                    if (orderId <= 0)
                    {
                        await transaction.RollbackAsync();
                        return new ServiceResponse(false, "Invalid order ID");
                    }

                    // Retrieve order
                    var order = await _appDbContext.Orders
                        .Include(o => o.Product)
                        .FirstOrDefaultAsync(o => o.Id == orderId);

                    if (order == null)
                    {
                        await transaction.RollbackAsync();
                        return new ServiceResponse(false, "Order not found");
                    }

                    // Verify order status is Pending
                    if (order.Status != OrderStatus.Pending.ToString())
                    {
                        await transaction.RollbackAsync();
                        return new ServiceResponse(false, $"Cannot confirm order with status: {order.Status}");
                    }

                    // Verify product exists and has quantity
                    var product = order.Product;
                    if (product == null)
                    {
                        await transaction.RollbackAsync();
                        return new ServiceResponse(false, "Product not found");
                    }

                    if (product.Quantity <= 0)
                    {
                        await transaction.RollbackAsync();
                        return new ServiceResponse(false, "Insufficient stock to confirm order");
                    }

                    // Reduce quantity
                    product.Quantity -= 1;

                    // Update order status
                    order.Status = OrderStatus.Confirmed.ToString();
                    order.DateUpdated = DateTime.UtcNow;

                    await _appDbContext.SaveChangesAsync();
                    await transaction.CommitAsync();

                    return new ServiceResponse(true, "Order confirmed and stock reduced");
                }
                catch (Exception ex)
                {
                    await transaction.RollbackAsync();
                    return new ServiceResponse(false, $"Error confirming order: {ex.Message}");
                }
            }
        }

    
        public async Task<ServiceResponse> RejectOrderAsync(int orderId)
        {
            try
            {
                if (orderId <= 0)
                    return new ServiceResponse(false, "Invalid order ID");

                var order = await _appDbContext.Orders.FindAsync(orderId);
                if (order == null)
                    return new ServiceResponse(false, "Order not found");

                // Only allow rejecting Pending orders
                if (order.Status != OrderStatus.Pending.ToString())
                    return new ServiceResponse(false, $"Cannot reject order with status: {order.Status}");

                order.Status = OrderStatus.Rejected.ToString();
                order.DateUpdated = DateTime.UtcNow;

                await _appDbContext.SaveChangesAsync();

                return new ServiceResponse(true, "Order rejected successfully");
            }
            catch (DbUpdateException dbEx)
            {
                var innerException = dbEx.InnerException?.Message ?? dbEx.Message;
                return new ServiceResponse(false, $"Database error: {innerException}");
            }
            catch (Exception ex)
            {
                return new ServiceResponse(false, $"Error rejecting order: {ex.Message}");
            }
        }

    
        public async Task<int> GetTotalOrdersCountAsync()
        {
            try
            {
                return await _appDbContext.Orders.CountAsync();
            }
            catch
            {
                return 0;
            }
        }

        public async Task<int> GetNewOrdersThisWeekAsync()
        {
            try
            {
                var weekAgo = DateTime.UtcNow.AddDays(-7);
                return await _appDbContext.Orders
                    .Where(o => o.DateCreated >= weekAgo)
                    .CountAsync();
            }
            catch
            {
                return 0;
            }
        }

      
        public async Task<List<Order>> GetPendingOrdersAsync(int take = 10)
        {
            try
            {
                return await _appDbContext.Orders
                    .Include(o => o.Product)
                    .Include(o => o.User)
                    .Where(o => o.Status == OrderStatus.Pending.ToString())
                    .OrderByDescending(o => o.DateCreated)
                    .Take(take <= 0 ? 10 : take)
                    .ToListAsync();
            }
            catch
            {
                return new List<Order>();
            }
        }
    }
}
