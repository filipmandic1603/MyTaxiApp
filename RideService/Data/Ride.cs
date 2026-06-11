namespace RideService.Data
{
    public class Ride
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public string UserUsername { get; set; }
        public string? DriverEmail { get; set; }
        public string? DriverName { get; set; }
        public RideStatus RideStatus { get; set; }
        public decimal EstimatedCost { get; set; }
        public decimal EstimatedTime { get; set; }
        public string StartAddress { get; set; }
        public string EndAddress { get; set; }
        public int? Rating { get; set; }

    }
}
