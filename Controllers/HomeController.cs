
using MiniSocialAppDB.Models;
using MiniSocialAppDB.Models.Data;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Web;
using System.Web.Mvc;

namespace MiniSocialApp.Controllers{
   
    public class HomeController : Controller
    {
        private readonly MiniSocialAppDBEntities _context;

        public HomeController()
        {
            _context = new MiniSocialAppDBEntities();
        }

        private int GetCurrentUserId()
        {
            if (Session["CurrentUserId"] != null)
                return Convert.ToInt32(Session["CurrentUserId"]);
            return 0;
        }

        /// <summary>
        /// HOME FEED - Main page showing all posts
        /// </summary>
        public async Task<ActionResult> Index()
        {
            var currentUserId = GetCurrentUserId();

            // Get current user info for ViewBag
            var currentUser = await _context.Users.FindAsync(currentUserId);
            if (currentUser != null)
            {
                ViewBag.CurrentUserId = currentUserId;
                ViewBag.CurrentUserFullName = currentUser.FullName;
                ViewBag.CurrentUserName = currentUser.UserName;
                ViewBag.CurrentUserProfileImage = currentUser.ProfileImageUrl ?? "/Content/images/default-avatar.png";
            }

            var feedPosts = await _context.Posts
                .Where(p => !p.IsDeleted)
                .OrderByDescending(p => p.CreatedAt)
                .Select(p => new FeedPostVM
                {
                    PostId = p.PostId,
                    UserId = p.UserId,
                    FullName = p.User.FullName,
                    UserName = p.User.UserName,
                    ProfileImageUrl = p.User.ProfileImageUrl ?? "/Content/images/default-avatar.png",
                    Content = p.Content,
                    ImageUrl = p.ImageUrl,
                    CreatedAt = p.CreatedAt,
                    LikeCount = p.Likes.Count(),
                    CommentCount = p.Comments.Count(c => !c.IsDeleted),
                    IsLikedByCurrentUser = p.Likes.Any(l => l.UserId == currentUserId)
                })
                .Take(20)
                .ToListAsync();

            return View(feedPosts);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> CreatePost(CreatePostVM model, HttpPostedFileBase ImageFile)
        {
            if (string.IsNullOrWhiteSpace(model?.Content))
            {
                TempData["Error"] = "Please enter some content for your post.";
                return RedirectToAction("Index");
            }

            var currentUserId = GetCurrentUserId();
            if (currentUserId == 0)
            {
                return RedirectToAction("Login", "Account");
            }

            string imageUrl = null;

            if (ImageFile != null && ImageFile.ContentLength > 0)
            {
                var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif", ".webp" };
                var extension = Path.GetExtension(ImageFile.FileName).ToLower();

                if (!allowedExtensions.Contains(extension))
                {
                    TempData["Error"] = "Only image files are allowed.";
                    return RedirectToAction("Index");
                }

                if (ImageFile.ContentLength > 5 * 1024 * 1024)
                {
                    TempData["Error"] = "Image size cannot exceed 5MB.";
                    return RedirectToAction("Index");
                }

                var uploadsFolder = Server.MapPath("~/Content/uploads/posts");
                if (!Directory.Exists(uploadsFolder))
                {
                    Directory.CreateDirectory(uploadsFolder);
                }

                var uniqueFileName = Guid.NewGuid().ToString() + extension;
                var filePath = Path.Combine(uploadsFolder, uniqueFileName);

                ImageFile.SaveAs(filePath);
                imageUrl = "/Content/uploads/posts/" + uniqueFileName;
            }

            var post = new Post
            {
                UserId = currentUserId,
                Content = model.Content,
                ImageUrl = imageUrl,
                CreatedAt = DateTime.UtcNow,
                IsDeleted = false
            };

            _context.Posts.Add(post);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Post created successfully!";
            return RedirectToAction("Index");
        }

        [HttpPost]
        public async Task<JsonResult> ToggleLike(int postId)
        {
            var currentUserId = GetCurrentUserId();
            if (currentUserId == 0)
            {
                return Json(new { success = false, message = "Please login first" });
            }

            var existingLike = await _context.Likes
                .FirstOrDefaultAsync(l => l.PostId == postId && l.UserId == currentUserId);

            if (existingLike != null)
            {
                _context.Likes.Remove(existingLike);
                await _context.SaveChangesAsync();

                var likeCount = await _context.Likes.CountAsync(l => l.PostId == postId);
                return Json(new { success = true, liked = false, likeCount = likeCount });
            }
            else
            {
                var like = new Like
                {
                    PostId = postId,
                    UserId = currentUserId,
                    CreatedAt = DateTime.UtcNow
                };

                _context.Likes.Add(like);
                await _context.SaveChangesAsync();

                var likeCount = await _context.Likes.CountAsync(l => l.PostId == postId);
                return Json(new { success = true, liked = true, likeCount = likeCount });
            }
        }

        [HttpGet]
        public async Task<JsonResult> GetComments(int postId)
        {
            var currentUserId = GetCurrentUserId();

            var comments = await _context.Comments
                .Where(c => c.PostId == postId && !c.IsDeleted)
                .OrderByDescending(c => c.CreatedAt)
                .Select(c => new CommentVM
                {
                    CommentId = c.CommentId,
                    PostId = c.PostId,
                    UserId = c.UserId,
                    FullName = c.User.FullName,
                    UserName = c.User.UserName,
                    ProfileImageUrl = c.User.ProfileImageUrl ?? "/Content/images/default-avatar.png",
                    CommentText = c.CommentText,
                    CreatedAt = c.CreatedAt,
                    IsOwner = c.UserId == currentUserId
                })
                .ToListAsync();

            return Json(new { success = true, comments = comments }, JsonRequestBehavior.AllowGet);
        }

        [HttpPost]
        public async Task<JsonResult> AddComment(int postId, string commentText)
        {
            if (string.IsNullOrWhiteSpace(commentText))
            {
                return Json(new { success = false, message = "Comment cannot be empty" });
            }

            var currentUserId = GetCurrentUserId();
            if (currentUserId == 0)
            {
                return Json(new { success = false, message = "Please login first" });
            }

            var comment = new Comment
            {
                PostId = postId,
                UserId = currentUserId,
                CommentText = commentText,
                CreatedAt = DateTime.UtcNow,
                IsDeleted = false
            };

            _context.Comments.Add(comment);
            await _context.SaveChangesAsync();

            var commentVM = await _context.Comments
                .Where(c => c.CommentId == comment.CommentId)
                .Select(c => new CommentVM
                {
                    CommentId = c.CommentId,
                    PostId = c.PostId,
                    UserId = c.UserId,
                    FullName = c.User.FullName,
                    UserName = c.User.UserName,
                    ProfileImageUrl = c.User.ProfileImageUrl ?? "/Content/images/default-avatar.png",
                    CommentText = c.CommentText,
                    CreatedAt = c.CreatedAt,
                    IsOwner = true
                })
                .FirstOrDefaultAsync();

            return Json(new { success = true, comment = commentVM });
        }

        [HttpPost]
        public async Task<JsonResult> DeleteComment(int commentId)
        {
            var currentUserId = GetCurrentUserId();
            if (currentUserId == 0)
            {
                return Json(new { success = false, message = "Please login first" });
            }

            var comment = await _context.Comments.FindAsync(commentId);
            if (comment == null)
            {
                return Json(new { success = false, message = "Comment not found" });
            }

            if (comment.UserId != currentUserId)
            {
                return Json(new { success = false, message = "You can only delete your own comments" });
            }

            comment.IsDeleted = true;
            await _context.SaveChangesAsync();

            return Json(new { success = true });
        }

        [HttpPost]
        public async Task<JsonResult> ToggleFollow(int userId)
        {
            var currentUserId = GetCurrentUserId();
            if (currentUserId == 0)
            {
                return Json(new { success = false, message = "Please login first" });
            }

            if (currentUserId == userId)
            {
                return Json(new { success = false, message = "You cannot follow yourself" });
            }

            var existingFollow = await _context.Followers
                .FirstOrDefaultAsync(f => f.FollowerId == currentUserId && f.FollowingId == userId);

            if (existingFollow != null)
            {
                _context.Followers.Remove(existingFollow);
                await _context.SaveChangesAsync();
                return Json(new { success = true, following = false });
            }
            else
            {
                var follow = new Follower
                {
                    FollowerId = currentUserId,
                    FollowingId = userId,
                    CreatedAt = DateTime.UtcNow
                };

                _context.Followers.Add(follow);
                await _context.SaveChangesAsync();
                return Json(new { success = true, following = true });
            }
        }

        [HttpGet]
        public async Task<JsonResult> GetSuggestedUsers()
        {
            var currentUserId = GetCurrentUserId();

            var followingIds = await _context.Followers
                .Where(f => f.FollowerId == currentUserId)
                .Select(f => f.FollowingId)
                .ToListAsync();

            var suggestedUsers = await _context.Users
                .Where(u => u.UserId != currentUserId && !followingIds.Contains(u.UserId) && u.IsActive)
                .OrderByDescending(u => u.CreatedAt)
                .Take(5)
                .Select(u => new SuggestedUserVM
                {
                    UserId = u.UserId,
                    FullName = u.FullName,
                    UserName = u.UserName,
                    ProfileImageUrl = u.ProfileImageUrl ?? "/Content/images/default-avatar.png",
                    Bio = u.Bio,
                    IsFollowedByCurrentUser = false
                })
                .ToListAsync();

            return Json(new { success = true, users = suggestedUsers }, JsonRequestBehavior.AllowGet);
        }

        [HttpPost]
        public async Task<JsonResult> DeletePost(int postId)
        {
            var currentUserId = GetCurrentUserId();
            if (currentUserId == 0)
            {
                return Json(new { success = false, message = "Please login first" });
            }

            var post = await _context.Posts.FindAsync(postId);
            if (post == null)
            {
                return Json(new { success = false, message = "Post not found" });
            }

            if (post.UserId != currentUserId)
            {
                return Json(new { success = false, message = "You can only delete your own posts" });
            }

            post.IsDeleted = true;
            await _context.SaveChangesAsync();

            TempData["Success"] = "Post deleted successfully";
            return Json(new { success = true });
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _context.Dispose();
            }
            base.Dispose(disposing);
        }
        // HomeController.cs mein add karo:
     
    }
}

