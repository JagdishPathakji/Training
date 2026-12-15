using System;

namespace FrameworkDemo.Models.POCO
{
    /// <summary>Decision data prepared by BL for saving a role request review.</summary>
    public class RoleRequestDecision
    {
        public Guid RequestId { get; set; }
        public string ReviewerUsername { get; set; }
        public string Decision { get; set; }
        public string ReviewNote { get; set; }
    }
}
