using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;
using Team_CAnchor.Models;
using Team_CAnchor.Models.Data;
using Microsoft.AspNetCore.Http;

namespace Team_CAnchor.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly FrieghtManagementContext _context;

        public HomeController(ILogger<HomeController> logger, FrieghtManagementContext context)
        {
            _logger = logger;
            _context = context;
        }

        // Default route
        public IActionResult Index()
        {
            return View();
        }

        // GET: User Profile
        public IActionResult User_Profile()
        {
            int? sessionUserId = HttpContext.Session.GetInt32("userId");

            if (sessionUserId == null)
            {
                return RedirectToAction("Login", "Auth");
            }

            var user = _context.Users.FirstOrDefault(u => u.userId == sessionUserId);

            if (user == null)
            {
                return NotFound();
            }

            // Crucial: Pass the role to ViewData so the View can decide which Layout to use
            // This prevents the "Welcome, Admin" header for Operations users
            ViewData["UserRole"] = user.Role;

            return View(user);
        }

        // GET: Edit Profile Form
        public IActionResult Edit_Profile()
        {
            int? sessionUserId = HttpContext.Session.GetInt32("userId");

            if (sessionUserId == null)
            {
                return RedirectToAction("Login", "Auth");
            }

            var user = _context.Users.FirstOrDefault(u => u.userId == sessionUserId);

            // Ensure Edit Profile also knows the role for layout consistency
            ViewData["UserRole"] = user?.Role;

            return View(user);
        }

        // POST: Update Profile
        [HttpPost]
        public IActionResult UpdateProfile(User updatedData)
        {
            var userInDb = _context.Users.Find(updatedData.userId);

            if (userInDb != null)
            {
                userInDb.CompanyName = updatedData.CompanyName;
                userInDb.Email = updatedData.Email;
                userInDb.Username = updatedData.Username;

                _context.SaveChanges();

                // Keep the success message dynamic based on the updated username
                TempData["Success"] = $"Profile updated for {userInDb.Username}!";
            }

            return RedirectToAction("User_Profile");
        }
        //not to save the cache of error page
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}