
using System.Globalization;
using System.Text.RegularExpressions;

namespace NFL.API.MCPClient
{
    public class EnrutadorReglas
    {
        public string? ObtenerHerramienta(
            string pregunta,
            out Dictionary<string, object?> argumentos)
        {
            argumentos = new Dictionary<string, object?>();

            string original = pregunta.Trim()
                .Trim('¿', '?', '.', '¡', '!')
                .Trim();

            pregunta = original.ToLowerInvariant()
                .Replace("á", "a")
                .Replace("é", "e")
                .Replace("í", "i")
                .Replace("ó", "o")
                .Replace("ú", "u");

            pregunta = Regex.Replace(pregunta, @"\s+", " ");

            // REGLA 1: Contar contratos
            if (pregunta == "cuantos contratos hay" ||
                pregunta == "cuantos contratos tenemos" ||
                pregunta == "cuantos contratos tenemos almacenados" ||
                pregunta == "numero total de contratos" ||
                pregunta == "total de contratos")
            {
                return "contar_contratos";
            }

            // REGLA 2: Contrato mas caro
            if (pregunta == "cual es el contrato mas caro" ||
                pregunta == "contrato mas caro" ||
                pregunta == "dime el contrato mas caro" ||
                pregunta == "contrato de mayor valor")
            {
                return "contrato_mas_caro";
            }

            // REGLA 3: Contratos de jugadores activos
            if (pregunta == "cuantos contratos activos hay" ||
                pregunta == "numero de contratos activos" ||
                pregunta == "total de contratos activos")
            {
                return "contar_activos";
            }

            // REGLA 4: Buscar jugadores por equipo
            var equipo = Regex.Match(
                pregunta,
                @"^jugadores del equipo ([a-z0-9]+)$");

            if (equipo.Success)
            {
                argumentos["equipo"] = equipo.Groups[1].Value;

                return "buscar_por_equipo";
            }

            // REGLA 5: Valor medio de los contratos
            if (pregunta == "valor medio de los contratos" ||
                pregunta == "cual es el valor medio de los contratos" ||
                pregunta == "promedio de los contratos" ||
                pregunta == "media de los contratos")
            {
                return "valor_medio";
            }

            // REGLA 6: Contratos superiores a una cantidad
            var cantidadTexto = Regex.Match(
                pregunta,
                @"^contratos superiores a ([0-9]+)(?: dolares)?$");

            if (cantidadTexto.Success)
            {
                if (decimal.TryParse(
                    cantidadTexto.Groups[1].Value,
                    NumberStyles.None,
                    CultureInfo.InvariantCulture,
                    out decimal cantidad))
                {
                    argumentos["cantidad"] = cantidad;

                    return "contratos_superiores";
                }
            }

            // Si ninguna regla coincide, el modo hibrido usa el LLM
            return null;
        }
    }
}
