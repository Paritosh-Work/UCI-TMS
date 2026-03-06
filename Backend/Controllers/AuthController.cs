using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using UCITMS;
using UCITMS.Data.IRepositories;
using UCITMS.Models;

namespace UCITMS.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly IUserInfoRepository _userInfoRepository;

        public AuthController(IUserInfoRepository userInfoRepository)
        {
            _userInfoRepository = userInfoRepository;
        }

        [AllowAnonymous]
        [HttpPost("login")]
        public IActionResult Login([FromBody] LoginRequest request)
        {
            try
            {
                if (string.IsNullOrEmpty(request.Email))
                {
                    return BadRequest(new { message = "Email is required" });
                }

                // Try to get user from database by email
                var dbUser = _userInfoRepository.GetuserbyEmail(request.Email);

                if (dbUser != null && dbUser.IsActive)
                {
                    // Set user session data
                    UserSession.StoreUserId(HttpContext, dbUser.UserID);
                    UserSession.StoreUserName(HttpContext, dbUser.Username);
                    UserSession.StoreUserEmail(HttpContext, dbUser.Email);
                    UserSession.StoreRoleIds(HttpContext, dbUser.RoleIDs);  //roleid according to redesign
                    UserSession.StoreEnvVar(HttpContext, dbUser.EnvVar);

                    return Ok(new
                    {
                        success = true,
                        message = "Login successful",
                        user = new
                        {
                            id = dbUser.UserID,
                            username = dbUser.Username,
                            email = dbUser.Email,
                            //roles = dbUser.RoleIDs
                        }
                    });
                }
                else
                {
                    //if unauthorised user tries to sign in
                    return StatusCode(StatusCodes.Status403Forbidden, new
                    {
                        success = false,
                        message = "Your account is inactive or not verified. Please contact admin."
                    });

                }
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Login failed", error = ex.Message });
            }
        }

        [AllowAnonymous]
        [HttpPost("logout")]
        public IActionResult Logout()
        {
            try
            {
                // Clear session data
                HttpContext.Session.Clear();

                return Ok(new
                {
                    success = true,
                    message = "Logout successful"
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Logout failed", error = ex.Message });
            }
        }

        [AllowAnonymous]
        [HttpGet("status")]
        public IActionResult GetStatus()
        {
            var userId = UserSession.GetUserId(HttpContext);
            var userName = UserSession.GetUserName(HttpContext);
            var userEmail = UserSession.GetUserEmail(HttpContext);
            var roleIds = UserSession.GetRoleIds(HttpContext);

            return Ok(new
            {
                isAuthenticated = userId.HasValue,
                user = userId.HasValue ? new
                {
                    id = userId.Value,
                    username = userName,
                    email = userEmail,
                    //roles = roleIds
                } : null
            });
        }

        private int GenerateTempUserId(string email)
        {
            // Generate a consistent temporary user ID based on email hash
            return Math.Abs(email.GetHashCode()) % 10000 + 1000;
        }
    }

    public class LoginRequest
    {
        public string Email { get; set; } = string.Empty;
        public string? Name { get; set; }
    }
}
