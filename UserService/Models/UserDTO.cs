using UserService.Data;

namespace UserService.Models
{
    public class UserDTO
    {
        public string UserName { get; set; }
        public string Email { get; set; }
        public string Password { get; set; }
        public string FirstName { get; set; }
        public string LastName { get; set; }
        public DateTime DateOfBirth { get; set; }
        public string Address { get; set; }
        public string ProfilePicture { get; set; } 
        public UserType UserType { get; set; }
        public VerificationStatus VerificationStatus { get; set; }
    }

    public class DriverVerificationDTO
    {
        public int DriverId { get; set; }
        public VerificationStatus Status { get; set; }
    }

    public class DriverBlockDTO
    {
        public int DriverId { get; set; }
        public bool BlockStatus { get; set; }
    }

    public class UploadImageDTO
    {
        public int UserId { get; set; }
        public IFormFile File { get; set; }
    }

    public class UpdateProfileImageDTO
    {
        public IFormFile ProfilePicture { get; set; }
    }

}
