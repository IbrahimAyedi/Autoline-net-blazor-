using AutoLineServer.Services;
using AutoLineSharedLibrary.Responses;
using System.Linq;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace AutoLineServer.Controllers
{
    [Route("api/payments")]
    [ApiController]
    [Authorize]
    public class PaymentsController : ControllerBase
    {
        private readonly IPaymentService _paymentService;

        public PaymentsController(IPaymentService paymentService)
        {
            _paymentService = paymentService;
        }

        [HttpPost]
        [Authorize(Roles = "User")]
        public async Task<IActionResult> Create([FromBody] CreatePaymentDto dto)
        {
            try
            {
                if (dto == null) return BadRequest(new { message = "Données manquantes" });
                if (!ModelState.IsValid) return BadRequest(ModelState);

                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (!int.TryParse(userIdClaim, out var userId)) return Unauthorized(new { message = "Impossible de déterminer l'utilisateur" });

                var res = await _paymentService.CreatePaymentAsync(dto, userId);
                return CreatedAtAction(nameof(GetById), new { id = res.Id }, res);
            }
            catch (UnauthorizedAccessException) { return Forbid(); }
            catch (InvalidOperationException ex) { return BadRequest(new { message = ex.Message }); }
            catch (Exception ex) { return StatusCode(500, new { message = ex.Message }); }
        }

        [HttpGet("my")]
        [Authorize(Roles = "User")]
        public async Task<IActionResult> GetMine()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!int.TryParse(userIdClaim, out var userId)) return Unauthorized(new { message = "Impossible de déterminer l'utilisateur" });

            var res = await _paymentService.GetUserPaymentsAsync(userId);
            return Ok(res);
        }

        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> GetAll()
        {
            var res = await _paymentService.GetAllPaymentsAsync();
            return Ok(res);
        }

        [HttpPut("{id}/status")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> UpdateStatus(int id, [FromBody] UpdatePaymentStatusDto dto)
        {
            try
            {
                var res = await _paymentService.UpdatePaymentStatusAsync(id, dto);
                return Ok(res);
            }
            catch (KeyNotFoundException) { return NotFound(new { message = "Paiement introuvable" }); }
            catch (InvalidOperationException ex) { return BadRequest(new { message = ex.Message }); }
            catch (Exception ex) { return StatusCode(500, new { message = ex.Message }); }
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var res = await _paymentService.GetByIdAsync(id);
            if (res == null) return NotFound();

            // If user role, ensure ownership
            if (User.IsInRole("User"))
            {
                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (!int.TryParse(userIdClaim, out var userId)) return Unauthorized();
                // we need to check ownership via service repo mapping: simplest approach: compare via payments list
                var payments = await _paymentService.GetUserPaymentsAsync(userId);
                if (!payments.Any(p => p.Id == id)) return Forbid();
            }

            return Ok(res);
        }
    }
}
