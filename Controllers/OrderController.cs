using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using P7_WebApi.Data;
using P7_WebApi.Middlewares;
using P7_WebApi.Models.DomainModels;
using P7_WebApi.Models.JunctionModels;
using P7_WebApi.Types;

namespace P7_WebApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class OrderController : ControllerBase
    {
        private readonly SqlDbContext sqlDb;

        public OrderController(SqlDbContext context)
        {
            sqlDb = context;
        }

        [HttpPost("CreateOrder")]
        public async Task<ActionResult> CreateOrder(Guid addressId, PaymentMode paymentMode)
        {
            try
            {
                Guid? userId = HttpContext.Items["UserId"] as Guid?;
                if (userId == null)
                {
                    return Unauthorized(new { message = "User not authenticated !" });
                }

                // Get user cart
                var cart = await sqlDb.Carts
                    .Include(c => c.CartProducts)
                    .FirstOrDefaultAsync(c => c.UserId == userId);

                if (cart == null || !cart.CartProducts.Any())
                {
                    return BadRequest(new { message = "Cart is empty or not found!" });
                }

                // Generate new OrderId before initializer
                var newOrderId = Guid.NewGuid();

                // Create order with products
                var order = new Order
                {
                    OrderId = newOrderId,
                    UserId = userId.Value,
                    AddressId = addressId,
                    TotalPrice = cart.CartTotal,
                    PaymentMode = paymentMode,
                    PaymentStatus = PaymentStatus.pending,
                    OrderStatus = OrderStatus.Pending,
                    DateCreated = DateTime.UtcNow,
                    ShippingDate = DateTime.UtcNow.AddDays(7),
                    OrderProducts = cart.CartProducts.Select(cp => new OrderProduct
                    {
                        OrderId = newOrderId,
                        ProductId = cp.ProductId,
                        Quantity = cp.Quantity,
                        ProductPrice = cp.ProductPrice
                    }).ToList()
                };

                await sqlDb.Orders.AddAsync(order);

                // Clear cart after placing order
                sqlDb.CartProducts.RemoveRange(cart.CartProducts);
                cart.CartTotal = 0;

                await sqlDb.SaveChangesAsync();

                return Ok(new { message = "Order created successfully!", payload = order });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = ex.Message });
            }
        }

       
        [HttpGet("GetMyOrders")]
        public async Task<ActionResult> GetMyOrders()
        {
            try
            {
                Guid? userId = HttpContext.Items["UserId"] as Guid?;
                if (userId == null)
                {
                    return Unauthorized(new { message = "User not authenticated !" });
                }

                var orders = await sqlDb.Orders
                    .Include(o => o.OrderProducts)
                    .ThenInclude(op => op.Product)
                    .Where(o => o.UserId == userId)
                    .ToListAsync();

                return Ok(new { message = $"{orders.Count} orders found!", payload = orders });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = ex.Message });
            }
        }

    
        [HttpGet("GetOrderById")]
        public async Task<ActionResult> GetOrderById(Guid orderId)
        {
            try
            {
                var order = await sqlDb.Orders
                    .Include(o => o.OrderProducts)
                    .ThenInclude(op => op.Product)
                    .FirstOrDefaultAsync(o => o.OrderId == orderId);

                if (order == null)
                    return NotFound(new { message = "Order not found!" });

                return Ok(new { message = "Order found!", payload = order });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = ex.Message });
            }
        }
    }
}
