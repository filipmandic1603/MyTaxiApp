namespace GatewayService
{
    public enum RideStatus
    {
        Ordered,
        Accepted,
        Finished,
        Cancelled
    }
    public enum UserType
    {
        Admin,
        User,
        Driver
    }

    public enum VerificationStatus
    {
        Pending,
        Approved,
        Rejected
    }
}
