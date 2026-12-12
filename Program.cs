using LogiTrack.Data;
using LogiTrack.Models;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Register API controllers.
builder.Services.AddControllers();

// Register OpenAPI document generation.
builder.Services.AddOpenApi();

// Register the database context.
builder.Services.AddDbContext<LogiTrackContext>(options =>
    options.UseSqlite(
        builder.Configuration.GetConnectionString("LogiTrack")
    )
);

var app = builder.Build();

// Apply database migrations and seed initial inventory.
using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider
        .GetRequiredService<LogiTrackContext>();

    await context.Database.MigrateAsync();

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
}

// Configure HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

// Root endpoint.
app.MapGet("/", () =>
    "LogiTrack Order Management System is running.");

// Map controller endpoints.
app.MapControllers();

app.Run();
