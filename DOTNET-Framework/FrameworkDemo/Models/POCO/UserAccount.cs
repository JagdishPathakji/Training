using System;
using System.Collections.Generic;

namespace FrameworkDemo.Models.POCO
{
    public class UserAccount
    {
        public Guid UserId { get; set; }
        public string Username { get; set; }
        public string Email { get; set; }
        public string PasswordHash { get; set; }
        public List<string> Roles { get; set; }

        public UserAccount()
        {
            Roles = new List<string>();
        }
    }
}
