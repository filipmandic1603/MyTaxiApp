using Microsoft.AspNetCore.Cryptography.KeyDerivation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;
using System.Net.Mail;
using System.Net;
using System.Security.Cryptography;
using UserService.Data;
using UserService.Models;

[Route("api/[controller]")]
[ApiController]
public class UserController : ControllerBase
{
    private readonly UserDbContext _context;

    public UserController(UserDbContext context)
    {
        _context = context;
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] UserDTO userDto)
    {
        if (userDto == null)
        {
            return BadRequest("User data cannot be null.");
        }

        try
        {
            var existingUser = await _context.Users
                .Where(u => u.Email == userDto.Email)
                .FirstOrDefaultAsync();

            if (existingUser != null)
            {
                return BadRequest("Email is already in use.");
            }

            var hashedPassword = HashPassword(userDto.Password);

            var user = new User
            {
                UserName = userDto.UserName,
                Email = userDto.Email,
                PasswordHash = hashedPassword,
                FirstName = userDto.FirstName,
                LastName = userDto.LastName,
                DateOfBirth = userDto.DateOfBirth,
                Address = userDto.Address,
                ProfilePictureUrl = userDto.ProfilePicture,
                UserType = userDto.UserType,
                VerificationStatus = userDto.UserType == UserType.Driver ? VerificationStatus.Pending : VerificationStatus.Approved,
                isBlocked = false
            };

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            return Ok(new { user.Id });
        }
        catch (Exception ex)
        {
            return StatusCode(500, $"An error occurred while registering the user: {ex.Message}");
        }
    }


    [HttpGet("{email}")]
    public async Task<IActionResult> GetUserByEmail(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return BadRequest("Email cannot be null or empty.");
        }

        try
        {
            var user = await _context.Users
                .FromSqlRaw("SELECT * FROM Users WHERE Email = {0}", email)
                .FirstOrDefaultAsync();

            if (user == null)
            {
                return NotFound($"User with email '{email}' not found.");
            }
            var response = new LoginResponseDTO
            {
                UserName = user.UserName,
                Email = user.Email,
                FirstName = user.FirstName,
                LastName = user.LastName,
                DateOfBirth = user.DateOfBirth,
                Address = user.Address,
                ProfilePictureUrl = user.ProfilePictureUrl,
                UserType = user.UserType,
                VerificationStatus = user.VerificationStatus,
                isBlocked = user.isBlocked
            };

            return Ok(response);
        }
        catch (Exception ex)
        {
            return StatusCode(500, $"An error occurred while fetching the user: {ex.Message}");
        }
    }


    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginDTO loginDto)
    {
        if (loginDto == null)
        {
            return BadRequest("Login data cannot be null.");
        }

        try
        {
            var user = await _context.Users
                .Where(u => u.Email == loginDto.Email)
                .FirstOrDefaultAsync();

            if (user == null || !VerifyPassword(loginDto.Password, user.PasswordHash))
            {
                return Unauthorized("Invalid credentials.");
            }

            var response = new LoginResponseDTO
            {
                Id = user.Id,
                UserName = user.UserName,
                Email = user.Email,
                FirstName = user.FirstName,
                LastName = user.LastName,
                DateOfBirth = user.DateOfBirth,
                Address = user.Address,
                ProfilePictureUrl = user.ProfilePictureUrl,
                UserType = user.UserType,
                VerificationStatus = user.VerificationStatus,
                isBlocked = user.isBlocked
            };


            return Ok(new {response});
        }
        catch (Exception ex)
        {
            return StatusCode(500, $"An error occurred while logging in: {ex.Message}");
        }
    }


    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateProfile(int id, [FromBody] UpdateProfileDTO updateProfileDto)
    {
        if (updateProfileDto == null)
        {
            return BadRequest("Update data cannot be null.");
        }

        try
        {
            var user = await _context.Users.FindAsync(id);

            if (user == null)
            {
                return NotFound($"User with ID {id} not found.");
            }

            user.UserName = updateProfileDto.UserName ?? user.UserName;
            user.FirstName = updateProfileDto.FirstName ?? user.FirstName;
            user.LastName = updateProfileDto.LastName ?? user.LastName;
            user.DateOfBirth = updateProfileDto.DateOfBirth ?? user.DateOfBirth;
            user.Address = updateProfileDto.Address ?? user.Address;

            _context.Users.Update(user);
            await _context.SaveChangesAsync();

            var response = new LoginResponseDTO
            {
                Id = user.Id,
                UserName = user.UserName,
                Email = user.Email,
                FirstName = user.FirstName,
                LastName = user.LastName,
                DateOfBirth = user.DateOfBirth,
                Address = user.Address,
                ProfilePictureUrl = user.ProfilePictureUrl,
                UserType = user.UserType,
                VerificationStatus = user.VerificationStatus,
                isBlocked = user.isBlocked
            };

            return Ok(response);
        }
        catch (Exception ex)
        {
            return StatusCode(500, $"An error occurred while updating the profile: {ex.Message}");
        }
    }

    [HttpGet("drivers")]
    public async Task<IActionResult> GetAllDrivers()
    {
        try
        {
            var drivers = await _context.Users
                .Where(u => u.UserType == UserType.Driver)
                .Select(u => new LoginResponseDTO
                {
                    Id = u.Id,
                    UserName = u.UserName,
                    Email = u.Email,
                    FirstName = u.FirstName,
                    LastName = u.LastName,
                    DateOfBirth = u.DateOfBirth,
                    Address = u.Address,
                    ProfilePictureUrl = u.ProfilePictureUrl,
                    UserType = u.UserType,
                    VerificationStatus = u.VerificationStatus,
                    isBlocked = u.isBlocked
                })
                .ToListAsync();

            if (drivers == null || drivers.Count == 0)
            {
                return NotFound("No drivers found.");
            }

            return Ok(drivers);
        }
        catch (Exception ex)
        {
            return StatusCode(500, $"An error occurred while fetching drivers: {ex.Message}");
        }
    }


    [HttpPost("verify")]
    public async Task<IActionResult> UpdateDriverVerificationStatus([FromBody] DriverVerificationDTO dto)
    {
        try
        {
            var driver = await _context.Users.FindAsync(dto.DriverId);
            if (driver == null || driver.UserType != UserType.Driver)
            {
                return NotFound("Driver not found or user is not a driver.");
            }
            string subject;
            string body;

            if (dto.Status == VerificationStatus.Approved)
            {
                driver.VerificationStatus = VerificationStatus.Approved;
                subject = "Verification Approved";
                body = "Congratulations! Your account has been verified and is now active.";
                // SendVerificationEmail(driver.Email, true);
            }
            else if (dto.Status == VerificationStatus.Rejected)
            {
                driver.VerificationStatus = VerificationStatus.Rejected;
                subject = "Verification Rejected";
                body = "We regret to inform you that your account verification has been rejected. Please contact support for more information.";
                // SendVerificationEmail(driver.Email, false);
            }
            else
            {
                return BadRequest("Invalid verification status.");
            }
            SendEmail(driver.Email, subject, body);

            _context.Users.Update(driver);
            await _context.SaveChangesAsync();

            return Ok("Driver verification status updated successfully.");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error updating driver verification status: {ex.Message}");
            return StatusCode(500, "An error occurred while updating the driver verification status.");
        }
    }


    [HttpPost("block")]
    public async Task<IActionResult> BlockUnblockDriver([FromBody] DriverBlockDTO dto)
    {
        try
        {
            var driver = await _context.Users.FindAsync(dto.DriverId);
            if (driver == null || driver.UserType != UserType.Driver)
            {
                return NotFound("Driver not found or user is not a driver.");
            }

            driver.isBlocked = dto.BlockStatus;

            _context.Users.Update(driver);
            await _context.SaveChangesAsync();

            return Ok("Driver block status updated successfully.");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error updating driver block status: {ex.Message}");
            return StatusCode(500, "An error occurred while updating the driver block status.");
        }
    }

    [HttpPut("{id}/update-profile-image")]
    public async Task<IActionResult> UpdateProfileImage(int id, [FromForm] IFormFile profileImage)
    {
        if (profileImage == null)
        {
            return BadRequest("Image data cannot be null.");
        }

        try
        {
            var user = await _context.Users.FindAsync(id);

            if (user == null)
            {
                return NotFound($"User with ID {id} not found.");
            }

            // Get the current directory and navigate to GatewayService directory
            var currentDirectory = Directory.GetCurrentDirectory();
            var parentDirectory = Directory.GetParent(currentDirectory).FullName;
            var gatewayServiceDirectory = Path.Combine(parentDirectory, "GatewayService", "wwwroot", "profile_images");

            // Ensure the directory exists
            if (!Directory.Exists(gatewayServiceDirectory))
            {
                Directory.CreateDirectory(gatewayServiceDirectory);
            }

            // Generate a unique file name for the image
            var fileName = $"{Guid.NewGuid()}{Path.GetExtension(profileImage.FileName)}";
            var filePath = Path.Combine(gatewayServiceDirectory, fileName);

            // Save the file locally
            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await profileImage.CopyToAsync(stream);
            }

            // Update the user entity with the new image URL
            user.ProfilePictureUrl = $"/profile_images/{fileName}";

            _context.Users.Update(user);
            await _context.SaveChangesAsync();

            var response = new LoginResponseDTO
            {
                Id = user.Id,
                UserName = user.UserName,
                Email = user.Email,
                FirstName = user.FirstName,
                LastName = user.LastName,
                DateOfBirth = user.DateOfBirth,
                Address = user.Address,
                ProfilePictureUrl = user.ProfilePictureUrl,
                UserType = user.UserType,
                VerificationStatus = user.VerificationStatus,
                isBlocked = user.isBlocked
            };

            return Ok(response);
        }
        catch (Exception ex)
        {
            return StatusCode(500, $"An error occurred while updating the profile image: {ex.Message}");
        }
    }






    private string HashPassword(string password)
    {

        using (var hmac = new HMACSHA256())
        {
            var salt = hmac.Key;
            var hash = KeyDerivation.Pbkdf2(
                password,
                salt,
                KeyDerivationPrf.HMACSHA256,
                10000,
                256 / 8);

            return Convert.ToBase64String(salt) + ":" + Convert.ToBase64String(hash);
        }
    }

    private bool VerifyPassword(string password, string storedHash)
    {
        var parts = storedHash.Split(':');
        if (parts.Length != 2)
        {
            throw new InvalidOperationException("Invalid hash format.");
        }

        var salt = Convert.FromBase64String(parts[0]);
        var storedHashBytes = Convert.FromBase64String(parts[1]);

        using (var hmac = new HMACSHA256(salt))
        {
            var hash = KeyDerivation.Pbkdf2(
                password,
                salt,
                KeyDerivationPrf.HMACSHA256,
                10000,
                256 / 8);

            return hash.SequenceEqual(storedHashBytes);
        }
    }

    private void SendEmail(string email, string subject, string body)
    {
        var smtpClient = new SmtpClient("sandbox.smtp.mailtrap.io")
        {
            Port = 2525, 
            Credentials = new NetworkCredential("5be2775808a469", "43473e791a2af5"),
            EnableSsl = false,
        };

        try
        {
            smtpClient.Send("admin@gmail.com", email, subject, body); 
            Trace.TraceInformation($"Email sent to {email}: {subject} - {body}");
        }
        catch (Exception ex)
        {
            Trace.TraceError("Failed to send email. Error: " + ex.Message);
        }
    }

    [HttpGet("/images{fileName}")]
    public IActionResult TestImage(string fileName)
    {
        var filePath = Path.Combine("wwwroot", "profile_images", fileName);
        if (System.IO.File.Exists(filePath))
        {
            var fileStream = new FileStream(filePath, FileMode.Open);
            return File(fileStream, "image/jpg"); // Ensure correct MIME type
        }
        else
        {
            return NotFound();
        }
    }


}
