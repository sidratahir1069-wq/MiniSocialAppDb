using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Web;

namespace MiniSocialAppDB.Models.Data
{

    public class AddCommentVM
    {
        [Required]
        public int PostId { get; set; }

        [Required(ErrorMessage = "Comment cannot be empty")]
        [MaxLength(500, ErrorMessage = "Comment cannot exceed 500 characters")]
        public string CommentText { get; set; }
    }
}