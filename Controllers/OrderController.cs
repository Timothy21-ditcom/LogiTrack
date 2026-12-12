
using LogiTrack.Data;
using LogiTrack.DTOs;
using LogiTrack.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LogiTrack.Controllers;

[ApiController]
[Route("api/orders")]
[Authorize]
public class OrderController : ControllerBase
{
    private readonly LogiTrackContext _context;

    public OrderController(LogiTrackContext context)
    {
        _context = context;
    }

    // GET: api/orders
    // Retrieve orders using a database projection.
    [HttpGet]
    public async Task<ActionResult<IEnumerable<OrderResponse>>> GetOrders()
    {
        var orders = await _context.Orders
            .AsNoTracking()
            .Select(order => new OrderResponse
            {
                OrderId = order.OrderId,
                CustomerName = order.CustomerName,
                DatePlaced = order.DatePlaced,

                Items = order.Items.Select(item =>
                    new OrderItemResponse
                    {
                        ItemId = item.ItemId,
                        Name = item.Name,
                        Quantity = item.Quantity,
                        Location = item.Location
                    }).ToList()
            })
            .ToListAsync();

        return Ok(orders);
    }

    // GET: api/orders/{id}
    // Retrieve one order using a database projection.
    [HttpGet("{id:int}")]
    public async Task<ActionResult<OrderResponse>> GetOrderById(int id)
    {
        var order = await _context.Orders
            .AsNoTracking()
            .Where(order => order.OrderId == id)
            .Select(order => new OrderResponse
            {
                OrderId = order.OrderId,
                CustomerName = order.CustomerName,
                DatePlaced = order.DatePlaced,

                Items = order.Items.Select(item =>
                    new OrderItemResponse
                    {
                        ItemId = item.ItemId,
                        Name = item.Name,
                        Quantity = item.Quantity,
                        Location = item.Location
                    }).ToList()
            })
            .FirstOrDefaultAsync();

        if (order == null)
        {
            return NotFound(new
            {
                message = $"Order with ID {id} was not found."
            });
        }

        return Ok(order);
    }

    // POST: api/orders
    // Any authenticated user can create an order.
    [HttpPost]
    public async Task<ActionResult<Order>> CreateOrder(
        CreateOrderRequest request)
    {
        if (request.ItemIds == null || request.ItemIds.Count == 0)
        {
            return BadRequest(new
            {
                message = "An order must contain at least one inventory item."
            });
        }

        var distinctIds = request.ItemIds.Distinct().ToList();

        if (distinctIds.Count != request.ItemIds.Count)
        {
            return BadRequest(new
            {
                message = "Duplicate inventory item IDs are not allowed."
            });
        }

        var items = await _context.InventoryItems
           .Where(item => distinctIds.Contains(item.ItemId))
           .ToListAsync();

        if (items.Count != distinctIds.Count)
        {
            var foundIds = items.Select(item => item.ItemId).ToList();
            var missingIds = distinctIds.Except(foundIds).ToList();

            return BadRequest(new
            {
                message = "One or more inventory items do not exist.",
                missingItemIds = missingIds
            });
        }

        var order = new Order
        {
            CustomerName = request.CustomerName,
            DatePlaced = DateTime.Now,
            Items = items
        };

        _context.Orders.Add(order);
        await _context.SaveChangesAsync();

        return CreatedAtAction(
            nameof(GetOrderById),
            new { id = order.OrderId },
            order
        );
    }

    // DELETE: api/orders/{id}
    // Only Managers can delete orders.
    [Authorize(Roles = "Manager")]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> DeleteOrder(int id)
    {
        var order = await _context.Orders
            .Include(order => order.Items)
            .FirstOrDefaultAsync(order => order.OrderId == id);

        if (order == null)
        {
            return NotFound(new
            {
                message = $"Order with ID {id} was not found."
            });
        }

        _context.Orders.Remove(order);
        await _context.SaveChangesAsync();

        return NoContent();
    }
}
