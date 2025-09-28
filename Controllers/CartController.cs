using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using P7_WebApi.Data;
using P7_WebApi.Middlewares;

namespace P7_WebApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class CartController : ControllerBase
    {
        private readonly SqlDbContext sqlDb; 
        public CartController(SqlDbContext context)
        {
            sqlDb = context;
        }

    
        [HttpPost("IncreaseQty")]
        public async Task<ActionResult> IncreaseQty(Guid productId)
        {
            try
            {
                Guid? userId = HttpContext.Items["UserId"] as Guid?;
                if (userId == null)
                    return Unauthorized(new { message = "User not found in context!" });

                var cart = await sqlDb.Carts
                    .Include(c => c.CartProducts)
                    .FirstOrDefaultAsync(c => c.UserId == userId);

                if (cart == null)
                    return NotFound(new { message = "Cart not found !" });

                var cartProduct = cart.CartProducts
                    .FirstOrDefault(cp => cp.ProductId == productId);

                if (cartProduct == null)
                    return NotFound(new { message = "Item not found in cart !" });

                cartProduct.Quantity++;
                cart.CartTotal += cartProduct.ProductPrice;

                await sqlDb.SaveChangesAsync();

                return Ok(new { message = "Quantity increased !", payload = cart });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = ex.Message });
            }
        }

    
        [HttpPost("DecreaseQty")]
        public async Task<ActionResult> DecreaseQty(Guid productId)
        {
            try
            {
                Guid? userId = HttpContext.Items["UserId"] as Guid?;
                if (userId == null)
                    return Unauthorized(new { message = "User not found in context!" });

                var cart = await sqlDb.Carts
                    .Include(c => c.CartProducts)
                    .FirstOrDefaultAsync(c => c.UserId == userId);

                if (cart == null)
                    return NotFound(new { message = "Cart not found !" });

                var cartProduct = cart.CartProducts
                    .FirstOrDefault(cp => cp.ProductId == productId);

                if (cartProduct == null)
                    return NotFound(new { message = "Item not found in cart !" });

                if (cartProduct.Quantity > 1)
                {
                    cartProduct.Quantity--;
                    cart.CartTotal -= cartProduct.ProductPrice;
                }
                else
                {
                    sqlDb.CartProducts.Remove(cartProduct);
                    cart.CartTotal -= cartProduct.ProductPrice;
                }

                await sqlDb.SaveChangesAsync();

                return Ok(new { message = "Quantity decreased !", payload = cart });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = ex.Message });
            }
        }

        [HttpPost("ClearCart")]
        public async Task<ActionResult> ClearCart()
        {
            try
            {
                Guid? userId = HttpContext.Items["UserId"] as Guid?;
                if (userId == null)
                    return Unauthorized(new { message = "User not found in context!" });

                var cart = await sqlDb.Carts
                    .Include(c => c.CartProducts)
                    .FirstOrDefaultAsync(c => c.UserId == userId);

                if (cart == null)
                    return NotFound(new { message = "Cart not found !" });

                sqlDb.CartProducts.RemoveRange(cart.CartProducts);
                cart.CartTotal = 0;

                await sqlDb.SaveChangesAsync();

                return Ok(new { message = "Cart cleared !", payload = cart });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = ex.Message });
            }
        }
    }
}
