using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace MiniSocialAppDB.Models.Data
{
    public class FeedPostVM
    {
        public int PostId { get; set; }
        public int UserId { get; set; }
        public string FullName { get; set; }
        public string UserName { get; set; }
        public string ProfileImageUrl { get; set; }
        public string Content { get; set; }
        public string ImageUrl { get; set; }
        public DateTime CreatedAt { get; set; }

        // Counts
        public int LikeCount { get; set; }
        public int CommentCount { get; set; }

        // Current user interaction
        public bool IsLikedByCurrentUser { get; set; }

        // Time ago display
        public string TimeAgo
        {
            get
            {
                var span = DateTime.UtcNow - CreatedAt;

                if (span.TotalMinutes < 1) return "just now";
                if (span.TotalMinutes < 60) return $"{(int)span.TotalMinutes}m ago";
                if (span.TotalHours < 24) return $"{(int)span.TotalHours}h ago";
                if (span.TotalDays < 7) return $"{(int)span.TotalDays}d ago";
                if (span.TotalDays < 30) return $"{(int)(span.TotalDays / 7)}w ago";

                return CreatedAt.ToString("MMM dd, yyyy");
            }
        }
    }
}