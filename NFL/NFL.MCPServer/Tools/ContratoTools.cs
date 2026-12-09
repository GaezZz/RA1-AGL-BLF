
using System.ComponentModel;
using System.Net.Http.Json;
using System.Text.Json;
using ModelContextProtocol.Server;

namespace NFL.MCPServer.Tools
{
    [McpServerToolType]
    public static class ContratoTools
    {
        private static readonly HttpClient client = new HttpClient();

        private static async Task<JsonElement[]> ObtenerContratos()
        {
            var contratos = await client.GetFromJsonAsync<JsonElement[]>(
                "http://localhost:5143/api/contratos");

            return contratos ?? Array.Empty<JsonElement>();
        }

        [McpServerTool(Name = "echo")]
        [Description("Devuelve el mensaje recibido para comprobar la conexion")]
        public static string Echo(string message)
        {
            return $"Echo: {message}";
        }

        [McpServerTool(Name = "contar_contratos")]
        [Description("Obtiene el numero total de contratos registrados")]
        public static async Task<string> ContarContratos()
        {
            var contratos = await ObtenerContratos();

            return $"Hay {contratos.Length} contratos registrados.";
        }

        [McpServerTool(Name = "contrato_mas_caro")]
        [Description("Obtiene el jugador con el contrato de mayor valor")]
        public static async Task<string> ContratoMasCaro()
        {
            var contratos = await ObtenerContratos();

            if (contratos.Length == 0)
                return "No hay contratos registrados.";

            var contrato = contratos
                .OrderByDescending(c => c.GetProperty("value").GetDecimal())
                .First();

            return $"Jugador: {contrato.GetProperty("player")}\n" +
                   $"Equipo: {contrato.GetProperty("team")}\n" +
                   $"Valor: {contrato.GetProperty("value").GetDecimal():N2} $";
        }

        [McpServerTool(Name = "contar_activos")]
        [Description("Cuenta los contratos de jugadores que estan activos")]
        public static async Task<string> ContarActivos()
        {
            var contratos = await ObtenerContratos();

            int activos = contratos.Count(
                c => c.GetProperty("isActive").GetBoolean());

            return $"Hay {activos} contratos de jugadores activos.";
        }

        [McpServerTool(Name = "buscar_por_equipo")]
        [Description("Busca los jugadores de un equipo por su nombre corto o completo")]
        public static async Task<string> BuscarPorEquipo(string equipo)
        {
            var contratos = await ObtenerContratos();

            equipo = equipo.Trim();

            if (string.IsNullOrWhiteSpace(equipo))
                return "Introduce el nombre de un equipo.";

            var equipos = contratos
                .Select(c => c.GetProperty("team").GetString())
                .OfType<string>()
                .Where(e => !string.IsNullOrWhiteSpace(e))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            var equipoEncontrado = equipos.FirstOrDefault(e =>
                string.Equals(e, equipo, StringComparison.OrdinalIgnoreCase));

            if (equipoEncontrado == null)
            {
                var coincidencias = equipos.Where(e =>
                    equipo.EndsWith(" " + e, StringComparison.OrdinalIgnoreCase) ||
                    e.EndsWith(" " + equipo, StringComparison.OrdinalIgnoreCase))
                    .ToList();

                if (coincidencias.Count > 1)
                    return "Especifica el equipo: " +
                           string.Join(", ", coincidencias);

                equipoEncontrado = coincidencias.FirstOrDefault();
            }

            if (equipoEncontrado == null)
                return "No se han encontrado jugadores de ese equipo.";

            var jugadores = contratos
                .Where(c => string.Equals(
                    c.GetProperty("team").GetString(),
                    equipoEncontrado,
                    StringComparison.OrdinalIgnoreCase))
                .Select(c => c.GetProperty("player").GetString())
                .Distinct()
                .ToList();

            return $"Jugadores de {equipoEncontrado}:\n" +
                   $"Total de jugadores: {jugadores.Count}\n\n" +
                   string.Join("\n", jugadores);
        }

        [McpServerTool(Name = "valor_medio")]
        [Description("Calcula el valor medio de los contratos")]
        public static async Task<string> ValorMedio()
        {
            var contratos = await ObtenerContratos();

            if (contratos.Length == 0)
                return "No hay contratos registrados.";

            decimal media = contratos.Average(
                c => c.GetProperty("value").GetDecimal());

            return $"El valor medio de los contratos es {media:N2} $.";
        }

        [McpServerTool(Name = "contratos_superiores")]
        [Description("Busca contratos cuyo valor supera una cantidad en dolares completos")]
        public static async Task<string> ContratosSuperiores(decimal cantidad)
        {
            var contratos = await ObtenerContratos();

            var resultados = contratos
                .Where(c => c.GetProperty("value").GetDecimal() > cantidad)
                .OrderByDescending(c => c.GetProperty("value").GetDecimal())
                .Select(c => $"{c.GetProperty("player")}: " +
                    $"{c.GetProperty("value").GetDecimal():N2} $")
                .ToList();

            if (resultados.Count == 0)
                return "No hay contratos que superen esa cantidad.";

            return $"Contratos encontrados: {resultados.Count}\n" +
                   string.Join("\n", resultados);
        }
    }
}
