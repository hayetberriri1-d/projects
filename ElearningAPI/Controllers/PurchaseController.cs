using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using ElearningAPI.Models;
using ElearningAPI.Data;
using System.Security.Claims;

namespace ElearningAPI.Controllers
{
    [ApiController]
    [Route("api/purchase")]
    public class PurchaseController : ControllerBase
    {
        private readonly AppDbContext _context;

        public PurchaseController(AppDbContext context)
        {
            _context = context;
        }

        // ✅ CREATE PURCHASE (FIX 401)
        [HttpPost]
        [Authorize]
        public IActionResult CreatePurchase([FromBody] Purchase purchase)
        {
            var userIdClaim =
                User.FindFirst("id")?.Value ??
                User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (userIdClaim == null)
                return Unauthorized("Token invalide");

            purchase.UserId = int.Parse(userIdClaim);

            purchase.Status = "Pending";
            purchase.TransactionRef = Guid.NewGuid().ToString();
            purchase.CreatedAt = DateTime.UtcNow;

            _context.Purchases.Add(purchase);
            _context.SaveChanges();

            return Ok(purchase);
        }

        // ✅ GET USER PURCHASES
        [HttpGet("user/{userId}")]
        [Authorize]
        public IActionResult GetUserPurchases(int userId)
        {
            var data = _context.Purchases
                .Where(p => p.UserId == userId)
                .ToList();

            return Ok(data);
        }
    }
}