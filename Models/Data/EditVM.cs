using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Web;

namespace MiniSocialAppDB.Models.Data
{
    public class EditProfileVM
    {
        [Required]
        [StringLength(100)]
        public string FullName { get; set; }

        [StringLength(500)]
        public string Bio { get; set; }

        public string ProfileImageUrl { get; set; }
    }
}