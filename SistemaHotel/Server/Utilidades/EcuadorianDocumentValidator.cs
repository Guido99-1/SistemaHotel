using System;
using System.Linq;

namespace SistemaHotel.Server.Utilidades
{
    /// <summary>
    /// Validador simple de documentos.
    /// Solo verifica la cantidad de caracteres, sin algoritmo de dígito verificador:
    ///   - Cédula:    exactamente 10 dígitos numéricos
    ///   - RUC:       exactamente 13 dígitos numéricos
    ///   - Pasaporte: entre 5 y 20 caracteres alfanuméricos
    /// </summary>
    public static class EcuadorianDocumentValidator
    {
        public static (bool Valido, string Mensaje) Validar(string tipoDocumento, string numero)
        {
            if (string.IsNullOrWhiteSpace(tipoDocumento))
                return (false, "El tipo de documento es obligatorio.");

            if (string.IsNullOrWhiteSpace(numero))
                return (false, "El número de documento es obligatorio.");

            numero = numero.Trim();
            tipoDocumento = tipoDocumento.Trim().ToUpperInvariant();

            return tipoDocumento switch
            {
                "CÉDULA" or "CEDULA" => ValidarCedula(numero),
                "RUC" => ValidarRuc(numero),
                "PASAPORTE" => ValidarPasaporte(numero),
                _ => (false, $"Tipo de documento no soportado: {tipoDocumento}. Usar Cédula, RUC o Pasaporte.")
            };
        }

        public static (bool Valido, string Mensaje) ValidarCedula(string cedula)
        {
            if (string.IsNullOrWhiteSpace(cedula))
                return (false, "La cédula es obligatoria.");

            if (cedula.Length != 10 || !cedula.All(char.IsDigit))
                return (false, "La cédula debe tener exactamente 10 dígitos numéricos.");

            return (true, "Cédula válida.");
        }

        public static (bool Valido, string Mensaje) ValidarRuc(string ruc)
        {
            if (string.IsNullOrWhiteSpace(ruc))
                return (false, "El RUC es obligatorio.");

            if (ruc.Length != 13 || !ruc.All(char.IsDigit))
                return (false, "El RUC debe tener exactamente 13 dígitos numéricos.");

            return (true, "RUC válido.");
        }

        public static (bool Valido, string Mensaje) ValidarPasaporte(string pasaporte)
        {
            if (string.IsNullOrWhiteSpace(pasaporte))
                return (false, "El pasaporte es obligatorio.");

            pasaporte = pasaporte.Trim();

            if (pasaporte.Length < 5 || pasaporte.Length > 20)
                return (false, "El pasaporte debe tener entre 5 y 20 caracteres.");

            if (!pasaporte.All(c => char.IsLetterOrDigit(c) || c == '-'))
                return (false, "El pasaporte solo puede contener letras, dígitos y guiones.");

            return (true, "Pasaporte válido.");
        }
    }
}
