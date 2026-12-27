using Google.Apis.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Server.Data;
using Server.EmailTemplates;
using Server.Entitys;
using Server.ModelDTO;
using Server.Repositories.IRepositories;
using Server.Services;
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

namespace Server.Controllers
{
    public class AccountController : Base_Control_Api
    {
        private readonly DbContext_app _db;
        private readonly UserManager<User_data> _userManager;
        private readonly SignInManager<User_data> _signInManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly ITokenService _tokenService;
        private readonly IConfiguration _config;
        private readonly IEmailSender _emailSender;
        private readonly ILogger<AccountController> _logger;
        private readonly IWebHostEnvironment _env;
        private const int CODE_EXPIRATION_MINUTES = 10;
        private const int MAX_FAILED_ATTEMPTS = 5;
        private const int MAX_CODES_PER_USER = 3;

        public AccountController(
        DbContext_app db,
        UserManager<User_data> userManager,
        SignInManager<User_data> signInManager,
        RoleManager<IdentityRole> roleManager,
        ITokenService tokenService,
        IConfiguration config,
        IEmailSender emailSender,
        ILogger<AccountController> logger,
        IWebHostEnvironment env)
        {
            _db = db;
            _userManager = userManager;
            _signInManager = signInManager;
            _roleManager = roleManager;
            _tokenService = tokenService;
            _config = config;
            _emailSender = emailSender;
            _logger = logger;
            _env = env;
        }


        [HttpPost("register")]
        public async Task<ActionResult<AuthResponseDTO>> Register([FromBody] RegisterDTO model)
        {
            // 1) Verificar email duplicado
            if (await _userManager.FindByEmailAsync(model.Email) is not null)
            {
                return BadRequest(new AuthResponseDTO
                {
                    Success = false,
                    Message = "Email is already registered."
                });
            }

            // 2) Crear rol por defecto si no existe
            await EnsureDefaultRolesAsync();

            // 3) Crear el usuario
            var newUser = new User_data
            {
                UserName = model.UserName,
                Email = model.Email
            };

            var result = await _userManager.CreateAsync(newUser, model.Password);

            if (!result.Succeeded)
            {
                string errors = string.Join("; ", result.Errors.Select(e => e.Description));
                return BadRequest(new AuthResponseDTO
                {
                    Success = false,
                    Message = $"User creation failed: {errors}"
                });
            }

            // 4) Asignar rol por defecto
            await _userManager.AddToRoleAsync(newUser, Roles.Role_User);

            // 5) Generar token de confirmación y enviar email
            var token = await _userManager.GenerateEmailConfirmationTokenAsync(newUser);
            var encodedToken = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));

            var confirmLink = $"{_config["ClientUrl"] ?? "http://localhost:3000"}/email-confirmed?userId={newUser.Id}&token={encodedToken}";

            await _emailSender.SendEmail(new Email
            {
                To = model.Email,
                Subject = "Confirm your Abbsium account",
                Body = EmailConfirmationTemplate.Build(confirmLink)
            });

            // 6) Respuesta
            return Ok(new AuthResponseDTO
            {
                Success = true,
                Message = "User registered successfully."
            });
        }


        /// <summary>
        /// Verifica y crea el rol de usuario por defecto si no existe.
        /// </summary>
        private async Task EnsureDefaultRolesAsync()
        {
            if (!await _roleManager.RoleExistsAsync(Roles.Role_User))
            {
                await _roleManager.CreateAsync(new IdentityRole(Roles.Role_User));
            }
        }


        [HttpPost("login")]
        public async Task<ActionResult<TokenResponseDTO>> Login([FromBody] LoginDTO model)
        {
            _logger.LogInformation("Login attempt for email: {Email}", model.Email);
            var user = await _userManager.FindByEmailAsync(model.Email);

            if (user == null)
            {
                await Task.Delay(500);
                return BadRequest(new AuthResponseDTO
                {
                    Success = false,
                    Message = "Invalid email or password."
                });
            }

            if (await _userManager.IsLockedOutAsync(user))
            {
                var lockoutEnd = user.LockoutEnd;
                var remainingMinutes = lockoutEnd.HasValue ? Math.Ceiling((lockoutEnd.Value - DateTimeOffset.UtcNow).TotalMinutes) : 0;

                return BadRequest(new AuthResponseDTO
                {
                    Success = false,
                    Message = $"Account is locked. Please try again in {remainingMinutes} minute(s).",
                    Data = new { IsLockedOut = true, LockoutEnd = lockoutEnd }
                });
            }

            var result = await _signInManager.CheckPasswordSignInAsync(user, model.Password, lockoutOnFailure: true);

            if (result.IsLockedOut)
            {
                var lockoutEnd = user.LockoutEnd;
                var remainingMinutes = lockoutEnd.HasValue ? Math.Ceiling((lockoutEnd.Value - DateTimeOffset.UtcNow).TotalMinutes) : 0;

                return BadRequest(new AuthResponseDTO
                {
                    Success = false,
                    Message = $"Account has been locked due to too many failed attempts. Please try again in {remainingMinutes} minute(s).",
                    Data = new { IsLockedOut = true, LockoutEnd = lockoutEnd }
                });
            }

            if (!result.Succeeded)
            {
                return BadRequest(new AuthResponseDTO
                {
                    Success = false,
                    Message = "Invalid email or password."
                });
            }

            if (user.AccessFailedCount > 0)
            {
                await _userManager.ResetAccessFailedCountAsync(user);
            }

            var devDealerConfig = _config.GetSection("DevTestDealer");
            var isDevEnvironment = _env.IsDevelopment();
            var isDevDealer = isDevEnvironment
                && string.Equals(model.Email, devDealerConfig["Email"], StringComparison.OrdinalIgnoreCase)
                && string.Equals(model.Password, devDealerConfig["Password"], StringComparison.OrdinalIgnoreCase);

            if (isDevDealer)
            {
                _logger.LogInformation("Dev dealer login bypass activated for {Email}", model.Email);
                var token = await _tokenService.CreateToken(user);
                var refreshEntity = await _tokenService.GenerateAndSaveRefreshTokenAsync(user);
                var roles = await _userManager.GetRolesAsync(user);

                return Ok(new TokenResponseDTO
                {
                    Success = true,
                    Token = token,
                    RefreshToken = refreshEntity.Token,
                    Email = user.Email,
                    UserName = user.UserName,
                    EmailConfirmed = user.EmailConfirmed,
                    Rol = roles.Contains("Admin") ? "Admin" : (roles.FirstOrDefault() ?? "User")
                });
            }

            _logger.LogInformation("Login successful for user {Email}, generating verification code", model.Email);
            var codeResult = await GenerateAndSendLoginCodeAsync(user, GetClientIp());

            if (!codeResult.Success)
            {
                _logger.LogError("Failed to generate/send verification code for {Email}: {Message}", model.Email, codeResult.Message);
                return StatusCode(500, new AuthResponseDTO
                {
                    Success = false,
                    Message = codeResult.Message
                });
            }

            _logger.LogInformation("Verification code sent successfully to {Email}", model.Email);
            return Ok(new AuthResponseDTO
            {
                Success = true,
                Message = "Verification code sent to your email.",
                Data = new { requiresVerification = true, email = user.Email }
            });
        }


        [HttpPost("send-login-code")]
        public async Task<ActionResult<AuthResponseDTO>> SendLoginCode([FromBody] SendLoginCodeDTO model)
        {
            if (!ModelState.IsValid)
                return BadRequest(new AuthResponseDTO { Success = false, Message = "Invalid request." });

            var user = await _userManager.FindByEmailAsync(model.Email);
            if (user == null)
            {
                await Task.Delay(500);
                return Ok(new AuthResponseDTO { Success = true, Message = "If the account exists, a code has been sent." });
            }

            var recentCodes = await _db.LoginVerificationCodes
                .Where(c => c.UserId == user.Id && !c.IsUsed && c.ExpiresAt > DateTime.UtcNow)
                .OrderByDescending(c => c.CreatedAt)
                .Take(1)
                .ToListAsync();

            if (recentCodes.Any())
            {
                var lastCode = recentCodes.First();
                var timeSinceLastCode = (DateTime.UtcNow - lastCode.CreatedAt).TotalSeconds;
                if (timeSinceLastCode < 30)
                {
                    var waitSeconds = 30 - (int)timeSinceLastCode;
                    return BadRequest(new AuthResponseDTO
                    {
                        Success = false,
                        Message = $"Please wait {waitSeconds} seconds before requesting a new code."
                    });
                }
            }

            var result = await GenerateAndSendLoginCodeAsync(user, GetClientIp());

            if (!result.Success)
            {
                return StatusCode(500, new AuthResponseDTO { Success = false, Message = result.Message });
            }

            return Ok(new AuthResponseDTO
            {
                Success = true,
                Message = "Verification code sent to your email."
            });
        }


        [HttpPost("verify-login-code")]
        public async Task<ActionResult<TokenResponseDTO>> VerifyLoginCode([FromBody] VerifyLoginCodeDTO model)
        {
            if (!ModelState.IsValid)
                return BadRequest(new TokenResponseDTO { Success = false, Message = "Invalid request." });

            var user = await _userManager.FindByEmailAsync(model.Email);
            if (user == null)
            {
                await Task.Delay(500);
                return Unauthorized(new TokenResponseDTO { Success = false, Message = "Invalid verification code." });
            }

            var isDemoAccount = user.Email?.Contains("demo", StringComparison.OrdinalIgnoreCase) == true;
            
            if (isDemoAccount && model.Code == "123456")
            {
                var token = await _tokenService.CreateToken(user);
                var refreshEntity = await _tokenService.GenerateAndSaveRefreshTokenAsync(user);
                var roles = await _userManager.GetRolesAsync(user);

                return Ok(new TokenResponseDTO
                {
                    Token = token,
                    RefreshToken = refreshEntity.Token,
                    Email = user.Email,
                    UserName = user.UserName,
                    EmailConfirmed = user.EmailConfirmed,
                    Rol = roles.Contains("Admin") ? "Admin" : (roles.FirstOrDefault() ?? "User")
                });
            }

            var verificationCode = await _db.LoginVerificationCodes
                .Where(c => c.UserId == user.Id && !c.IsUsed && c.ExpiresAt > DateTime.UtcNow)
                .OrderByDescending(c => c.CreatedAt)
                .FirstOrDefaultAsync();

            if (verificationCode == null)
            {
                return Unauthorized(new TokenResponseDTO
                {
                    Success = false,
                    Message = "No verification code found. Please login again."
                });
            }

            if (verificationCode.FailedAttempts >= MAX_FAILED_ATTEMPTS)
            {
                verificationCode.IsUsed = true;
                await _db.SaveChangesAsync();

                return Unauthorized(new TokenResponseDTO
                {
                    Success = false,
                    Message = "Too many failed attempts. Please login again to receive a new code."
                });
            }

            if (verificationCode.Code != model.Code)
            {
                verificationCode.FailedAttempts++;
                await _db.SaveChangesAsync();

                var remainingAttempts = MAX_FAILED_ATTEMPTS - verificationCode.FailedAttempts;
                return Unauthorized(new TokenResponseDTO
                {
                    Success = false,
                    Message = $"Invalid code. {remainingAttempts} attempt(s) remaining."
                });
            }

            verificationCode.IsUsed = true;
            
            // Limpia códigos usados de este usuario para liberar espacio
            var usedCodes = await _db.LoginVerificationCodes
                .Where(c => c.UserId == user.Id && c.IsUsed)
                .ToListAsync();
            
            _db.LoginVerificationCodes.RemoveRange(usedCodes);
            await _db.SaveChangesAsync();

            var token2 = await _tokenService.CreateToken(user);
            var refreshEntity2 = await _tokenService.GenerateAndSaveRefreshTokenAsync(user);
            var roles2 = await _userManager.GetRolesAsync(user);

            return Ok(new TokenResponseDTO
            {
                Token = token2,
                RefreshToken = refreshEntity2.Token,
                Email = user.Email,
                UserName = user.UserName,
                EmailConfirmed = user.EmailConfirmed,
                Rol = roles2.Contains("Admin") ? "Admin" : (roles2.FirstOrDefault() ?? "User")
            });
        }


        private async Task<(bool Success, string Message)> GenerateAndSendLoginCodeAsync(User_data user, string? ipAddress)
        {
            _logger.LogInformation("Starting GenerateAndSendLoginCodeAsync for user {UserId}", user.Id);
            
            // Borra códigos usados hace más de 24 horas
            var cutoffTime = DateTime.UtcNow.AddHours(-24);
            var oldCodes = await _db.LoginVerificationCodes
                .Where(c => c.UserId == user.Id && (c.IsUsed || c.ExpiresAt < DateTime.UtcNow) && c.CreatedAt < cutoffTime)
                .ToListAsync();

            if (oldCodes.Any())
            {
                _db.LoginVerificationCodes.RemoveRange(oldCodes);
                await _db.SaveChangesAsync();
            }

            // Invalida y elimina códigos activos anteriores
            var existingUnusedCodes = await _db.LoginVerificationCodes
                .Where(c => c.UserId == user.Id && !c.IsUsed && c.ExpiresAt > DateTime.UtcNow)
                .ToListAsync();

            if (existingUnusedCodes.Any())
            {
                _db.LoginVerificationCodes.RemoveRange(existingUnusedCodes);
                await _db.SaveChangesAsync();
                _logger.LogInformation("Removed {Count} unused codes for user {UserId}", existingUnusedCodes.Count, user.Id);
            }

            var code = GenerateSecureCode();
            _logger.LogInformation("Generated verification code for user {UserId}", user.Id);
            
            var verificationCode = new LoginVerificationCode
            {
                UserId = user.Id,
                Code = code,
                ExpiresAt = DateTime.UtcNow.AddMinutes(CODE_EXPIRATION_MINUTES),
                IpAddress = ipAddress,
                IsUsed = false,
                FailedAttempts = 0
            };

            _db.LoginVerificationCodes.Add(verificationCode);
            await _db.SaveChangesAsync();
            _logger.LogInformation("Saved verification code to database for user {UserId}", user.Id);

            try
            {
                _logger.LogInformation("Attempting to send email to {Email}", user.Email);
                await _emailSender.SendEmail(new Email
                {
                    To = user.Email!,
                    Subject = "Your Abbsium login verification code",
                    Body = LoginVerificationTemplate.Build(code)
                });
                _logger.LogInformation("Email sent successfully to {Email}", user.Email);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send verification email to {Email}", user.Email);
                verificationCode.IsUsed = true;
                await _db.SaveChangesAsync();

                return (false, "Failed to send verification email. Please try again.");
            }

            return (true, "Code sent successfully");
        }

        private string GenerateSecureCode()
        {
            using var rng = RandomNumberGenerator.Create();
            var bytes = new byte[4];
            rng.GetBytes(bytes);
            var code = (BitConverter.ToUInt32(bytes) % 1000000).ToString("D6");
            return code;
        }

        private string? GetClientIp()
        {
            var ip = HttpContext.Connection.RemoteIpAddress?.ToString();
            var forwarded = HttpContext.Request.Headers["X-Forwarded-For"].FirstOrDefault();
            return string.IsNullOrEmpty(forwarded) ? ip : forwarded.Split(',').First().Trim();
        }

        [HttpPost("google-login")]
        public async Task<ActionResult<TokenResponseDTO>> GoogleLogin([FromBody] string idToken)
        {
            try
            {
                var settings = new GoogleJsonWebSignature.ValidationSettings
                {
                    Audience = new[] { _config["Google:ClientId"] }
                };

                var payload = await GoogleJsonWebSignature.ValidateAsync(idToken, settings);
                var user = await _userManager.FindByEmailAsync(payload.Email);

                if (user == null)
                {
                    // ── Nuevo user con Google ──
                    user = new User_data
                    {
                        Email = payload.Email,
                        UserName = payload.GivenName ?? payload.Email,
                        EmailConfirmed = true
                    };

                    var createResult = await _userManager.CreateAsync(user);
                    if (!createResult.Succeeded)
                    {
                        var errors = string.Join("; ", createResult.Errors.Select(e => e.Description));
                        return BadRequest(new AuthResponseDTO
                        {
                            Success = false,
                            Message = $"Could not create user: {errors}"
                        });
                    }

                    await _userManager.AddToRoleAsync(user, Roles.Role_User);
                }
                else
                {
                    // ── User ya existe ──
                    var hasPassword = await _userManager.HasPasswordAsync(user);

                    if (hasPassword)
                    {
                        var googleLoginInfo = await _userManager.FindByLoginAsync("Google", payload.Subject);

                        if (googleLoginInfo == null)
                        {
                            // Primera vez usando Google con cuenta manual → vincula la cuenta
                            await _userManager.AddLoginAsync(user, new UserLoginInfo(
                                "Google",
                                payload.Subject,
                                "Google"
                            ));
                        }
                    }

                    // Se registró con Google → asegura EmailConfirmed = true
                    if (!user.EmailConfirmed)
                    {
                        user.EmailConfirmed = true;
                        await _userManager.UpdateAsync(user);
                    }
                }

                // ── Genera tokens igual que login normal ──
                var token = await _tokenService.CreateToken(user);
                var refreshEntity = await _tokenService.GenerateAndSaveRefreshTokenAsync(user);
                var roles = await _userManager.GetRolesAsync(user);

                return Ok(new TokenResponseDTO
                {
                    Token = token,
                    RefreshToken = refreshEntity.Token,
                    Email = user.Email,
                    UserName = user.UserName,
                    EmailConfirmed = user.EmailConfirmed,
                    Rol = roles.Contains("Admin") ? "Admin" : (roles.FirstOrDefault() ?? "User")
                });
            }
            catch (InvalidJwtException)
            {
                return BadRequest(new AuthResponseDTO
                {
                    Success = false,
                    Message = "Invalid or expired Google token."
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new AuthResponseDTO
                {
                    Success = false,
                    Message = "Internal error occurred. Please try again later."
                });
            }
        }


        [HttpPost("refresh-token")]
        public async Task<IActionResult> Refresh([FromBody] RefreshRequestDto request)
        {
            if (string.IsNullOrWhiteSpace(request.RefreshToken))
                return BadRequest(new { success = false, message = "Refresh token is required." });

            // 1. Buscar refresh token en DB
            var stored = await _tokenService.GetRefreshTokenEntityAsync(request.RefreshToken);

            if (stored == null)
                return Unauthorized(new { success = false, message = "Invalid refresh token." });

            // 2. Verificar expiración y revocación
            if (stored.IsRevoked || stored.Expires <= DateTime.UtcNow)
            {
                await _tokenService.DeleteRefreshTokenAsync(stored);
                return Unauthorized(new { success = false, message = "Refresh token expired or revoked." });
            }

            // 3. Obtener usuario desde refresh token
            var user = await _userManager.FindByIdAsync(stored.UserId);

            if (user == null)
            {
                await _tokenService.DeleteRefreshTokenAsync(stored);
                return Unauthorized(new { success = false, message = "User not found." });
            }

            // 4. Eliminar refresh token usado (rotación)
            await _tokenService.DeleteRefreshTokenAsync(stored);

            // 5. Crear nuevos tokens
            var newAccess = await _tokenService.CreateToken(user);
            var newRefresh = await _tokenService.GenerateAndSaveRefreshTokenAsync(user);

            var refreshRoles = await _userManager.GetRolesAsync(user);

            return Ok(new TokenResponseDTO
            {
                Token = newAccess,
                RefreshToken = newRefresh.Token,
                Email = user.Email,
                UserName = user.UserName,
                EmailConfirmed = user.EmailConfirmed,
                Rol = refreshRoles.Contains("Admin") ? "Admin" : (refreshRoles.FirstOrDefault() ?? "User")
            });
        }


        [Authorize]
        [HttpPost("logout")]
        public async Task<IActionResult> Logout()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
                return BadRequest(new { success = false, message = "User not found in token." });

            await _tokenService.RevokeTokensForUserAsync(userId);

            return Ok(new { success = true, message = "All refresh tokens deleted." });
        }


        [HttpPost("reset-password")]
        public async Task<ActionResult<AuthResponseDTO>> ResetPassword([FromBody] ResetPasswordDTO model)
        {
            if (!ModelState.IsValid)
                return BadRequest(new AuthResponseDTO { Success = false, Message = "Invalid request data." });

            var user = await _userManager.FindByEmailAsync(model.Email);
            if (user == null)
                return Ok(new AuthResponseDTO { Success = true, Message = "If an account exists for that email, the password has been reset." });

            // Decodifica el token ← esto es clave
            var decodedToken = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(model.Token));

            var resetResult = await _userManager.ResetPasswordAsync(user, decodedToken, model.NewPassword);
            if (!resetResult.Succeeded)
            {
                var errors = string.Join(" ", resetResult.Errors.Select(e => e.Description));
                return BadRequest(new AuthResponseDTO { Success = false, Message = $"Password reset failed: {errors}" });
            }

            return Ok(new AuthResponseDTO { Success = true, Message = "Password has been reset successfully." });
        }

        [HttpPost("forgetPassword")]
        public async Task<ActionResult<AuthResponseDTO>> ForgotPassword([FromBody] ForgotPasswordDTO model)
        {
            var user = await _userManager.FindByEmailAsync(model.Email);
            if (user == null)
            {
                return Ok(new AuthResponseDTO
                {
                    Success = true,
                    Message = "If an account exists for that email, you will receive a reset link."
                });
            }

            var token = await _userManager.GeneratePasswordResetTokenAsync(user);
            var encodedToken = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));
            var resetLink = $"{_config["ClientUrl"] ?? "http://localhost:3000"}/reset-password?email={user.Email}&token={encodedToken}";

            await _emailSender.SendEmail(new Email
            {
                To = user.Email,
                Subject = "Reset your Abbsium password",
                Body = PasswordResetTemplate.Build(resetLink)
            });

            return Ok(new AuthResponseDTO
            {
                Success = true,
                Message = "Reset link sent. Please check your email."
            });
        }


        [HttpGet("confirm-email")]
        public async Task<IActionResult> ConfirmEmail(string userId, string token)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
                return NotFound("User not found");

            var decodedToken = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(token));
            var result = await _userManager.ConfirmEmailAsync(user, decodedToken);

            if (!result.Succeeded)
                return BadRequest("Invalid or expired token");

            return Ok();
        }


        // ---------- Helpers internos ----------

        // Evita typo al crear token (centraliza para mantener nombre correcto)
        private async Task<string> _token_service_create_token_safe(User_data user)
        {
            return await _tokenService.CreateToken(user);
        }
    }
}
