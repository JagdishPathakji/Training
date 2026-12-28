using System.ComponentModel.DataAnnotations;

namespace CoreDemoProject.Models.DTO;

/// <summary>
/// Represents the request payload submitted by an authenticated user to request an elevated role.
/// </summary>
public sealed class dtoRoleRequestSubmission
{
    /// <summary>
    /// Gets or sets the requested role name (Author, Editor, or Admin; SuperAdmin cannot be requested).
    /// </summary>
    [Required(ErrorMessage = "A requested role is required.")]
    [StringLength(50)]
    public string RequestedRole { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets an optional explanation describing why the role is needed.
    /// </summary>
    [StringLength(1000)]
    public string? Reason { get; set; }
}

/// <summary>
/// Represents the confirmation returned after a role request is saved as Pending.
/// </summary>
public sealed class dtoRoleRequestCreatedResponse
{
    /// <summary>
    /// Gets or sets the unique identifier of the submitted role request.
    /// </summary>
    public Guid RequestId { get; set; }

    /// <summary>
    /// Gets or sets the role name that was requested.
    /// </summary>
    public string RequestedRole { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the current workflow status of the request.
    /// </summary>
    public string Status { get; set; } = string.Empty;
}

/// <summary>
/// Represents a pending role request returned to an authorized administrator.
/// </summary>
public sealed class dtoPendingRoleRequestResponse
{
    /// <summary>
    /// Gets or sets the unique identifier of the role request.
    /// </summary>
    public Guid RequestId { get; set; }

    /// <summary>
    /// Gets or sets the unique identifier of the user who submitted the request.
    /// </summary>
    public Guid UserId { get; set; }

    /// <summary>
    /// Gets or sets the username of the requester.
    /// </summary>
    public string Username { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the role name requested by the user.
    /// </summary>
    public string RequestedRole { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the optional reason provided with the request.
    /// </summary>
    public string? Reason { get; set; }

    /// <summary>
    /// Gets or sets the UTC timestamp when the request was submitted.
    /// </summary>
    public DateTime RequestedAt { get; set; }
}

/// <summary>
/// Represents the decision payload submitted by an administrator for a pending role request.
/// </summary>
public sealed class dtoRoleRequestDecisionRequest
{
    /// <summary>
    /// Gets or sets the decision value (Approved or Rejected).
    /// </summary>
    [Required(ErrorMessage = "Choose Approved or Rejected.")]
    [StringLength(20)]
    public string Decision { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets an optional review note explaining the decision.
    /// </summary>
    [StringLength(1000)]
    public string? ReviewNote { get; set; }
}

/// <summary>
/// Represents the result of an approved or rejected role request.
/// </summary>
public sealed class dtoRoleRequestDecisionResponse
{
    /// <summary>
    /// Gets or sets the identifier of the reviewed role request.
    /// </summary>
    public Guid RequestId { get; set; }

    /// <summary>
    /// Gets or sets the saved decision value.
    /// </summary>
    public string Decision { get; set; } = string.Empty;
}