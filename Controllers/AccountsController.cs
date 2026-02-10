using MiniSocialApp.Helpers;
using MiniSocialAppDB.Models;
using MiniSocialAppDB.Models.Data;
using System;
using System.Data.Entity;
using System.Linq;
using System.Threading.Tasks;
using System.Web;
using System.Web.Mvc;
using System.Web.UI.WebControls;

namespace MiniSocialApp.Controllers
{
   
    public class AccountsController : Controller
    {
        private readonly MiniSocialAppDBEntities _context;

        public AccountsController()
        {
            _context = new MiniSocialAppDBEntities();
        }

        // GET: Accounts/Register
        [HttpGet]
        public ActionResult Register()
        {
            // Redirect if already logged in
            if (Session["CurrentUserId"] != null)
            {
                return RedirectToAction("Index", "Home");
            }
            return View();
        }

        // POST: Accounts/Register
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> Register(RegisterVM model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            // Check if username already exists
            var existingUsername = await _context.Users
                .FirstOrDefaultAsync(u => u.UserName == model.UserName);

            if (existingUsername != null)
            {
                ModelState.AddModelError("UserName", "Username is already taken");
                return View(model);
            }

            // Check if email already exists
            var existingEmail = await _context.Users
                .FirstOrDefaultAsync(u => u.Email == model.Email);

            if (existingEmail != null)
            {
                ModelState.AddModelError("Email", "Email is already registered");
                return View(model);
            }

            // Create new user
            var user = new User
            {
                UserName = model.UserName,
                Email = model.Email,
                FullName = model.FullName,
                PasswordHash = model.Password,
                ProfileImageUrl = "/Content/images/default-avatar.png",
                Bio = "Hey there! I'm new to SocialHub.",
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            // Auto login after registration
            Session["CurrentUserId"] = user.UserId;
            Session["CurrentUserName"] = user.UserName;
            Session["CurrentUserFullName"] = user.FullName;

            TempData["Success"] = "Registration successful! Welcome to SocialHub.";
            return RedirectToAction("Index", "Home");
        }

        // GET: Accounts/Login
        [HttpGet]
        public ActionResult Login()
        {
            // Redirect if already logged in
            if (Session["CurrentUserId"] != null)
            {
                return RedirectToAction("Index", "Home");
            }
            return View();
        }

        // POST: Accounts/Login
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> Login(LoginVM model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            // Find user by email
            var user = await _context.Users
                .FirstOrDefaultAsync(u => u.Email == model.Email && u.IsActive);

            if (user == null)
            {
                ModelState.AddModelError("", "Invalid email or password");
                return View(model);
            }

            // Verify password
            if (model.Password != user.PasswordHash)
            {
                ModelState.AddModelError("", "Invalid email or password");
                return View(model);
            }

            // Update last login
            user.LastLoginAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            // Set session
            Session["CurrentUserId"] = user.UserId;
            Session["CurrentUserName"] = user.UserName;
            Session["CurrentUserFullName"] = user.FullName;

            // Handle remember me (optional - can be enhanced with cookies)
            if (model.RememberMe)
            {
                // Create persistent cookie
                HttpCookie userCookie = new HttpCookie("UserAuth");
                userCookie.Values["UserId"] = user.UserId.ToString();
                userCookie.Expires = DateTime.Now.AddDays(30);
                Response.Cookies.Add(userCookie);
            }

            TempData["Success"] = "Login successful!";
            return RedirectToAction("Index", "Home");
        }

        // GET: Accounts/Logout
        public ActionResult Logout()
        {
            // Clear session
            Session.Clear();
            Session.Abandon();

            // Clear cookies
            if (Request.Cookies["UserAuth"] != null)
            {
                HttpCookie userCookie = new HttpCookie("UserAuth");
                userCookie.Expires = DateTime.Now.AddDays(-1);
                Response.Cookies.Add(userCookie);
            }

            TempData["Success"] = "You have been logged out successfully.";
            return RedirectToAction("Login");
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