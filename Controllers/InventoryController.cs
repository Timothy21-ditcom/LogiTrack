using LogiTrack.Data;
using LogiTrack.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LogiTrack.Controllers;

[ApiController]
[Route("api/inventory")]
public class InventoryController : ControllerBase
{
    private readonly LogiTrackContext _context;

    public InventoryController(LogiTrackContext context)
    {
        _context = context;
    }

    // GET: api/inventory
    [HttpGet]
    public async Task<ActionResult<IEnumerable<InventoryItem>>> GetInventory()
    {
        var items = await _context.InventoryItems
            .AsNoTracking()
            .ToListAsync();

        return Ok(items);
    }

    // POST: api/inventory
    [HttpPost]
    public async Task<ActionResult<InventoryItem>> CreateInventoryItem(
        InventoryItem item)
    {
        // Let the database generate the new ID.
        item.ItemId = 0;

        _context.InventoryItems.Add(item);
        await _context.SaveChangesAsync();

        return Created("/api/inventory", item);
    }

    // DELETE: api/inventory/{id}
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> DeleteInventoryItem(int id)
    {
        var item = await _context.InventoryItems
            .FindAsync(id);

        if (item == null)
        {
            return NotFound(new
            {
                message = $"Inventory item with ID {id} was not found."
            });
        }

        // Do not delete an item that is already linked to an order.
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
