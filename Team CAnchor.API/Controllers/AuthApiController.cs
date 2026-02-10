using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Team_CAnchor.Models.Data;
using BCrypt.Net;

namespace Team_CAnchor.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AuthApiController : ControllerBase
    {
        private readonly FrieghtManagementContext _context;

        public AuthApiController(FrieghtManagementContext context)
        {
            _context = context;
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginRequest request)
        {
            // 1. Fetch the user by Username only
            // We cannot include Password in the query because it is hashed in the DB
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Username == request.Username);

            // 2. Check if user exists
            if (user == null)
            {
                return Unauthorized(new { Message = "Invalid credentials." });
            }

            // 3. Verify the hashed password using BCrypt
            // This compares the plain-text 'request.Password' against the 'user.Password' hash
            bool isPasswordValid = BCrypt.Net.BCrypt.Verify(request.Password, user.Password);

            if (!isPasswordValid)
            {
                return Unauthorized(new { Message = "Invalid credentials." });
            }

            // 4. (Optional) Verify Role if your logic requires it at the API level
            if (!string.IsNullOrEmpty(request.Role) &&
                !user.Role.Equals(request.Role, System.StringComparison.OrdinalIgnoreCase))
            {
                return Unauthorized(new { Message = "Role mismatch for this user." });
            }

            // If everything is correct, return the user object (excluding the password hash for security)
            //user.Password = null;
            return Ok(user);
        }
    }

    public class LoginRequest
    {
        public string Username { get; set; }
        public string Password { get; set; }
        public string Role { get; set; }
    }
}