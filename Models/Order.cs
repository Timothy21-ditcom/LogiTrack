
using System.ComponentModel.DataAnnotations;
using System.Globalization;

namespace LogiTrack.Models;

public class Order
{
    [Key]
    public int OrderId { get; set; }

    [Required]
    [MaxLength(150)]
    public string CustomerName { get; set; } = string.Empty;

    public DateTime DatePlaced { get; set; } = DateTime.Now;

    // Collection of inventory items associated with this order.
    public List<InventoryItem> Items { get; set; } = new();

    // Add an inventory item to the order.
    public void AddItem(InventoryItem item)
    {
        ArgumentNullException.ThrowIfNull(item);

        bool alreadyExists = Items.Any(existing =>
            item.ItemId != 0
                ? existing.ItemId == item.ItemId
                : ReferenceEquals(existing, item));

        if (!alreadyExists)
        {
            Items.Add(item);
        }
    }

    // Remove an inventory item using its ID.
    public void RemoveItem(int itemId)
    {
        InventoryItem? item = Items.FirstOrDefault(
            x => x.ItemId == itemId
        );

        if (item != null)
        {
            Items.Remove(item);
        }
    }

    // Generate an order summary.
    public string GetOrderSummary()
    {
        return string.Format(
            CultureInfo.InvariantCulture,
            "Order #{0} for {1} | Items: {2} | Placed: {3}",
            OrderId,
            CustomerName,
            Items.Count,
            DatePlaced.ToString("M/d/yyyy", CultureInfo.InvariantCulture)
        );
    }
}
