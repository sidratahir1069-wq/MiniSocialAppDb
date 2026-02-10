using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace MiniSocialAppDB.Models.Data
{
    public class UserProfileVM
    {
        public int UserId { get; set; }
        public string FullName { get; set; }
        public string UserName { get; set; }
        public string Email { get; set; }
        public string Bio { get; set; }
        public string ProfileImageUrl { get; set; }
        public DateTime CreatedAt { get; set; }

        // Stats
        public int PostsCount { get; set; }
        public int FollowersCount { get; set; }
        public int FollowingCount { get; set; }

        // Current user interaction
        public bool IsFollowedByCurrentUser { get; set; }
        public bool IsCurrentUser { get; set; }

        // User's posts
        public List<FeedPostVM> Posts { get; set; }
    }
}