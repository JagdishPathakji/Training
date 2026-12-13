using System;

namespace FrameworkDemo.Models.POCO
{
    public class RoleRequest
    {
        public Guid RequestId { get; set; }
        public string Username { get; set; }
        public string RequestedRole { get; set; }
        public string Reason { get; set; }
        public string Status { get; set; }
    }
}
