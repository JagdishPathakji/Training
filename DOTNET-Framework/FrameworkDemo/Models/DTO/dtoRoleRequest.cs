using System;
using System.ComponentModel.DataAnnotations;

namespace FrameworkDemo.Models.DTO
{
    /// <summary>
    /// Information an authenticated user provides when requesting a role.
    /// </summary>
    public class dtoRoleRequestSubmission
    {
        /// <summary>
        /// Role requested: Author, Editor, or Admin.
        /// SuperAdmin cannot be requested through this endpoint.
        /// </summary>
        /// <example>Editor</example>
        [Required(ErrorMessage = "A requested role is required.")]
        [StringLength(50)]
        public string RequestedRole { get; set; }

        /// <summary>
        /// Optional explanation for why the user needs this role.
        /// </summary>
        /// <example>I need to review submitted articles.</example>
        [StringLength(1000)]
        public string Reason { get; set; }
    }

    /// <summary>
    /// Confirmation returned after a role request is submitted.
    /// </summary>
    public class dtoRoleRequestCreatedResponse
    {
        /// <summary>
        /// ID of the submitted request.
        /// </summary>
        public Guid RequestId { get; set; }

        /// <summary>
        /// Role the user requested.
        /// </summary>
        public string RequestedRole { get; set; }

        /// <summary>
        /// Current request status.
        /// </summary>
        /// <example>Pending</example>
        public string Status { get; set; }
    }

    /// <summary>
    /// A pending role request returned to an authorized reviewer.
    /// </summary>
    public class dtoPendingRoleRequestResponse
    {
        /// <summary>
        /// Unique ID of the role request.
        /// </summary>
        public Guid RequestId { get; set; }

        /// <summary>
        /// ID of the user who requested the role.
        /// </summary>
        public Guid UserId { get; set; }

        /// <summary>
        /// Username of the person who made the request.
        /// </summary>
        public string Username { get; set; }

        /// <summary>
        /// Role the user is requesting, such as Author, Editor, or Admin.
        /// </summary>
        public string RequestedRole { get; set; }

        /// <summary>
        /// Optional explanation provided with the request.
        /// </summary>
        public string Reason { get; set; }

        /// <summary>
        /// Date and time the request was submitted.
        /// </summary>
        public DateTime RequestedAt { get; set; }
    }

    /// <summary>
    /// Decision an authorized reviewer makes on a role request.
    /// </summary>
    public class dtoRoleRequestDecisionRequest
    {
        /// <summary>
        /// Decision must be Approved or Rejected.
        /// </summary>
        /// <example>Approved</example>
        [Required(ErrorMessage = "Choose Approved or Rejected.")]
        [StringLength(20)]
        public string Decision { get; set; }

        /// <summary>
        /// Optional note explaining the review decision.
        /// </summary>
        /// <example>Approved after confirming the employee's editor responsibilities.</example>
        [StringLength(1000)]
        public string ReviewNote { get; set; }
    }

    /// <summary>Result of an approved or rejected role request.</summary>
    public class dtoRoleRequestDecisionResponse
    {
        /// <summary>Identifier of the reviewed request.</summary>
        public Guid RequestId { get; set; }
        /// <summary>The saved decision.</summary>
        public string Decision { get; set; }
    }
}
