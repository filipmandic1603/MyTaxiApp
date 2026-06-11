namespace UserService.Data
{
    public class User
    {
        public int Id { get; set; }
        public string UserName { get; set; }
        public string Email { get; set; }
        public string PasswordHash { get; set; }
        public string FirstName { get; set; }
        public string LastName { get; set; }
        public DateTime DateOfBirth { get; set; }
        public string Address { get; set; }
        public string ProfilePictureUrl { get; set; } 
        public UserType UserType { get; set; } 
        public VerificationStatus VerificationStatus { get; set; } 
        public bool isBlocked { get; set; }

    }
}
