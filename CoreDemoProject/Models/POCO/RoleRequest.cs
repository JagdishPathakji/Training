namespace CoreDemoProject.Models.POCO;

public sealed class RoleRequest
{
    public Guid RequestId { get; set; }
    public string Username { get; set; } = string.Empty;
    public string RequestedRole { get; set; } = string.Empty;
    public string? Reason { get; set; }
    public string Status { get; set; } = string.Empty;
}

public sealed class RoleRequestDecision
{
    public Guid RequestId { get; set; }
    public string ReviewerUsername { get; set; } = string.Empty;
    public string Decision { get; set; } = string.Empty;
    public string? ReviewNote { get; set; }
}

public sealed class RoleRequestDecisionOutcome
{
    public string Code { get; set; } = string.Empty;
    public string Decision { get; set; } = string.Empty;
}