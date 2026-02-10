using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace MiniSocialAppDB.Models.Data
{
    public class SuggestedUserVM
    {
        public int UserId { get; set; }
        public string FullName { get; set; }
        public string UserName { get; set; }
        public string ProfileImageUrl { get; set; }
        public string Bio { get; set; }
        public bool IsFollowedByCurrentUser { get; set; }
    }
}