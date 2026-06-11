using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RideService.Data;
using RideService.Models;

namespace RideService.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class RidesController : ControllerBase
    {
        private readonly RideDbContext _context;

        public RidesController(RideDbContext context)
        {
            _context = context;
        }

        [HttpPost("order")]
        public async Task<IActionResult> OrderRide([FromBody] AcceptedRideOrderDto orderRideDto)
        {
            if (orderRideDto == null)
            {
                return BadRequest("OrderRideDto cannot be null.");
            }

            try
            {
                var ride = new Ride
                {
                    UserId = orderRideDto.UserId,
                    UserUsername = orderRideDto.UserUsername,
                    StartAddress = orderRideDto.StartAddress,
                    EndAddress = orderRideDto.EndAddress,
                    RideStatus = RideStatus.Ordered,
                    EstimatedCost = orderRideDto.EstimatedCost,
                    EstimatedTime = orderRideDto.EstimatedTime
                };

                _context.Rides.Add(ride);
                await _context.SaveChangesAsync();

                var result = new RideDetailsDto
                {
                    Id = ride.Id,
                    UserId = ride.UserId,
                    UserUsername = ride.UserUsername,
                    StartAddress = ride.StartAddress,
                    EndAddress = ride.EndAddress,
                    RideStatus = ride.RideStatus,
                    EstimatedCost = ride.EstimatedCost,
                    EstimatedTime = ride.EstimatedTime
                };

                return Ok(result);
            }
            catch (DbUpdateException dbEx)
            {
                Console.WriteLine($"Database update error: {dbEx.Message}");
                return StatusCode(500, "Failed to save the ride to the database.");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Unexpected error: {ex.Message}");
                return StatusCode(500, "An unexpected error occurred.");
            }
        }


        [HttpPost("estimate")]
        public async Task<IActionResult> GetEstimate(OrderRideDto orderRideDto)
        {
            var estimatedCost = CalculateEstimatedCost(orderRideDto.StartAddress, orderRideDto.EndAddress);
            var estimatedTime = CalculateEstimatedTime(orderRideDto.StartAddress, orderRideDto.EndAddress);

            var result = new RideDetailsDto
            {
                EstimatedCost = estimatedCost,
                EstimatedTime = estimatedTime,
                StartAddress = orderRideDto.StartAddress,
                EndAddress = orderRideDto.EndAddress
            };

            return Ok(result);
        }

        [HttpPost("accept")]
        public async Task<IActionResult> AcceptRide([FromBody] AcceptRideDto acceptRideDto)
        {
            if (acceptRideDto == null)
            {
                return BadRequest("AcceptRideDto cannot be null.");
            }

            try
            {
                var ride = await _context.Rides.FindAsync(acceptRideDto.RideId);
                if (ride == null)
                {
                    return NotFound($"Ride with ID {acceptRideDto.RideId} not found.");
                }

                ride.DriverEmail = acceptRideDto.DriverEmail;
                ride.DriverName = acceptRideDto.DriverName;
                ride.RideStatus = RideStatus.Accepted;

                await _context.SaveChangesAsync();

                var result = new RideDetailsDto
                {
                    Id = ride.Id,
                    UserId = ride.UserId,
                    DriverEmail = ride.DriverEmail,
                    DriverName = ride.DriverName,
                    StartAddress = ride.StartAddress,
                    EndAddress = ride.EndAddress,
                    RideStatus = ride.RideStatus,
                    EstimatedCost = ride.EstimatedCost,
                    EstimatedTime = ride.EstimatedTime
                };

                return Ok(result);
            }
            catch (DbUpdateException dbEx)
            {
                Console.WriteLine($"Database update error: {dbEx.Message}");
                return StatusCode(500, "Failed to update the ride in the database.");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Unexpected error: {ex.Message}");
                return StatusCode(500, "An unexpected error occurred.");
            }
        }


        [HttpPost("finish/{rideId}")]
        public async Task<IActionResult> FinishRide([FromBody] int rideId)
        {
            if (rideId <= 0)
            {
                return BadRequest("Invalid ride ID.");
            }

            try
            {
                var ride = await _context.Rides.FindAsync(rideId);
                if (ride == null)
                {
                    return NotFound($"Ride with ID {rideId} not found.");
                }

                ride.RideStatus = RideStatus.Finished;

                await _context.SaveChangesAsync();

                var result = new RideDetailsDto
                {
                    Id = ride.Id,
                    UserId = ride.UserId,
                    DriverEmail = ride.DriverEmail,
                    DriverName = ride.DriverName,
                    StartAddress = ride.StartAddress,
                    EndAddress = ride.EndAddress,
                    RideStatus = ride.RideStatus,
                    EstimatedCost = ride.EstimatedCost,
                    EstimatedTime = ride.EstimatedTime
                };

                return Ok(result);
            }
            catch (DbUpdateException dbEx)
            {
                Console.WriteLine($"Database update error: {dbEx.Message}");
                return StatusCode(500, "Failed to update the ride status in the database.");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Unexpected error: {ex.Message}");
                return StatusCode(500, "An unexpected error occurred.");
            }
        }


        [HttpGet("all")]
        public async Task<IActionResult> GetAllRides()
        {
            try
            {
                var rides = await _context.Rides.ToListAsync();

                var result = rides.Select(ride => new RideDetailsDto
                {
                    Id = ride.Id,
                    UserId = ride.UserId,
                    UserUsername = ride.UserUsername,
                    DriverEmail = ride.DriverEmail,
                    DriverName = ride.DriverName,
                    RideStatus = ride.RideStatus,
                    EstimatedCost = ride.EstimatedCost,
                    EstimatedTime = ride.EstimatedTime,
                    StartAddress = ride.StartAddress,
                    EndAddress = ride.EndAddress,
                    Rating = ride.Rating
                });

                return Ok(result);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error retrieving rides: {ex.Message}");
                return StatusCode(500, "An error occurred while retrieving the rides.");
            }
        }


        [HttpGet("status/{status}")]
        public async Task<IActionResult> GetRidesByStatus(RideStatus status)
        {
            try
            {
                var rides = await _context.Rides
                    .Where(ride => ride.RideStatus == status)
                    .ToListAsync();

                if (rides == null || !rides.Any())
                {
                    return NotFound("No rides found with the specified status.");
                }

                var result = rides.Select(ride => new RideDetailsDto
                {
                    Id = ride.Id,
                    UserId = ride.UserId,
                    UserUsername = ride.UserUsername,
                    DriverEmail = ride.DriverEmail,
                    DriverName = ride.DriverName,
                    RideStatus = ride.RideStatus,
                    EstimatedCost = ride.EstimatedCost,
                    EstimatedTime = ride.EstimatedTime,
                    StartAddress = ride.StartAddress,
                    EndAddress = ride.EndAddress,
                    Rating = ride.Rating
                });

                return Ok(result);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error retrieving rides by status: {ex.Message}");
                return StatusCode(500, "An error occurred while retrieving the rides.");
            }
        }



        [HttpGet("finished/user/{userId}")]
        public async Task<IActionResult> GetFinishedRidesByUserId(int userId)
        {
            if (userId <= 0)
            {
                return BadRequest("Invalid user ID.");
            }

            try
            {
                var finishedRides = await _context.Rides
                    .Where(ride => ride.UserId == userId && ride.RideStatus == RideStatus.Finished)
                    .ToListAsync();

                var result = finishedRides.Select(ride => new RideDetailsDto
                {
                    Id = ride.Id,
                    UserId = ride.UserId,
                    UserUsername = ride.UserUsername,
                    DriverEmail = ride.DriverEmail,
                    DriverName = ride.DriverName,
                    RideStatus = ride.RideStatus,
                    EstimatedCost = ride.EstimatedCost,
                    EstimatedTime = ride.EstimatedTime,
                    StartAddress = ride.StartAddress,
                    EndAddress = ride.EndAddress,
                    Rating = ride.Rating
                });

                return Ok(result);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error retrieving finished rides for user ID {userId}: {ex.Message}");
                return StatusCode(500, "An error occurred while retrieving finished rides for the user.");
            }
        }


        [HttpGet("finished/driver/{driverEmail}")]
        public async Task<IActionResult> GetFinishedRidesByDriverEmail(string driverEmail)
        {
            if (string.IsNullOrEmpty(driverEmail))
            {
                return BadRequest("Driver email cannot be null or empty.");
            }

            try
            {
                var finishedRides = await _context.Rides
                    .Where(ride => ride.DriverEmail == driverEmail && ride.RideStatus == RideStatus.Finished)
                    .ToListAsync();

                var result = finishedRides.Select(ride => new RideDetailsDto
                {
                    Id = ride.Id,
                    UserId = ride.UserId,
                    UserUsername = ride.UserUsername,
                    DriverEmail = ride.DriverEmail,
                    DriverName = ride.DriverName,
                    RideStatus = ride.RideStatus,
                    EstimatedCost = ride.EstimatedCost,
                    EstimatedTime = ride.EstimatedTime,
                    StartAddress = ride.StartAddress,
                    EndAddress = ride.EndAddress,
                    Rating = ride.Rating
                });

                return Ok(result);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error retrieving finished rides for driver email {driverEmail}: {ex.Message}");
                return StatusCode(500, "An error occurred while retrieving finished rides for the driver.");
            }
        }



        [HttpPost("rate")]
        public async Task<IActionResult> RateRide([FromBody] RateRideDto rateRideDto)
        {
            if (rateRideDto == null)
            {
                return BadRequest("RateRideDto cannot be null.");
            }

            try
            {
                var ride = await _context.Rides.FindAsync(rateRideDto.RideId);
                if (ride == null)
                {
                    return NotFound($"Ride with ID {rateRideDto.RideId} not found.");
                }

                // Validate rating
                if (rateRideDto.Rating < 0 || rateRideDto.Rating > 5)
                {
                    return BadRequest("Rating must be between 0 and 5.");
                }

                ride.Rating = rateRideDto.Rating;

                await _context.SaveChangesAsync();

                var result = new RideDetailsDto
                {
                    Id = ride.Id,
                    UserId = ride.UserId,
                    UserUsername = ride.UserUsername,
                    DriverName = ride.DriverName,
                    DriverEmail = ride.DriverEmail,
                    RideStatus = ride.RideStatus,
                    EstimatedCost = ride.EstimatedCost,
                    EstimatedTime = ride.EstimatedTime,
                    StartAddress = ride.StartAddress,
                    EndAddress = ride.EndAddress,
                    Rating = ride.Rating
                };

                return Ok(result);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error rating ride with ID {rateRideDto.RideId}: {ex.Message}");
                return StatusCode(500, "An error occurred while rating the ride.");
            }
        }


        private decimal CalculateEstimatedCost(string startAddress, string endAddress)
        {
            // Simulate distance-based cost calculation with random variability
            Random random = new Random();
            decimal baseCost = 10m; // Base cost for a ride
            decimal distanceFactor = random.Next(5, 20); // Random distance factor, e.g., 5 to 20 units
            decimal costPerUnitDistance = 2m; // Cost per unit distance

            decimal estimatedCost = baseCost + (distanceFactor * costPerUnitDistance);
            return Math.Round(estimatedCost, 2); // Round to 2 decimal places
        }


        private decimal CalculateEstimatedTime(string startAddress, string endAddress)
        {
            // Simulate time estimation with random variability
            Random random = new Random();
            decimal baseTime = 5m; // Base time for a ride in minutes
            decimal distanceFactor = random.Next(5, 20); // Random distance factor, e.g., 5 to 20 units
            decimal timePerUnitDistance = 1.5m; // Time per unit distance

            decimal estimatedTime = baseTime + (distanceFactor * timePerUnitDistance);
            return Math.Round(estimatedTime, 2); // Round to 2 decimal places
        }

    }
}
