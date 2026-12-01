using Blazored.SessionStorage;
using SistemaHotel.Shared;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace SistemaHotel.Client.Utilidades
{
    /// <summary>
    /// Interceptor que:
    /// 1) Inyecta el Bearer token en cada request.
    /// 2) Si la respuesta es 401, intenta refrescar el token con el refresh token y reintenta la petición UNA vez.
    /// </summary>
    public class HttpClientInterceptor : DelegatingHandler
    {
        private readonly ISessionStorageService _sessionStorage;
        private static readonly SemaphoreSlim _refreshLock = new(1, 1);

        public HttpClientInterceptor(ISessionStorageService sessionStorage)
        {
            _sessionStorage = sessionStorage;
        }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            // Adjuntar bearer
            var token = await _sessionStorage.GetItemAsStringAsync("jwtToken");
            if (!string.IsNullOrEmpty(token))
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

            var response = await base.SendAsync(request, cancellationToken);

            // No reintentar si:
            //  - La respuesta no es 401
            //  - El request original fue a /Refresh o /IniciarSesion (evita loops)
            var path = request.RequestUri?.AbsolutePath ?? "";
            if (response.StatusCode != HttpStatusCode.Unauthorized
                || path.Contains("/Refresh", StringComparison.OrdinalIgnoreCase)
                || path.Contains("/IniciarSesion", StringComparison.OrdinalIgnoreCase))
            {
                return response;
            }

            // Intentar refrescar (con bloqueo para que sea uno solo a la vez)
            await _refreshLock.WaitAsync(cancellationToken);
            try
            {
                // Verificar si entre tanto otro hilo ya refrescó el token
                var nuevoToken = await _sessionStorage.GetItemAsStringAsync("jwtToken");
                if (nuevoToken != token && !string.IsNullOrEmpty(nuevoToken))
                {
                    return await ReintentarConToken(request, nuevoToken, cancellationToken);
                }

                var refreshToken = await _sessionStorage.GetItemAsStringAsync("refreshToken");
                if (string.IsNullOrEmpty(refreshToken)) return response;

                using var refreshClient = new HttpClient { BaseAddress = request.RequestUri };
                var baseUri = new Uri(request.RequestUri!.GetLeftPart(UriPartial.Authority));
                refreshClient.BaseAddress = baseUri;

                var refreshResp = await refreshClient.PostAsJsonAsync(
                    "/api/Usuario/Refresh",
                    new RefreshRequestDTO { RefreshToken = refreshToken },
                    cancellationToken);

                if (!refreshResp.IsSuccessStatusCode) return response;

                var payload = await refreshResp.Content.ReadFromJsonAsync<ResponseDTO<LoginResponseDTO>>(cancellationToken: cancellationToken);
                if (payload == null || !payload.status || payload.value == null) return response;

                await _sessionStorage.SetItemAsStringAsync("jwtToken", payload.value.Token);
                if (!string.IsNullOrEmpty(payload.value.RefreshToken))
                    await _sessionStorage.SetItemAsStringAsync("refreshToken", payload.value.RefreshToken);

                return await ReintentarConToken(request, payload.value.Token, cancellationToken);
            }
            catch
            {
                return response;
            }
            finally
            {
                _refreshLock.Release();
            }
        }

        private async Task<HttpResponseMessage> ReintentarConToken(HttpRequestMessage original, string nuevoToken, CancellationToken ct)
        {
            // Clonar el request (no se puede reusar el original)
            var clon = new HttpRequestMessage(original.Method, original.RequestUri);
            foreach (var h in original.Headers)
            {
                if (h.Key.Equals("Authorization", StringComparison.OrdinalIgnoreCase)) continue;
                clon.Headers.TryAddWithoutValidation(h.Key, h.Value);
            }
            clon.Headers.Authorization = new AuthenticationHeaderValue("Bearer", nuevoToken);

            if (original.Content != null)
            {
                var bytes = await original.Content.ReadAsByteArrayAsync(ct);
                clon.Content = new ByteArrayContent(bytes);
                foreach (var h in original.Content.Headers)
                    clon.Content.Headers.TryAddWithoutValidation(h.Key, h.Value);
            }

            return await base.SendAsync(clon, ct);
        }
    }
}
