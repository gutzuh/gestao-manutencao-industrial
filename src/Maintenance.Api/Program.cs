using Maintenance.Api;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Http.HttpResults;

var builder = WebApplication.CreateBuilder(args);
var connectionString = builder.Configuration.GetConnectionString("Maintenance")
    ?? "Host=localhost;Port=5440;Database=maintenance;Username=maintenance;Password=maintenance_dev";
builder.Services.AddDbContext<MaintenanceDbContext>(options => options.UseNpgsql(connectionString));
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();
app.UseDefaultFiles();
app.UseStaticFiles();
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<MaintenanceDbContext>();
    var retries = 0;
    while (true)
    {
        try { await DemoData.InitializeAsync(db); break; }
        catch when (++retries < 15) { await Task.Delay(TimeSpan.FromSeconds(2)); }
    }
}

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));

app.MapGet("/api/assets", async (MaintenanceDbContext db) =>
    Results.Ok(await db.Assets.AsNoTracking().OrderBy(asset => asset.Code).ToListAsync()));

app.MapPost("/api/assets", async (CreateAssetRequest request, MaintenanceDbContext db) =>
{
    if (string.IsNullOrWhiteSpace(request.Code) || string.IsNullOrWhiteSpace(request.Name) || string.IsNullOrWhiteSpace(request.Location))
        return Results.BadRequest(new { error = "Code, name and location are required." });
    if (!IsOneOf(request.Criticality, "Low", "Medium", "High"))
        return Results.BadRequest(new { error = "Criticality must be Low, Medium or High." });
    var asset = new Asset { Code = request.Code.Trim(), Name = request.Name.Trim(), Location = request.Location.Trim(), Criticality = request.Criticality };
    db.Assets.Add(asset);
    try { await db.SaveChangesAsync(); }
    catch (DbUpdateException) { return Results.Conflict(new { error = "Asset code already exists." }); }
    return Results.Created($"/api/assets/{asset.Id}", asset);
});

app.MapGet("/api/assets/{id:int}/work-orders", async (int id, MaintenanceDbContext db) =>
{
    if (!await db.Assets.AnyAsync(asset => asset.Id == id)) return Results.NotFound();
    return Results.Ok(await db.WorkOrders.AsNoTracking().Where(order => order.AssetId == id).OrderByDescending(order => order.CreatedAt).ToListAsync());
});

app.MapGet("/api/work-orders", async (string? status, MaintenanceDbContext db) =>
{
    var query = db.WorkOrders.AsNoTracking().Include(order => order.Asset).AsQueryable();
    if (!string.IsNullOrWhiteSpace(status)) query = query.Where(order => order.Status == status);
    var rows = await query.OrderByDescending(order => order.CreatedAt).Take(200).ToListAsync();
    return Results.Ok(rows.Select(order => new
    {
        order.Id,
        order.AssetId,
        assetCode = order.Asset == null ? null : order.Asset.Code,
        order.Title,
        order.Description,
        order.Priority,
        order.Status,
        order.AssignedTo,
        order.FailureCause,
        order.ActionTaken,
        order.CreatedAt,
        order.StartedAt,
        order.CompletedAt
    }).ToList());
});

app.MapPost("/api/work-orders", async (CreateWorkOrderRequest request, MaintenanceDbContext db) =>
{
    if (string.IsNullOrWhiteSpace(request.Title) || string.IsNullOrWhiteSpace(request.Description))
        return Results.BadRequest(new { error = "Title and description are required." });
    if (!IsOneOf(request.Priority, "Low", "Medium", "High", "Critical"))
        return Results.BadRequest(new { error = "Priority must be Low, Medium, High or Critical." });
    if (!await db.Assets.AnyAsync(asset => asset.Id == request.AssetId)) return Results.BadRequest(new { error = "Asset not found." });
    var order = new WorkOrder { AssetId = request.AssetId, Title = request.Title.Trim(), Description = request.Description.Trim(), Priority = request.Priority, AssignedTo = string.IsNullOrWhiteSpace(request.AssignedTo) ? "Unassigned" : request.AssignedTo.Trim() };
    db.WorkOrders.Add(order);
    await db.SaveChangesAsync();
    return Results.Created($"/api/work-orders/{order.Id}", order);
});

app.MapPatch("/api/work-orders/{id:int}/status", async (int id, UpdateWorkOrderStatusRequest request, MaintenanceDbContext db) =>
{
    var order = await db.WorkOrders.FindAsync(id);
    if (order is null) return Results.NotFound();
    if (!IsOneOf(request.Status, WorkOrderStates.InProgress, WorkOrderStates.Completed, WorkOrderStates.Cancelled))
        return Results.BadRequest(new { error = "Status must be InProgress, Completed or Cancelled." });
    if (!WorkOrderStates.CanTransition(order.Status, request.Status))
        return Results.Conflict(new { error = $"Transition from {order.Status} to {request.Status} is not allowed." });
    if (request.Status == WorkOrderStates.Completed && (string.IsNullOrWhiteSpace(request.FailureCause) || string.IsNullOrWhiteSpace(request.ActionTaken)))
        return Results.BadRequest(new { error = "FailureCause and ActionTaken are required to complete an order." });
    var now = DateTimeOffset.UtcNow;
    if (request.Status == WorkOrderStates.InProgress) order.StartedAt = now;
    if (request.Status == WorkOrderStates.Completed)
    {
        order.CompletedAt = now;
        order.FailureCause = request.FailureCause!.Trim();
        order.ActionTaken = request.ActionTaken!.Trim();
    }
    order.Status = request.Status;
    await db.SaveChangesAsync();
    return Results.Ok(order);
});

app.MapGet("/api/metrics", async (DateTimeOffset? from, DateTimeOffset? to, MaintenanceDbContext db) =>
{
    var end = to ?? DateTimeOffset.UtcNow;
    var start = from ?? end.AddDays(-30);
    if (start >= end) return Results.BadRequest(new { error = "from must be earlier than to." });
    var completed = await db.WorkOrders.AsNoTracking()
        .Where(order => order.Status == WorkOrderStates.Completed && order.CompletedAt >= start && order.CompletedAt <= end && order.StartedAt != null)
        .Select(order => new { order.StartedAt, order.CompletedAt }).ToListAsync();
    var mttrHours = completed.Count == 0 ? (double?)null : completed.Average(order => (order.CompletedAt!.Value - order.StartedAt!.Value).TotalHours);
    var intervalHours = (end - start).TotalHours;
    return Results.Ok(new { from = start, to = end, completedCorrectiveOrders = completed.Count, mttrHours = mttrHours is null ? (double?)null : Math.Round(mttrHours.Value, 2), approximateMtbfHours = completed.Count == 0 ? (double?)null : Math.Round(intervalHours / completed.Count, 2), mtbfNote = "Approximation: interval duration divided by completed corrective orders; operating hours are not tracked." });
});

app.Run();

static bool IsOneOf(string value, params string[] allowed) => allowed.Contains(value, StringComparer.OrdinalIgnoreCase);
