using Envygram_API.DTOs;
using Envygram_API.models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.BearerToken;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;


[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly SignInManager<User> _signInManager;
    private readonly UserManager<User> _userManager;
    private readonly IOptionsMonitor<BearerTokenOptions> _bearerTokenOptions;

    public AuthController(
      SignInManager<User> signInManager,
      UserManager<User> userManager,
      IOptionsMonitor<BearerTokenOptions> optionsMonitor
      )
    {
        _signInManager = signInManager;
        _userManager = userManager;
        _bearerTokenOptions = optionsMonitor;
    }

    [Authorize]
    [HttpGet("me")]
    public async Task<IActionResult> GetCurrentUser()
    {
        var user = await _userManager.GetUserAsync(User);

        if (user == null)
            return Unauthorized();

        var userDto = new UserProfileDto
        {
            Id = user.Id,
            UserName = user.UserName,
            Email = user.Email,
            FirstName = user.FirstName,
            LastName = user.LastName,
            ProfilePicture = user.ProfilePicture,
            CoverPicture = user.CoverPicture,
            WorksAt = user.WorksAt,
            RelationshipStatus = user.RelationshipStatus,
            LivesIn = user.LivesIn,
            Country = user.Country,
            Occupation = user.Occupation
        };

        return Ok(userDto);
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register(RegisterRequest request)
    {
        // 1. Create the new user
        var user = new User
        {
            UserName = request.Username,
            Email = request.Email,
            FirstName = request.FirstName,
            LastName = request.LastName
        };

        // 2. Save the user to the database
        var result = await _userManager.CreateAsync(
            user,
            request.Password
        );

        if (!result.Succeeded)
        {
            return BadRequest(result.Errors);
        }

        // 3. Assign the default User role
        var roleResult = await _userManager.AddToRoleAsync(
            user,
            "User"
        );

        if (!roleResult.Succeeded)
        {
            // Roll back account creation if role assignment fails
            await _userManager.DeleteAsync(user);

            return StatusCode(500, new
            {
                message = "Failed to assign default user role."
            });
        }

        // 4. Configure Identity to issue bearer tokens
        _signInManager.AuthenticationScheme =
            IdentityConstants.BearerScheme;

        // 5. Sign in the newly registered user
        await _signInManager.SignInAsync(
            user,
            isPersistent: false
        );

        // 6. Return the Identity token response
        return new EmptyResult();
    }


    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginRequest request)
    {
        // 1. Find user
        var user = await _userManager.FindByNameAsync(request.Username);

        if (user == null)
        {
            return Unauthorized(new
            {
                message = "Invalid username or password"
            });
        }

        // 2. Validate password and apply Identity lockout checks
        var result = await _signInManager.CheckPasswordSignInAsync(
            user,
            request.Password,
            lockoutOnFailure: true
        );

        if (!result.Succeeded)
        {
            return Unauthorized(new
            {
                message = "Invalid username or password"
            });
        }

        // 3. Generate the authenticated user's claims
        var principal = await _signInManager.CreateUserPrincipalAsync(user);

        // 4. Get Identity bearer token options
        var scheme = IdentityConstants.BearerScheme;
        var options = _bearerTokenOptions.Get(scheme);

        var now = DateTimeOffset.UtcNow;

        // 5. Generate access token
        var accessProperties = new AuthenticationProperties
        {
            ExpiresUtc = now.Add(options.BearerTokenExpiration)
        };

        var accessTicket = new AuthenticationTicket(
            principal,
            accessProperties,
            $"{scheme}:AccessToken"
        );

        var accessToken = options.BearerTokenProtector.Protect(accessTicket);

        // 6. Generate refresh token
        var refreshProperties = new AuthenticationProperties
        {
            ExpiresUtc = now.Add(options.RefreshTokenExpiration)
        };

        var refreshTicket = new AuthenticationTicket(
            principal,
            refreshProperties,
            $"{scheme}:RefreshToken"
        );

        var refreshToken = options.RefreshTokenProtector.Protect(refreshTicket);

        // 7. Build response
        var response = new LoginResponseDto
        {
            AccessToken = accessToken,
            Expiresin = 3600,
            RefreshToken = refreshToken,

            User = new UserProfileDto
            {
                Id = user.Id,
                UserName = user.UserName ?? string.Empty,
                Email = user.Email ?? string.Empty,

                FirstName = user.FirstName,
                LastName = user.LastName,

                ProfilePicture = user.ProfilePicture,
                CoverPicture = user.CoverPicture,
                WorksAt = user.WorksAt,
                RelationshipStatus = user.RelationshipStatus,
                LivesIn = user.LivesIn,
                Country = user.Country,
                Occupation = user.Occupation 
            }
        };

        return Ok(response);
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        await _signInManager.SignOutAsync();

        return Ok(new
        {
            message = "Logged out successfully"
        });
    }
}