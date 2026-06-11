using RideService.Data;

namespace RideService.Models
{
    public class OrderRideDto
    {
        public int UserId { get; set; }
        public string StartAddress { get; set; }
        public string EndAddress { get; set; }
    }

    public class AcceptedRideOrderDto
    {
        public int UserId { get; set; }
        public string UserUsername { get; set; }
        public string StartAddress { get; set; }
        public string EndAddress { get; set; }
        public decimal EstimatedCost { get; set; }
        public decimal EstimatedTime { get; set; }
    }
    public class RideDetailsDto
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public string UserUsername { get; set; }
        public string DriverEmail { get; set; }
        public string DriverName { get; set; }
        public RideStatus RideStatus { get; set; }
        public decimal EstimatedCost { get; set; }
        public decimal EstimatedTime { get; set; }
        public string StartAddress { get; set; }
        public string EndAddress { get; set; }
        public int? Rating { get; set; }
    }

    public class AcceptRideDto
    {
        public int RideId { get; set; }
        public string DriverEmail { get; set; }
        public string DriverName { get; set; }
    }

    public class RateRideDto
    {
        public int RideId { get; set; }
        public int Rating { get; set; }
    }

    public class OrderedRideDetails
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public string UserUsername { get; set; }
        public decimal EstimatedCost { get; set; }
        public decimal EstimatedTime { get; set; }
        public string StartAddress { get; set; }
        public string EndAddress { get; set; }
    }
}
