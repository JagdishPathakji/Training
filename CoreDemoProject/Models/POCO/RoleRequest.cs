namespace CoreDemoProject.Models.POCO;

/// <summary>
/// Represents a user's request for an elevated role prior to persistence.
/// </summary>
public sealed class RoleRequest
{
    /// <summary>
    /// Gets or sets the unique identifier of the role request.
    /// </summary>
    public Guid RequestId { get; set; }
    /// <summary>
    /// Gets or sets the username of the user submitting the request.
    /// </summary>
    public string Username { get; set; } = string.Empty;
    /// <summary>
    /// Gets or sets the normalized role name being requested.
    /// </summary>
    public string RequestedRole { get; set; } = string.Empty;
    /// <summary>
    /// Gets or sets the optional justification provided by the requester.
    /// </summary>
    public string? Reason { get; set; }
    /// <summary>
    /// Gets or sets the initial workflow status of the request.
    /// </summary>
    public string Status { get; set; } = string.Empty;
}

/// <summary>
/// Represents an administrator's decision command for a pending role request.
/// </summary>
public sealed class RoleRequestDecision
{
    /// <summary>
    /// Gets or sets the unique identifier of the role request being reviewed.
    /// </summary>
    public Guid RequestId { get; set; }
    /// <summary>
    /// Gets or sets the username of the administrator reviewing the request.
    /// </summary>
    public string ReviewerUsername { get; set; } = string.Empty;
    /// <summary>
    /// Gets or sets the normalized decision value (Approved or Rejected).
    /// </summary>
    public string Decision { get; set; } = string.Empty;
    /// <summary>
    /// Gets or sets an optional review note explaining the decision.
    /// </summary>
    public string? ReviewNote { get; set; }
}

/// <summary>
/// Represents the internal database outcome of processing a role request decision.
/// </summary>
public sealed class RoleRequestDecisionOutcome
{
    /// <summary>
    /// Gets or sets the outcome status code (for example, Success, NotFound, or SelfReview).
    /// </summary>
    public string Code { get; set; } = string.Empty;
    /// <summary>
    /// Gets or sets the final persisted decision when the operation succeeds.
    /// </summary>
    public string Decision { get; set; } = string.Empty;
}