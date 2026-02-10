using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace MiniSocialAppDB.Models.Data
{
    public class PostDetailsVM : FeedPostVM
    {
        public List<CommentVM> Comments { get; set; }
    }
}