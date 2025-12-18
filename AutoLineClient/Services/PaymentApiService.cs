using AutoLineSharedLibrary.Responses;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;

namespace AutoLineClient.Services
{
    public class PaymentApiService
    {
        private readonly HttpClient _http;
        private readonly IAuthService _authService;
        private const string PaymentsUrl = "api/payments";

        public PaymentApiService(HttpClient http, IAuthService authService)
        {
            _http = http;
            _authService = authService;
        }

        private async Task AttachTokenAsync()
        {
            var token = await _authService.GetTokenAsync();
            if (!string.IsNullOrWhiteSpace(token))
                _http.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
            else
                _http.DefaultRequestHeaders.Authorization = null;
        }

        public async Task<PaymentResponseDto?> CreatePayment(CreatePaymentDto dto)
        {
            await AttachTokenAsync();
            var content = General.GenerateStringContent(dto);
            var resp = await _http.PostAsync(PaymentsUrl, content);
            if (!resp.IsSuccessStatusCode) return null;
            var body = await resp.Content.ReadAsStringAsync();
            return General.DeserializeObject<PaymentResponseDto>(body);
        }

        public async Task<List<PaymentResponseDto>> GetMyPayments()
        {
            await AttachTokenAsync();
            var resp = await _http.GetAsync($"{PaymentsUrl}/my");
            if (!resp.IsSuccessStatusCode) return new List<PaymentResponseDto>();
            var body = await resp.Content.ReadAsStringAsync();
            return General.DeserializeJsonStringList<PaymentResponseDto>(body).ToList();
        }

        public async Task<List<PaymentResponseDto>> GetAllPayments()
        {
            await AttachTokenAsync();
            var resp = await _http.GetAsync(PaymentsUrl);
            if (!resp.IsSuccessStatusCode) return new List<PaymentResponseDto>();
            var body = await resp.Content.ReadAsStringAsync();
            return General.DeserializeJsonStringList<PaymentResponseDto>(body).ToList();
        }

        public async Task<PaymentResponseDto?> UpdatePaymentStatus(int paymentId, UpdatePaymentStatusDto dto)
        {
            await AttachTokenAsync();
            var content = General.GenerateStringContent(dto);
            var resp = await _http.PutAsync($"{PaymentsUrl}/{paymentId}/status", content);
            if (!resp.IsSuccessStatusCode) return null;
            var body = await resp.Content.ReadAsStringAsync();
            return General.DeserializeObject<PaymentResponseDto>(body);
        }
    }
}
