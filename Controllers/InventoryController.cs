using LogiTrack.Data;
using LogiTrack.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LogiTrack.Controllers;

[ApiController]
[Route("api/inventory")]
[Authorize]
public class InventoryController : ControllerBase
{
    private readonly LogiTrackContext _context;

    public InventoryController(LogiTrackContext context)
    {
        _context = context;
    }

    // GET: api/inventory
    // Any authenticated user can view inventory.
    [HttpGet]
    public async Task<ActionResult<IEnumerable<InventoryItem>>> GetInventory()
    {
        var items = await _context.InventoryItems
            .AsNoTracking()
            .ToListAsync();

        return Ok(items);
    }

    // POST: api/inventory
    // Only Managers can add inventory.
    [Authorize(Roles = "Manager")]
    [HttpPost]
    public async Task<ActionResult<InventoryItem>> CreateInventoryItem(
        InventoryItem item)
    {
        item.ItemId = 0;

        _context.InventoryItems.Add(item);
        await _context.SaveChangesAsync();

        return Created("/api/inventory", item);
    }

    // DELETE: api/inventory/{id}
    // Only Managers can delete inventory.
    [Authorize(Roles = "Manager")]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> DeleteInventoryItem(int id)
    {
        var item = await _context.InventoryItems.FindAsync(id);

        if (item == null)
        {
            return NotFound(new
            {
                message = $"Inventory item with ID {id} was not found."
            });
        }

        bool isUsedInOrder = await _context.Orders
            .AnyAsync(order =>
                order.Items.Any(existing => existing.ItemId == id));

        if (isUsedInOrder)
        {
            return Conflict(new
            {
                message = "This inventory item is linked to an order and cannot be deleted."
            });
        }

        _context.InventoryItems.Remove(item);
        await _context.SaveChangesAsync();

        return NoContent();
    }
}
