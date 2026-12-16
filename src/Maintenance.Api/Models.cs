namespace Maintenance.Api;

public sealed class Asset
{
    public int Id { get; set; }
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public string Location { get; set; } = "";
    public string Criticality { get; set; } = "Medium";
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public List<WorkOrder> WorkOrders { get; set; } = [];
}

public sealed class WorkOrder
{
    public int Id { get; set; }
    public int AssetId { get; set; }
    public Asset? Asset { get; set; }
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public string Priority { get; set; } = "Medium";
    public string Status { get; set; } = WorkOrderStates.Open;
    public string AssignedTo { get; set; } = "";
    public string FailureCause { get; set; } = "";
    public string ActionTaken { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? StartedAt { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }
}

public static class WorkOrderStates
{
    public const string Open = "Open";
    public const string InProgress = "InProgress";
    public const string Completed = "Completed";
    public const string Cancelled = "Cancelled";

    public static bool CanTransition(string current, string next) =>
        (current == Open && (next == InProgress || next == Cancelled)) ||
        (current == InProgress && (next == Completed || next == Cancelled));
}

public sealed record CreateAssetRequest(string Code, string Name, string Location, string Criticality = "Medium");
public sealed record CreateWorkOrderRequest(int AssetId, string Title, string Description, string Priority = "Medium", string AssignedTo = "Unassigned");
public sealed record UpdateWorkOrderStatusRequest(string Status, string? FailureCause = null, string? ActionTaken = null);
