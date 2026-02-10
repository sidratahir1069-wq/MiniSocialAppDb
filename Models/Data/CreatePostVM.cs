using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Web;

namespace MiniSocialAppDB.Models.Data
{
    public class CreatePostVM
    {
        [Required(ErrorMessage = "Post content is required")]
        [MaxLength(1000, ErrorMessage = "Post cannot exceed 1000 characters")]
        public string Content { get; set; }

        public IFormFile ImageFile { get; set; }
    }

    public interface IFormFile
    {
    }
}
