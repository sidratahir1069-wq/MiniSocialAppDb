using MiniSocialAppDB.Models;
using MiniSocialAppDB.Models.Data;
using System;
using System.Data.Entity;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Web;
using System.Web.Mvc;

namespace MiniSocialApp.Controllers
{
    public class ProfileController : Controller
    {
        private readonly MiniSocialAppDBEntities _context;

        public ProfileController()
        {
            _context = new MiniSocialAppDBEntities();
        }

        private int GetCurrentUserId()
        {
            if (Session["CurrentUserId"] != null)
                return Convert.ToInt32(Session["CurrentUserId"]);
            return 0;
        }

        // GET: Profile (View own profile or other user's profile)
        public async Task<ActionResult> Index(string username = null)
        {
            var currentUserId = GetCurrentUserId();
            User profileUser;

            // If no username provided, show current user's profile
            if (string.IsNullOrEmpty(username))
            {
                profileUser = await _context.Users.FindAsync(currentUserId);
            }
            else
            {
                // Show specified user's profile
                profileUser = await _context.Users
                    .FirstOrDefaultAsync(u => u.UserName == username);
            }

            if (profileUser == null)
            {
                return HttpNotFound();
            }

            // Get user's posts
            var userPosts = await _context.Posts
                .Where(p => p.UserId == profileUser.UserId && !p.IsDeleted)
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
                .ToListAsync();

            // Get follower/following counts
            var followersCount = await _context.Followers
                .CountAsync(f => f.FollowingId == profileUser.UserId);

            var followingCount = await _context.Followers
                .CountAsync(f => f.FollowerId == profileUser.UserId);

            var isFollowing = await _context.Followers
                .AnyAsync(f => f.FollowerId == currentUserId && f.FollowingId == profileUser.UserId);

            // Create view model
            var profileVM = new UserProfileVM
            {
                UserId = profileUser.UserId,
                UserName = profileUser.UserName,
                FullName = profileUser.FullName,
                Email = profileUser.Email,
                Bio = profileUser.Bio ?? "No bio yet",
                ProfileImageUrl = profileUser.ProfileImageUrl ?? "/Content/images/default-avatar.png",
                CreatedAt = profileUser.CreatedAt,
                PostsCount = userPosts.Count,
                FollowersCount = followersCount,
                FollowingCount = followingCount,
                IsCurrentUser = profileUser.UserId == currentUserId,
                IsFollowedByCurrentUser = isFollowing,
                Posts = userPosts
            };

            // Set ViewBag for navbar
            var currentUser = await _context.Users.FindAsync(currentUserId);
            ViewBag.CurrentUserId = currentUserId;
            ViewBag.CurrentUserProfileImage = currentUser?.ProfileImageUrl ?? "/Content/images/default-avatar.png";

            return View(profileVM);
        }

        // GET: Profile/Edit
        [HttpGet]
        public async Task<ActionResult> Edit()
        {
            var currentUserId = GetCurrentUserId();
            var user = await _context.Users.FindAsync(currentUserId);

            if (user == null)
            {
                return HttpNotFound();
            }

            var model = new EditProfileVM
            {
                FullName = user.FullName,
                Bio = user.Bio,
                ProfileImageUrl = user.ProfileImageUrl ?? "/Content/images/default-avatar.png"
            };

            // Set ViewBag for navbar
            ViewBag.CurrentUserId = currentUserId;
            ViewBag.CurrentUserProfileImage = user.ProfileImageUrl ?? "/Content/images/default-avatar.png";

            return View(model);
        }

        // POST: Profile/Edit
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> Edit(EditProfileVM model, HttpPostedFileBase ProfileImage)
        {
            if (!ModelState.IsValid)
            {
                // Set ViewBag again for navbar
                var currentUserId1 = GetCurrentUserId();
                var user1 = await _context.Users.FindAsync(currentUserId1);
                ViewBag.CurrentUserId = currentUserId1;
                ViewBag.CurrentUserProfileImage = user1?.ProfileImageUrl ?? "/Content/images/default-avatar.png";
                return View(model);
            }

            var currentUserId = GetCurrentUserId();
            var user = await _context.Users.FindAsync(currentUserId);

            if (user == null)
            {
                return HttpNotFound();
            }

            // Update user info
            user.FullName = model.FullName;
            user.Bio = model.Bio;

            // Handle profile image upload
            if (ProfileImage != null && ProfileImage.ContentLength > 0)
            {
                var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif" };
                var extension = Path.GetExtension(ProfileImage.FileName).ToLower();

                if (!allowedExtensions.Contains(extension))
                {
                    ModelState.AddModelError("", "Only image files are allowed");

                    // Set ViewBag again for navbar
                    ViewBag.CurrentUserId = currentUserId;
                    ViewBag.CurrentUserProfileImage = user.ProfileImageUrl ?? "/Content/images/default-avatar.png";
                    return View(model);
                }

                if (ProfileImage.ContentLength > 5 * 1024 * 1024) // 5MB
                {
                    ModelState.AddModelError("", "Image size cannot exceed 5MB");

                    // Set ViewBag again for navbar
                    ViewBag.CurrentUserId = currentUserId;
                    ViewBag.CurrentUserProfileImage = user.ProfileImageUrl ?? "/Content/images/default-avatar.png";
                    return View(model);
                }

                var uploadsFolder = Server.MapPath("~/Content/uploads/profiles");
                if (!Directory.Exists(uploadsFolder))
                {
                    Directory.CreateDirectory(uploadsFolder);
                }

                // Delete old profile image if exists and it's not the default
                if (!string.IsNullOrEmpty(user.ProfileImageUrl) &&
                    user.ProfileImageUrl != "/Content/images/default-avatar.png")
                {
                    var oldImagePath = Server.MapPath(user.ProfileImageUrl);
                    if (System.IO.File.Exists(oldImagePath))
                    {
                        System.IO.File.Delete(oldImagePath);
                    }
                }

                var uniqueFileName = Guid.NewGuid().ToString() + extension;
                var filePath = Path.Combine(uploadsFolder, uniqueFileName);

                ProfileImage.SaveAs(filePath);
                user.ProfileImageUrl = "/Content/uploads/profiles/" + uniqueFileName;
            }

            await _context.SaveChangesAsync();

            // Update session
            Session["CurrentUserFullName"] = user.FullName;

            TempData["Success"] = "Profile updated successfully!";
            return RedirectToAction("Index", new { username = user.UserName });
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _context.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}   