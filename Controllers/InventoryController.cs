
using LogiTrack.Data;
using LogiTrack.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace LogiTrack.Controllers;

[ApiController]
[Route("api/inventory")]
[Authorize]
public class InventoryController : ControllerBase
{
    private readonly LogiTrackContext _context;
    private readonly IMemoryCache _cache;

    private const string InventoryCacheKey = "InventoryList";

    public InventoryController(
        LogiTrackContext context,
        IMemoryCache cache)
    {
        _context = context;
        _cache = cache;
    }

    // GET: api/inventory
    // Any authenticated user can view inventory.
    // Inventory data is cached for 30 seconds.
    [HttpGet]
    public async Task<ActionResult<IEnumerable<InventoryItem>>> GetInventory()
    {
        if (_cache.TryGetValue(
            InventoryCacheKey,
            out List<InventoryItem>? cachedItems))
        {
            return Ok(cachedItems);
        }

        var items = await _context.InventoryItems
            .AsNoTracking()
            .ToListAsync();

        var cacheOptions = new MemoryCacheEntryOptions()
            .SetAbsoluteExpiration(TimeSpan.FromSeconds(30));

        _cache.Set(InventoryCacheKey, items, cacheOptions);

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

        // Remove cached inventory so the next GET fetches fresh data.
        _cache.Remove(InventoryCacheKey);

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

        // Remove cached inventory so the next GET fetches fresh data.
        _cache.Remove(InventoryCacheKey);

        return NoContent();
    }
}
