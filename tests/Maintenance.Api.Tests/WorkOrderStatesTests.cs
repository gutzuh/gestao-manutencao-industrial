using Maintenance.Api;
using Xunit;

namespace Maintenance.Api.Tests;

public class WorkOrderStatesTests
{
    [Theory]
    [InlineData(WorkOrderStates.Open, WorkOrderStates.InProgress, true)]
    [InlineData(WorkOrderStates.Open, WorkOrderStates.Cancelled, true)]
    [InlineData(WorkOrderStates.InProgress, WorkOrderStates.Completed, true)]
    [InlineData(WorkOrderStates.InProgress, WorkOrderStates.Cancelled, true)]
    [InlineData(WorkOrderStates.Completed, WorkOrderStates.Open, false)]
    [InlineData(WorkOrderStates.Open, WorkOrderStates.Completed, false)]
    [InlineData(WorkOrderStates.Cancelled, WorkOrderStates.InProgress, false)]
    public void Allows_only_defined_lifecycle_transitions(string current, string next, bool expected)
    {
        Assert.Equal(expected, WorkOrderStates.CanTransition(current, next));
    }
}
