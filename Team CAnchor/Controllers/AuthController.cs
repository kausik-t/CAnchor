using Team_CAnchor.Models;
using Team_CAnchor.Models.Data;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace Frieght_Contract_Management.Controllers
{
    public class AuthController : Controller
    {
        private readonly FrieghtManagementContext _context;
        private readonly IHttpClientFactory _clientFactory;
        public AuthController(FrieghtManagementContext context, IHttpClientFactory clientFactory)
        {
            _context = context;
            _clientFactory = clientFactory;
        }

        [HttpGet]
        public IActionResult Login()
        {
            return View();
        }

        // LOGIN - ASYNCHRONOUS API INTEGRATION

        [HttpPost]
        public async Task<IActionResult> Login(string Username, string Password, string Role)
        {
            var loginRequest = new { Username = Username, Password = Password, Role = Role };//login request stores all these
            var jsonPayload = JsonSerializer.Serialize(loginRequest);
            var content = new StringContent(jsonPayload, Encoding.UTF8, "application/json");
            var client = _clientFactory.CreateClient();

            try
            {
                // Use port 7078 from your Swagger UI
                var response = await client.PostAsync("https://localhost:7078/api/AuthApi/login", content);
                if (response.IsSuccessStatusCode)
                {
                    var responseData = await response.Content.ReadAsStringAsync();
                    var user = JsonSerializer.Deserialize<User>(responseData, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

                    // Store details in session

                    HttpContext.Session.SetInt32("userId", user.userId);
                    HttpContext.Session.SetString("username", user.Username);
                    HttpContext.Session.SetString("role", user.Role);

                    // Redirect based on role

                    return user.Role switch
                    {
                        "Admin" => RedirectToAction("Dashboard", "Admin"),
                        "Client" => RedirectToAction("ClientDashboard", "Client"),
                        "Legal" => RedirectToAction("Dashboard", "Legal"),
                        "Operations" => RedirectToAction("OpsDashboard", "Ops"),

                        _ => RedirectToAction("Index", "Home")
                    };
                }

            }
            catch (Exception ex)
            {
                ViewBag.Error = "Connection Error: " + ex.Message;
                return View();
            }
            ViewBag.Error = "Invalid Login Attempt. Please check your credentials and Role.";
            return View();

        }

        // REGISTER - LOCAL DATABASE ACCESS

        [HttpGet]
        public IActionResult Register()

        {
            return View();
        }

        [HttpPost]

        public IActionResult Register(User user)

        {

            user.Role = "Client";// Force Role to be "Client" only

            user.CreatedDate = System.DateTime.Now;

            // Clear Role validation errors for programmatic setting

            ModelState.Remove("Role");

            if (ModelState.IsValid)

            {
                // HASHING: Generate hash before saving directly to DB

                user.Password = BCrypt.Net.BCrypt.HashPassword(user.Password);

                _context.Users.Add(user);

                _context.SaveChanges();

                return RedirectToAction("Login");
            }
            return View(user);
        }

        // FIX: Explicitly add HttpGet to match the browser request

        [HttpGet]
        [HttpPost]

        public IActionResult Logout()

        {
            HttpContext.Session.Clear();

            return RedirectToAction("Login", "Auth");

        }
    }
}
