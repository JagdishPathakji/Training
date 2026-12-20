using System.ComponentModel.DataAnnotations;

namespace CoreDemoProject.Models.DTO;

public sealed class dtoRoleRequestSubmission
{
    [Required(ErrorMessage = "A requested role is required.")]
    [StringLength(50)]
    public string RequestedRole { get; set; } = string.Empty;

    [StringLength(1000)]
    public string? Reason { get; set; }
}

public sealed class dtoRoleRequestCreatedResponse
{
    public Guid RequestId { get; set; }
    public string RequestedRole { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
}

public sealed class dtoPendingRoleRequestResponse
{
    public Guid RequestId { get; set; }
    public Guid UserId { get; set; }
    public string Username { get; set; } = string.Empty;
    public string RequestedRole { get; set; } = string.Empty;
    public string? Reason { get; set; }
    public DateTime RequestedAt { get; set; }
}

public sealed class dtoRoleRequestDecisionRequest
{
    [Required(ErrorMessage = "Choose Approved or Rejected.")]
    [StringLength(20)]
    public string Decision { get; set; } = string.Empty;

    [StringLength(1000)]
    public string? ReviewNote { get; set; }
}

public sealed class dtoRoleRequestDecisionResponse
{
    public Guid RequestId { get; set; }
    public string Decision { get; set; } = string.Empty;
}