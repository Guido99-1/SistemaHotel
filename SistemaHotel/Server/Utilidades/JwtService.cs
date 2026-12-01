using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace SistemaHotel.Server.Utilidades
{
    public interface IJwtService
    {
        string GenerateToken(int userId, string email, string role);
        string GenerateRefreshToken(int userId);
        int GetTokenExpirationMinutes();
        int GetRefreshTokenExpirationDays();

        /// <summary>
        /// Valida un refresh token y devuelve el userId si es válido, o null si no.
        /// </summary>
        int? ValidateRefreshToken(string refreshToken);
    }

    public class JwtService : IJwtService
    {
        private readonly IConfiguration _configuration;
        private readonly int _expirationMinutes = 60;
        private readonly int _refreshExpirationDays = 7;

        public JwtService(IConfiguration configuration)
        {
            _configuration = configuration;
            var expConfig = _configuration["Jwt:ExpirationMinutes"];
            if (int.TryParse(expConfig, out int exp))
                _expirationMinutes = exp;

            var refreshConfig = _configuration["Jwt:RefreshExpirationDays"];
            if (int.TryParse(refreshConfig, out int rdays))
                _refreshExpirationDays = rdays;
        }

        private SymmetricSecurityKey GetKey()
        {
            var jwtSecret = _configuration["Jwt:Secret"];
            if (string.IsNullOrEmpty(jwtSecret))
                throw new InvalidOperationException("JWT Secret no configurado.");
            return new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecret));
        }

        public string GenerateToken(int userId, string email, string role)
        {
            var credentials = new SigningCredentials(GetKey(), SecurityAlgorithms.HmacSha256);

            var claims = new[]
            {
                new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
                new Claim(ClaimTypes.Email, email),
                new Claim(ClaimTypes.Role, role),
                new Claim("token_type", "access")
            };

            var token = new JwtSecurityToken(
                issuer: _configuration["Jwt:Issuer"] ?? "SistemaHotel",
                audience: _configuration["Jwt:Audience"] ?? "SistemaHotelClient",
                claims: claims,
                expires: DateTime.UtcNow.AddMinutes(_expirationMinutes),
                signingCredentials: credentials
            );

            return new JwtSecurityTokenHandler().WriteToken(token);
        }

        public string GenerateRefreshToken(int userId)
        {
            var credentials = new SigningCredentials(GetKey(), SecurityAlgorithms.HmacSha256);

            var claims = new[]
            {
                new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
                new Claim("token_type", "refresh"),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
            };

            var token = new JwtSecurityToken(
                issuer: _configuration["Jwt:Issuer"] ?? "SistemaHotel",
                audience: _configuration["Jwt:Audience"] ?? "SistemaHotelClient",
                claims: claims,
                expires: DateTime.UtcNow.AddDays(_refreshExpirationDays),
                signingCredentials: credentials
            );

            return new JwtSecurityTokenHandler().WriteToken(token);
        }

        public int? ValidateRefreshToken(string refreshToken)
        {
            if (string.IsNullOrWhiteSpace(refreshToken)) return null;

            var handler = new JwtSecurityTokenHandler();
            var validationParameters = new TokenValidationParameters
            {
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = GetKey(),
                ValidateIssuer = true,
                ValidIssuer = _configuration["Jwt:Issuer"] ?? "SistemaHotel",
                ValidateAudience = true,
                ValidAudience = _configuration["Jwt:Audience"] ?? "SistemaHotelClient",
                ValidateLifetime = true,
                ClockSkew = TimeSpan.FromSeconds(30)
            };

            try
            {
                var principal = handler.ValidateToken(refreshToken, validationParameters, out _);

                // Verificar que sea un refresh (no un access mal usado)
                var tokenType = principal.FindFirst("token_type")?.Value;
                if (tokenType != "refresh") return null;

                var userIdStr = principal.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (int.TryParse(userIdStr, out int userId))
                    return userId;

                return null;
            }
            catch
            {
                return null;
            }
        }

        public int GetTokenExpirationMinutes() => _expirationMinutes;
        public int GetRefreshTokenExpirationDays() => _refreshExpirationDays;
    }
}
