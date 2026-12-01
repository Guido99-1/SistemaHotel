namespace SistemaHotel.Shared
{
    public class LoginResponseDTO
    {
        public string Token { get; set; }
        public string RefreshToken { get; set; }
        public int ExpiresIn { get; set; }
        public int RefreshExpiresIn { get; set; }
        public UsuarioDTO Usuario { get; set; }
    }

    public class RefreshRequestDTO
    {
        public string RefreshToken { get; set; }
    }
}
