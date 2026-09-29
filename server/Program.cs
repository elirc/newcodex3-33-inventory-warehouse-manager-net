var builder = WebApplication.CreateBuilder(args);
builder.Services.AddCors(options => options.AddDefaultPolicy(policy => policy.AllowAnyHeader().AllowAnyMethod().AllowAnyOrigin()));
var app = builder.Build();
app.UseCors();

var products = new[]
{
    new Product("prod-1", "SKU-100", "Keyboard", 20),
    new Product("prod-2", "SKU-200", "Monitor", 8)
};
var movements = new List<StockMovement>
{
    new("prod-1", "loc-a", 50, MovementType.Receive, "po-1"),
    new("prod-1", "loc-a", -12, MovementType.Ship, "ord-1"),
    new("prod-2", "loc-b", 6, MovementType.Receive, "po-2")
};

app.MapGet("/api/stock", () =>
    Results.Ok(products.Select(product =>
    {
        var onHand = movements.Where(item => item.ProductId == product.Id).Sum(item => item.Quantity);
        return new StockView(product.Id, product.Sku, product.Name, onHand, product.ReorderPoint, onHand <= product.ReorderPoint);
    })));

app.MapPost("/api/movements", (CreateMovement input) =>
{
    var movement = new StockMovement(input.ProductId, input.LocationId, input.Quantity, input.Type, input.Reference);
    movements.Add(movement);
    return Results.Created("/api/movements", movement);
});

app.MapPost("/api/transfers", (TransferStock input) =>
{
    var onHand = movements.Where(item => item.ProductId == input.ProductId && item.LocationId == input.FromLocationId).Sum(item => item.Quantity);
    if (onHand < input.Quantity) return Results.Conflict("Insufficient stock at source location.");
    var reference = $"transfer-{Guid.NewGuid():N}";
    movements.Add(new(input.ProductId, input.FromLocationId, -input.Quantity, MovementType.TransferOut, reference));
    movements.Add(new(input.ProductId, input.ToLocationId, input.Quantity, MovementType.TransferIn, reference));
    return Results.Created("/api/transfers", new { reference });
});

app.Run();

record Product(string Id, string Sku, string Name, int ReorderPoint);
record StockMovement(string ProductId, string LocationId, int Quantity, MovementType Type, string Reference);
record StockView(string ProductId, string Sku, string Name, int OnHand, int ReorderPoint, bool LowStock);
record CreateMovement(string ProductId, string LocationId, int Quantity, MovementType Type, string Reference);
record TransferStock(string ProductId, string FromLocationId, string ToLocationId, int Quantity);
enum MovementType { Receive, Ship, TransferOut, TransferIn, Adjust }
