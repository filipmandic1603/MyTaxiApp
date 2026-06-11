using GatewayService.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.IdentityModel.Tokens;
using Microsoft.ServiceFabric.Services.Client;
using Microsoft.ServiceFabric.Services.Remoting.Client;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Fabric;
using System.IdentityModel.Tokens.Jwt;
using System.Net.Http;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;

namespace GatewayService.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class GatewayController : ControllerBase
    {
        private readonly HttpClient _httpClient;
        private readonly IHubContext<RideNotificationHub> _hubContext;

        public GatewayController(IHubContext<RideNotificationHub> hubContext)
        {
            _httpClient = new HttpClient();
            _hubContext = hubContext;
        }

        private async Task<string> ResolveServiceEndpointAsync(Uri serviceName, ServicePartitionKey partitionKey)
        {
            var resolver = ServicePartitionResolver.GetDefault();
            var resolvedServicePartition = await resolver.ResolveAsync(serviceName, partitionKey, CancellationToken.None);

            // Extract the endpoint from the resolved service partition
            var endpointJson = JObject.Parse(resolvedServicePartition.Endpoints
                .Select(e => e.Address)
                .FirstOrDefault());

            // Extract the endpoint path from the JSON
            var endpointAddress = endpointJson["Endpoints"]?[""]?.ToString();

            if (string.IsNullOrEmpty(endpointAddress))
            {
                throw new Exception($"HTTP endpoint not found for service {serviceName}");
            }

            return endpointAddress;
        }

        [HttpPost("users/register")]
        public async Task<IActionResult> RegisterUser([FromBody] UserDTO registerUserDto)
        {
            var userServiceEndpoint = await ResolveServiceEndpointAsync(new Uri("fabric:/MyTaxiApp/UserService"), new ServicePartitionKey(0));
            var content = new StringContent(JsonConvert.SerializeObject(registerUserDto), Encoding.UTF8, "application/json");
            var response = await _httpClient.PostAsync($"{userServiceEndpoint}/api/User/register", content);

            if (!response.IsSuccessStatusCode)
            {
                return StatusCode((int)response.StatusCode, response.ReasonPhrase);
            }

            var responseBody = await response.Content.ReadAsStringAsync();
            return Content(responseBody, "application/json");
        }

        [HttpPost("users/login")]
        public async Task<IActionResult> LoginUser([FromBody] LoginDTO loginUserDto)
        {
            var userServiceEndpoint = await ResolveServiceEndpointAsync(new Uri("fabric:/MyTaxiApp/UserService"), new ServicePartitionKey(0));
            var content = new StringContent(JsonConvert.SerializeObject(loginUserDto), Encoding.UTF8, "application/json");
            var response = await _httpClient.PostAsync($"{userServiceEndpoint}/api/User/login", content);

            if (!response.IsSuccessStatusCode)
            {
                return StatusCode((int)response.StatusCode, response.ReasonPhrase);
            }

            var responseBody = await response.Content.ReadAsStringAsync();

            var userResponseWrapper = JsonConvert.DeserializeObject<UserResponseWrapper>(responseBody);

            if (userResponseWrapper == null || userResponseWrapper.Response == null)
            {
                return StatusCode(500, "Failed to deserialize user object.");
            }

            var user = userResponseWrapper.Response;

            var tokenHandler = new JwtSecurityTokenHandler();
            var key = Encoding.UTF8.GetBytes("FinaleZvezdeGranda2011DusanSvilar");

            var tokenDescriptor = new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity(new[]
                {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Email, user.Email),
        }),
                Expires = DateTime.UtcNow.AddHours(2),
                Issuer = "http://localhost:8352",
                Audience = "http://localhost:5173",
                SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(key), SecurityAlgorithms.HmacSha256Signature)
            };

            var token = tokenHandler.CreateToken(tokenDescriptor);
            var tokenString = tokenHandler.WriteToken(token);

            return Ok(new { Token = tokenString, User = user });
        }


        [Authorize]
        [HttpPut("users/{id}")]
        public async Task<IActionResult> UpdateProfile(int id, [FromBody] UpdateProfileDTO updateProfileDto)
        {
            var userServiceEndpoint = await ResolveServiceEndpointAsync(new Uri("fabric:/MyTaxiApp/UserService"), new ServicePartitionKey(0));

            if (userServiceEndpoint == null)
            {
                return StatusCode(500, "User service endpoint could not be resolved.");
            }

            var requestUrl = $"{userServiceEndpoint}/api/User/{id}"; 
            var content = new StringContent(JsonConvert.SerializeObject(updateProfileDto), Encoding.UTF8, "application/json");

            var response = await _httpClient.PutAsync(requestUrl, content);

            if (response.IsSuccessStatusCode)
            {
                var responseData = await response.Content.ReadAsStringAsync();
                return Ok(responseData);
            }
            else
            {
                return StatusCode((int)response.StatusCode, "Failed to update user profile.");
            }
        }
        [Authorize]
        [HttpGet("users/{email}")]
        public async Task<IActionResult> GetUser(string email)
        {
            var userServiceEndpoint = await ResolveServiceEndpointAsync(new Uri("fabric:/MyTaxiApp/UserService"), new ServicePartitionKey(0));
            var response = await _httpClient.GetAsync($"{userServiceEndpoint}/api/User/{email}");

            if (!response.IsSuccessStatusCode)
            {
                return StatusCode((int)response.StatusCode, response.ReasonPhrase);
            }

            var content = await response.Content.ReadAsStringAsync();
            return Content(content, "application/json");
        }


        [Authorize]
        [HttpPut("users/{id}/update-profile-image")]
        public async Task<IActionResult> UpdateProfileImage(int id, [FromForm] IFormFile profileImage)
        {
            var userServiceEndpoint = await ResolveServiceEndpointAsync(new Uri("fabric:/MyTaxiApp/UserService"), new ServicePartitionKey(0));

            if (userServiceEndpoint == null)
            {
                return StatusCode(500, "User service endpoint could not be resolved.");
            }

            var requestUrl = $"{userServiceEndpoint}/api/User/{id}/update-profile-image";
            var formData = new MultipartFormDataContent();
            var fileContent = new StreamContent(profileImage.OpenReadStream());
            fileContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue(profileImage.ContentType);
            formData.Add(fileContent, "profileImage", profileImage.FileName);

            var response = await _httpClient.PutAsync(requestUrl, formData);

            if (response.IsSuccessStatusCode)
            {
                var responseData = await response.Content.ReadAsStringAsync();
                return Ok(responseData);
            }
            else
            {
                return StatusCode((int)response.StatusCode, "Failed to update user profile.");
            }
        }


        [Authorize]
        [HttpGet("users/drivers")]
        public async Task<IActionResult> GetDrivers()
        {
            var userServiceEndpoint = await ResolveServiceEndpointAsync(new Uri("fabric:/MyTaxiApp/UserService"), new ServicePartitionKey(0));
            var response = await _httpClient.GetAsync($"{userServiceEndpoint}/api/User/drivers");

            if (!response.IsSuccessStatusCode)
            {
                return StatusCode((int)response.StatusCode, response.ReasonPhrase);
            }

            var content = await response.Content.ReadAsStringAsync();
            return Content(content, "application/json");
        }

        [Authorize]
        [HttpPost("rides/order")]
        public async Task<IActionResult> OrderRide([FromBody] AcceptedRideOrderDto orderRideDto)
        {
            var rideServiceEndpoint = await ResolveServiceEndpointAsync(new Uri("fabric:/MyTaxiApp/RideService"), new ServicePartitionKey(0));
            var content = new StringContent(JsonConvert.SerializeObject(orderRideDto), Encoding.UTF8, "application/json");
            var response = await _httpClient.PostAsync($"{rideServiceEndpoint}/api/Rides/order", content);

            if (!response.IsSuccessStatusCode)
            {
                return StatusCode((int)response.StatusCode, response.ReasonPhrase);
            }

            var responseBody = await response.Content.ReadAsStringAsync();
            await _hubContext.Clients.All.SendAsync("RideOrdered", "New ride ordered");
            return Content(responseBody, "application/json");
        }

        [Authorize]
        [HttpPost("rides/estimate")]
        public async Task<IActionResult> GetEstimate([FromBody] OrderRideDto orderRideDto)
        {
            var rideServiceEndpoint = await ResolveServiceEndpointAsync(new Uri("fabric:/MyTaxiApp/RideService"), new ServicePartitionKey(0));
            var content = new StringContent(JsonConvert.SerializeObject(orderRideDto), Encoding.UTF8, "application/json");
            var response = await _httpClient.PostAsync($"{rideServiceEndpoint}/api/Rides/estimate", content);

            if (!response.IsSuccessStatusCode)
            {
                return StatusCode((int)response.StatusCode, response.ReasonPhrase);
            }

            var responseBody = await response.Content.ReadAsStringAsync();
            return Content(responseBody, "application/json");
        }

        [Authorize]
        [HttpPost("rides/accept")]
        public async Task<IActionResult> AcceptRide([FromBody] AcceptRideDto acceptRideDto)
        {
            var rideServiceEndpoint = await ResolveServiceEndpointAsync(new Uri("fabric:/MyTaxiApp/RideService"), new ServicePartitionKey(0));
            var content = new StringContent(JsonConvert.SerializeObject(acceptRideDto), Encoding.UTF8, "application/json");
            var response = await _httpClient.PostAsync($"{rideServiceEndpoint}/api/Rides/accept", content);

            if (!response.IsSuccessStatusCode)
            {
                return StatusCode((int)response.StatusCode, response.ReasonPhrase);
            }

            var responseBody = await response.Content.ReadAsStringAsync();
            var rideDetails = JsonConvert.DeserializeObject<RideDetailsDto>(responseBody);

            // Notify the user via SignalR
            await _hubContext.Clients.All.SendAsync("RideAccepted", $"Your ride from {rideDetails.StartAddress} to {rideDetails.EndAddress} has been accepted by {rideDetails.DriverName}.");
            return Content(responseBody, "application/json");
        }

        [Authorize]
        [HttpPost("rides/finish/{rideId}")]
        public async Task<IActionResult> FinishRide(int rideId)
        {
            var rideServiceEndpoint = await ResolveServiceEndpointAsync(new Uri("fabric:/MyTaxiApp/RideService"), new ServicePartitionKey(0));
            var content = new StringContent(JsonConvert.SerializeObject(rideId), Encoding.UTF8, "application/json");
            var response = await _httpClient.PostAsync($"{rideServiceEndpoint}/api/Rides/finish/{rideId}", content);

            if (!response.IsSuccessStatusCode)
            {
                return StatusCode((int)response.StatusCode, response.ReasonPhrase);
            }

            var responseBody = await response.Content.ReadAsStringAsync();
            return Content(responseBody, "application/json");
        }

        [Authorize]
        [HttpGet("rides/all")]
        public async Task<IActionResult> GetAllRides()
        {
            var rideServiceEndpoint = await ResolveServiceEndpointAsync(new Uri("fabric:/MyTaxiApp/RideService"), new ServicePartitionKey(0));
            var response = await _httpClient.GetAsync($"{rideServiceEndpoint}/api/Rides/all");

            if (!response.IsSuccessStatusCode)
            {
                return StatusCode((int)response.StatusCode, response.ReasonPhrase);
            }

            var content = await response.Content.ReadAsStringAsync();
            return Content(content, "application/json");
        }

        [Authorize]
        [HttpGet("rides/status/{status}")]
        public async Task<IActionResult> GetAllRidesbyStatus(RideStatus status)
        {
            var rideServiceEndpoint = await ResolveServiceEndpointAsync(new Uri("fabric:/MyTaxiApp/RideService"), new ServicePartitionKey(0));
            var response = await _httpClient.GetAsync($"{rideServiceEndpoint}/api/Rides/status/{status}");

            if (!response.IsSuccessStatusCode)
            {
                return StatusCode((int)response.StatusCode, response.ReasonPhrase);
            }

            var content = await response.Content.ReadAsStringAsync();
            return Content(content, "application/json");
        }

        [Authorize]
        [HttpGet("rides/finished/user/{userId}")]
        public async Task<IActionResult> GetAllUserRides(int userId)
        {
            var rideServiceEndpoint = await ResolveServiceEndpointAsync(new Uri("fabric:/MyTaxiApp/RideService"), new ServicePartitionKey(0));
            var response = await _httpClient.GetAsync($"{rideServiceEndpoint}/api/Rides/finished/user/{userId}");

            if (!response.IsSuccessStatusCode)
            {
                return StatusCode((int)response.StatusCode, response.ReasonPhrase);
            }

            var content = await response.Content.ReadAsStringAsync();
            return Content(content, "application/json");
        }

        [Authorize]
        [HttpGet("rides/finished/driver/{driverEmail}")]
        public async Task<IActionResult> GetAllUserRides(string driverEmail)
        {
            var rideServiceEndpoint = await ResolveServiceEndpointAsync(new Uri("fabric:/MyTaxiApp/RideService"), new ServicePartitionKey(0));
            var response = await _httpClient.GetAsync($"{rideServiceEndpoint}/api/Rides/finished/driver/{driverEmail}");

            if (!response.IsSuccessStatusCode)
            {
                return StatusCode((int)response.StatusCode, response.ReasonPhrase);
            }

            var content = await response.Content.ReadAsStringAsync();
            return Content(content, "application/json");
        }

        [Authorize]
        [HttpPost("rides/rate")]
        public async Task<IActionResult> RateRide([FromBody] RateRideDto rateRideDto)
        {
            var rideServiceEndpoint = await ResolveServiceEndpointAsync(new Uri("fabric:/MyTaxiApp/RideService"), new ServicePartitionKey(0));
            var content = new StringContent(JsonConvert.SerializeObject(rateRideDto), Encoding.UTF8, "application/json");
            var response = await _httpClient.PostAsync($"{rideServiceEndpoint}/api/Rides/rate", content);

            if (!response.IsSuccessStatusCode)
            {
                return StatusCode((int)response.StatusCode, response.ReasonPhrase);
            }

            var responseBody = await response.Content.ReadAsStringAsync();
            return Content(responseBody, "application/json");
        }

        [Authorize]
        [HttpPost("drivers/verify")]
        public async Task<IActionResult> UpdateDriverVerificationStatus([FromBody] DriverVerificationDTO dto)
        {
            var userServiceEndpoint = await ResolveServiceEndpointAsync(new Uri("fabric:/MyTaxiApp/UserService"), new ServicePartitionKey(0));

            var content = new StringContent(JsonConvert.SerializeObject(dto), Encoding.UTF8, "application/json");
            var response = await _httpClient.PostAsync($"{userServiceEndpoint}/api/User/verify", content);

            if (!response.IsSuccessStatusCode)
            {
                return StatusCode((int)response.StatusCode, response.ReasonPhrase);
            }

            var responseBody = await response.Content.ReadAsStringAsync();
            return Content(responseBody, "application/json");
        }


        [Authorize]
        [HttpPost("drivers/block")]
        public async Task<IActionResult> BlockUnblockDriver([FromBody] DriverBlockDTO dto)
        {
            var userServiceEndpoint = await ResolveServiceEndpointAsync(new Uri("fabric:/MyTaxiApp/UserService"), new ServicePartitionKey(0));

            var content = new StringContent(JsonConvert.SerializeObject(dto), Encoding.UTF8, "application/json");
            var response = await _httpClient.PostAsync($"{userServiceEndpoint}/api/User/block", content);

            if (!response.IsSuccessStatusCode)
            {
                return StatusCode((int)response.StatusCode, response.ReasonPhrase);
            }

            var responseBody = await response.Content.ReadAsStringAsync();
            await _hubContext.Clients.All.SendAsync("UserBlocked", "You have been blocked");
            return Content(responseBody, "application/json");
        }


    }
}
