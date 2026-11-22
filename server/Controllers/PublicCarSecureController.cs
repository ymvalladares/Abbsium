using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Server.Entitys;
using Server.Helpers;
using Server.ModelDTO;
using Server.Repositories.IRepositories;
using Server.Services;

namespace Server.Controllers
{
    [AllowAnonymous]
    [Route("PublicCarSecure")]
    public class PublicCarSecureController : Base_Control_Api
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IS3Service _s3Service;
        private readonly ILogger<PublicCarSecureController> _logger;

        public PublicCarSecureController(IUnitOfWork unitOfWork, IS3Service s3Service, ILogger<PublicCarSecureController> logger)
        {
            _unitOfWork = unitOfWork;
            _s3Service = s3Service;
            _logger = logger;
        }

        private async Task<(Dealer? Dealer, ActionResult? Error)> ValidateAndGetDealer(string domain)
        {
            var apiKey = Request.Headers["X-Dealer-API-Key"].FirstOrDefault();
            var origin = Request.Headers["X-Dealer-Origin"].FirstOrDefault()
                         ?? Request.Headers["Origin"].FirstOrDefault()
                         ?? Request.Headers["Referer"].FirstOrDefault();

            _logger.LogInformation("Validating request for domain: {Domain}", domain);
            _logger.LogInformation("Received X-Dealer-API-Key: {ApiKey}", string.IsNullOrEmpty(apiKey) ? "MISSING" : $"{apiKey[..10]}...");
            _logger.LogInformation("Received Origin: {Origin}", origin ?? "MISSING");

            if (string.IsNullOrWhiteSpace(apiKey))
            {
                _logger.LogWarning("Missing API key in request");
                return (null, Unauthorized("Missing API key"));
            }

            if (string.IsNullOrWhiteSpace(origin))
                return (null, Unauthorized("Missing origin header"));

            var dealer = await _unitOfWork.DealerRepository.GetFirstOrDefaultAsync(
                x => x.Domain.ToLower() == domain.ToLower());

            if (dealer == null)
            {
                _logger.LogWarning("Dealer not found for domain: {Domain}", domain);
                return (null, NotFound("Dealer not found"));
            }

            if (!dealer.IsActive)
                return (null, StatusCode(403, "Dealer is not active"));

            _logger.LogInformation("Found dealer: {DealerId}, ApiKeyHash exists: {HasHash}", 
                dealer.Id, !string.IsNullOrEmpty(dealer.ApiKeyHash));

            if (string.IsNullOrEmpty(dealer.ApiKeyHash))
            {
                _logger.LogWarning("Dealer {DealerId} has no API key hash configured", dealer.Id);
                return (null, Unauthorized("Dealer API key not configured"));
            }

            var computedHash = Server.Helpers.ApiKeyHelper.HashApiKey(apiKey);
            _logger.LogInformation("Computed hash from received key: {ComputedHash}", computedHash);
            _logger.LogInformation("Stored hash in DB:              {StoredHash}", dealer.ApiKeyHash);
            _logger.LogInformation("Received key length: {KeyLen}, Stored hash length: {HashLen}", apiKey.Length, dealer.ApiKeyHash.Length);

            var isValid = ApiKeyHelper.VerifyApiKey(apiKey, dealer.ApiKeyHash);
            _logger.LogInformation("API key validation result: {IsValid}", isValid);

            if (!isValid)
                return (null, Unauthorized("Invalid API key"));

            if (!origin.Contains(dealer.Domain, StringComparison.OrdinalIgnoreCase))
                return (null, Unauthorized("Origin does not match dealer domain"));

            return (dealer, null);
        }

        private async Task<PublicCarResponseDTO> MapCarToPublicDto(Car car)
        {
            var photos = (await _unitOfWork.CarPhotoRepository.GetAllAsync(x => x.CarId == car.Id))
                .OrderBy(p => p.Order)
                .ToList();

            return new PublicCarResponseDTO
            {
                Id = car.Id,
                Title = car.Title,
                Price = car.Price,
                Year = car.Year,
                Make = car.Make,
                Model = car.Model,
                Trim = car.Trim,
                Mileage = car.Mileage,
                Transmission = car.Transmission,
                FuelType = car.FuelType,
                ExteriorColor = car.ExteriorColor,
                InteriorColor = car.InteriorColor,
                Description = car.Description,
                TitleType = car.TitleType,
                Status = car.Status,
                Featured = car.Featured,
                CreatedAt = car.CreatedAt,
                Photos = photos.Select(p => new CarPhotoDTO
                {
                    Id = p.Id,
                    CarId = p.CarId,
                    S3Key = p.S3Key,
                    S3Url = _s3Service.GetCarPhotoPublicUrl(p.S3Key),
                    FileName = p.FileName,
                    ContentType = p.ContentType,
                    FileSize = p.FileSize,
                    IsCover = p.IsCover,
                    Order = p.Order
                }).ToList()
            };
        }

        [HttpGet("{domain}/info")]
        public async Task<ActionResult<PublicDealerInfoDTO>> GetDealerInfo(string domain)
        {
            var (dealer, error) = await ValidateAndGetDealer(domain);
            if (error != null) return error;

            return Ok(new PublicDealerInfoDTO
            {
                Name = dealer!.Name,
                Logo = dealer.Logo,
                PrimaryColor = dealer.PrimaryColor
            });
        }

        [HttpGet("{domain}/cars")]
        public async Task<ActionResult<IEnumerable<PublicCarResponseDTO>>> GetDealerCars(string domain)
        {
            var (dealer, error) = await ValidateAndGetDealer(domain);
            if (error != null) return error;

            var cars = await _unitOfWork.CarRepository.GetAllAsync(
                x => x.DealerId == dealer!.Id && x.Status == "available");

            if (cars == null || !cars.Any())
                return Ok(new List<PublicCarResponseDTO>());

            var carDtos = new List<PublicCarResponseDTO>();
            foreach (var car in cars)
            {
                carDtos.Add(await MapCarToPublicDto(car));
            }

            return Ok(carDtos);
        }

        [HttpGet("{domain}/cars/{id}")]
        public async Task<ActionResult<PublicCarResponseDTO>> GetDealerCarById(string domain, int id)
        {
            var (dealer, error) = await ValidateAndGetDealer(domain);
            if (error != null) return error;

            var car = await _unitOfWork.CarRepository.GetFirstOrDefaultAsync(
                x => x.Id == id && x.DealerId == dealer!.Id);

            if (car == null)
                return NotFound("Car not found");

            return Ok(await MapCarToPublicDto(car));
        }

        [HttpGet("{domain}/featured-cars")]
        public async Task<ActionResult<IEnumerable<PublicCarResponseDTO>>> GetDealerFeaturedCars(string domain)
        {
            var (dealer, error) = await ValidateAndGetDealer(domain);
            if (error != null) return error;

            var cars = await _unitOfWork.CarRepository.GetAllAsync(
                x => x.DealerId == dealer!.Id && x.Status == "available" && x.Featured);

            if (cars == null || !cars.Any())
                return Ok(new List<PublicCarResponseDTO>());

            var carDtos = new List<PublicCarResponseDTO>();
            foreach (var car in cars)
            {
                carDtos.Add(await MapCarToPublicDto(car));
            }

            return Ok(carDtos);
        }
    }
}
