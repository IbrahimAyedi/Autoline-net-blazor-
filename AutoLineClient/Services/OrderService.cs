using AutoLineSharedLibrary.Models;
using AutoLineSharedLibrary.Responses;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http.Json;
using System.Threading.Tasks;

namespace AutoLineClient.Services
{
    public class OrderService : IOrderService
    {
        private readonly HttpClient _httpClient;
        private readonly IAuthService _authService;

        private const string OrderUrl = "api/orders";

        public OrderService(HttpClient httpClient, IAuthService authService)
        {
            _httpClient = httpClient;
            _authService = authService;
        }

        public async Task<ServiceResponse> PlaceOrder(OrderCreateDto orderDto)
        {
            await AttachTokenAsync();

            try
            {
                var response = await _httpClient.PostAsJsonAsync(OrderUrl, orderDto);
                var check = await ReadAndCheckResponse(response);

                if (!check.IsSuccess)
                    return new ServiceResponse(false, check.ErrorMessage);

                var content = await ReadContent(response);
                var apiResp = General.DeserializeObject<ServiceResponse>(content);

                return apiResp ?? new ServiceResponse(true, "Order placed successfully");
            }
            catch (Exception ex)
            {
                return new ServiceResponse(false, $"Error placing order: {ex.Message}");
            }
        }

        public async Task<List<OrderDto>> GetMyOrders()
        {
            await AttachTokenAsync();

            try
            {
                var response = await _httpClient.GetAsync($"{OrderUrl}/my");
                var check = await ReadAndCheckResponse(response);

                if (!check.IsSuccess)
                {
                    System.Diagnostics.Debug.WriteLine($"Failed to get user orders: {check.ErrorMessage}");
                    return new List<OrderDto>();
                }

                var content = await ReadContent(response);
                var orders = General.DeserializeJsonStringList<OrderDto>(content).ToList();

                return orders;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error getting user orders: {ex.Message}");
                return new List<OrderDto>();
            }
        }

        public async Task<OrderDto?> GetOrderById(int orderId)
        {
            await AttachTokenAsync();

            try
            {
                var response = await _httpClient.GetAsync($"{OrderUrl}/{orderId}");
                var check = await ReadAndCheckResponse(response);

                if (!check.IsSuccess)
                {
                    System.Diagnostics.Debug.WriteLine($"Failed to get order {orderId}: {check.ErrorMessage}");
                    return null;
                }

                var content = await ReadContent(response);
                return General.DeserializeObject<OrderDto>(content);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error getting order {orderId}: {ex.Message}");
                return null;
            }
        }

        public async Task<List<OrderDto>> AdminGetOrders(int page = 1, int pageSize = 50)
        {
            await AttachTokenAsync();

            try
            {
                var response = await _httpClient.GetAsync($"/api/admin/orders?page={page}&pageSize={pageSize}");
                var check = await ReadAndCheckResponse(response);

                if (!check.IsSuccess)
                {
                    System.Diagnostics.Debug.WriteLine($"Failed to get admin orders: {check.ErrorMessage}");
                    return new List<OrderDto>();
                }

                var content = await ReadContent(response);
                var orders = General.DeserializeJsonStringList<OrderDto>(content).ToList();

                return orders;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error getting admin orders: {ex.Message}");
                return new List<OrderDto>();
            }
        }

        public async Task<OrderDto?> AdminGetOrderById(int orderId)
        {
            await AttachTokenAsync();

            try
            {
                var response = await _httpClient.GetAsync($"/api/admin/orders/{orderId}");
                var check = await ReadAndCheckResponse(response);

                if (!check.IsSuccess)
                {
                    System.Diagnostics.Debug.WriteLine($"Failed to get order {orderId}: {check.ErrorMessage}");
                    return null;
                }

                var content = await ReadContent(response);
                return General.DeserializeObject<OrderDto>(content);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error getting order {orderId}: {ex.Message}");
                return null;
            }
        }

        public async Task<ServiceResponse> AdminConfirm(int orderId)
        {
            await AttachTokenAsync();

            try
            {
                var response = await _httpClient.PutAsync($"/api/admin/orders/{orderId}/confirm", null);
                var check = await ReadAndCheckResponse(response);

                if (!check.IsSuccess)
                    return new ServiceResponse(false, check.ErrorMessage);

                var content = await ReadContent(response);
                var apiResp = General.DeserializeObject<ServiceResponse>(content);

                return apiResp ?? new ServiceResponse(true, "Order confirmed");
            }
            catch (Exception ex)
            {
                return new ServiceResponse(false, $"Error confirming order: {ex.Message}");
            }
        }

        public async Task<ServiceResponse> AdminReject(int orderId)
        {
            await AttachTokenAsync();

            try
            {
                var response = await _httpClient.PutAsync($"/api/admin/orders/{orderId}/reject", null);
                var check = await ReadAndCheckResponse(response);

                if (!check.IsSuccess)
                    return new ServiceResponse(false, check.ErrorMessage);

                var content = await ReadContent(response);
                var apiResp = General.DeserializeObject<ServiceResponse>(content);

                return apiResp ?? new ServiceResponse(true, "Order rejected");
            }
            catch (Exception ex)
            {
                return new ServiceResponse(false, $"Error rejecting order: {ex.Message}");
            }
        }
        private async Task AttachTokenAsync()
        {
            var token = await _authService.GetTokenAsync();
            if (!string.IsNullOrWhiteSpace(token))
            {
                _httpClient.DefaultRequestHeaders.Authorization =
                    new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
            }
            else
            {
                _httpClient.DefaultRequestHeaders.Authorization = null;
            }
        }

        private static async Task<string> ReadContent(HttpResponseMessage response)
            => await response.Content.ReadAsStringAsync();

        private static async Task<(bool IsSuccess, string ErrorMessage)> ReadAndCheckResponse(HttpResponseMessage response)
        {
            if (response.IsSuccessStatusCode)
                return (true, string.Empty);

            string body = await response.Content.ReadAsStringAsync();
            var message = !string.IsNullOrWhiteSpace(body)
                ? $"Server error: {response.StatusCode} - {body}"
                : $"Server error: {response.StatusCode}";

            return (false, message);
        }
    }
}
