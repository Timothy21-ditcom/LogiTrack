
using LogiTrack.Data;
using LogiTrack.Models;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Register the database context.
builder.Services.AddDbContext<LogiTrackContext>(options =>
    options.UseSqlite(
        builder.Configuration.GetConnectionString("LogiTrack")
    )
);

var app = builder.Build();

// Temporary development database testing.
using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider
        .GetRequiredService<LogiTrackContext>();

    // Apply database migrations.
    await context.Database.MigrateAsync();

    // Seed inventory if no records exist.
    if (!await context.InventoryItems.AnyAsync())
    {
        context.InventoryItems.AddRange(
            new InventoryItem
            {
                Name = "Pallet Jack",
                Quantity = 12,
                Location = "Warehouse A"
            },
            new InventoryItem
            {
                Name = "Forklift",
                Quantity = 5,
                Location = "Warehouse B"
            }
        );

        await context.SaveChangesAsync();
    }

    // Retrieve inventory records.
    Console.WriteLine("\n===== INVENTORY RECORDS =====");

    var inventoryItems = await context.InventoryItems
        .OrderBy(item => item.ItemId)
        .ToListAsync();

    foreach (var item in inventoryItems)
    {
        item.DisplayInfo();
    }

    // Create a sample order if one does not exist.
    if (!await context.Orders.AnyAsync())
    {
        var order = new Order
        {
            CustomerName = "Samir",
            DatePlaced = new DateTime(2025, 4, 5)
        };

        // Add two inventory items.
        order.AddItem(inventoryItems[0]);
        order.AddItem(inventoryItems[1]);

        Console.WriteLine("\n===== ORDER TEST =====");
        Console.WriteLine("After adding two items:");
        Console.WriteLine(order.GetOrderSummary());

        // Test duplicate prevention.
        order.AddItem(inventoryItems[0]);

        // Test removing an item.
        order.RemoveItem(inventoryItems[1].ItemId);

        Console.WriteLine("\nAfter removing one item:");
        Console.WriteLine(order.GetOrderSummary());

        // Add the second item again.
        order.AddItem(inventoryItems[1]);

        // Save the order.
        context.Orders.Add(order);
        await context.SaveChangesAsync();
    }

    // Retrieve saved orders and their inventory items.
    Console.WriteLine("\n===== SAVED ORDERS =====");

    var orders = await context.Orders
        .Include(order => order.Items)
        .ToListAsync();

    foreach (var order in orders)
    {
        Console.WriteLine(order.GetOrderSummary());
    }
}

// Simple application endpoint.
app.MapGet("/", () =>
    "LogiTrack Order Management System is running.");

app.Run();
