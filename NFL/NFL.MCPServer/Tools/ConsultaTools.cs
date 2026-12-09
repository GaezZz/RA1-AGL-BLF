
using System.ComponentModel;
using System.Net.Http.Json;
using System.Text.Json;
using ModelContextProtocol.Server;

namespace NFL.MCPServer.Tools
{
    [McpServerToolType]
    public static class ConsultaTools
    {
        private static readonly HttpClient client = new HttpClient();

        [McpServerTool(Name = "buscar_contratos")]
        [Description("Busca contratos combinando filtros de jugador, equipo, posicion, estado activo, valor, altura, duracion, año de firma y cantidad garantizada.")]
        public static async Task<string> BuscarContratos(
            string? jugador = null,
            string? equipo = null,

            [Description("Posicion NFL, por ejemplo QB, WR, RB")]
            string? posicion = null,

            bool? activo = null,

            [Description("Valor estrictamente superior en dolares completos")]
            decimal? valorSuperiorA = null,

            [Description("Valor estrictamente inferior en dolares completos")]
            decimal? valorInferiorA = null,

            [Description("Altura estrictamente superior en metros")]
            decimal? alturaSuperiorA = null,

            [Description("Altura estrictamente inferior en metros")]
            decimal? alturaInferiorA = null,

            [Description("Duracion minima del contrato en años, inclusive")]
            int? duracionMinima = null,

            [Description("Duracion maxima del contrato en años, inclusive")]
            int? duracionMaxima = null,

            [Description("Año exacto de firma del contrato")]
            int? anioFirma = null,

            [Description("Cantidad garantizada estrictamente superior en dolares completos")]
            decimal? garantizadoSuperiorA = null,

            [Description("Numero maximo de contratos a mostrar")]
            int limite = 20,

            [Description("True para los mas baratos y false para los mas caros")]
            bool ascendente = false)
        {
            var contratos = await client.GetFromJsonAsync<JsonElement[]>(
                "http://localhost:5143/api/contratos");

            if (contratos == null || contratos.Length == 0)
                return "No hay contratos registrados.";

            IEnumerable<JsonElement> consulta = contratos;

            if (!string.IsNullOrWhiteSpace(jugador))
            {
                consulta = consulta.Where(c =>
                    (c.GetProperty("player").GetString() ?? "")
                    .Contains(jugador.Trim(),
                        StringComparison.OrdinalIgnoreCase));
            }

            if (!string.IsNullOrWhiteSpace(equipo))
            {
                equipo = equipo.Trim();

                consulta = consulta.Where(c =>
                {
                    string nombre =
                        c.GetProperty("team").GetString() ?? "";

                    return nombre.Length > 0 &&
                        (nombre.Equals(equipo,
                            StringComparison.OrdinalIgnoreCase) ||
                        equipo.EndsWith(" " + nombre,
                            StringComparison.OrdinalIgnoreCase));
                });
            }

            if (!string.IsNullOrWhiteSpace(posicion))
            {
                consulta = consulta.Where(c =>
                    string.Equals(
                        c.GetProperty("position").GetString(),
                        posicion.Trim(),
                        StringComparison.OrdinalIgnoreCase));
            }

            if (activo.HasValue)
            {
                consulta = consulta.Where(c =>
                    c.GetProperty("isActive").GetBoolean()
                    == activo.Value);
            }

            if (valorSuperiorA.HasValue)
            {
                consulta = consulta.Where(c =>
                    c.GetProperty("value").GetDecimal()
                    > valorSuperiorA.Value);
            }

            if (valorInferiorA.HasValue)
            {
                consulta = consulta.Where(c =>
                    c.GetProperty("value").GetDecimal()
                    < valorInferiorA.Value);
            }

            if (alturaSuperiorA.HasValue)
            {
                consulta = consulta.Where(c =>
                    c.GetProperty("height").TryGetDecimal(out decimal altura)
                    && altura > 0
                    && altura > alturaSuperiorA.Value);
            }

            if (alturaInferiorA.HasValue)
            {
                consulta = consulta.Where(c =>
                    c.GetProperty("height").TryGetDecimal(out decimal altura)
                    && altura > 0
                    && altura < alturaInferiorA.Value);
            }

            if (duracionMinima.HasValue)
            {
                consulta = consulta.Where(c =>
                    c.GetProperty("years").GetInt32()
                    >= duracionMinima.Value);
            }

            if (duracionMaxima.HasValue)
            {
                consulta = consulta.Where(c =>
                    c.GetProperty("years").GetInt32()
                    <= duracionMaxima.Value);
            }

            if (anioFirma.HasValue)
            {
                consulta = consulta.Where(c =>
                    c.GetProperty("yearSigned").GetInt32()
                    == anioFirma.Value);
            }

            if (garantizadoSuperiorA.HasValue)
            {
                consulta = consulta.Where(c =>
                    c.GetProperty("guaranteed").TryGetDecimal(out decimal garantizado)
                    && garantizado > garantizadoSuperiorA.Value);
            }

            int total = consulta.Count();

            if (total == 0)
                return "No se han encontrado contratos.";

            limite = Math.Clamp(limite, 1, 100);

            if (ascendente)
            {
                consulta = consulta.OrderBy(c =>
                    c.GetProperty("value").GetDecimal());
            }
            else
            {
                consulta = consulta.OrderByDescending(c =>
                    c.GetProperty("value").GetDecimal());
            }

            var resultados = consulta.Take(limite)
                .Select(c =>
                    $"ID: {c.GetProperty("idContrato")} | " +
                    $"{c.GetProperty("player")} | " +
                    $"{c.GetProperty("team")} | " +
                    $"{c.GetProperty("position")}\n" +
                    $"Valor: {c.GetProperty("value").GetDecimal():N2} $ | " +
                    $"Garantizado: {c.GetProperty("guaranteed")} $\n" +
                    $"Altura: {c.GetProperty("height")} m | " +
                    $"Duracion: {c.GetProperty("years")} años | " +
                    $"Firma: {c.GetProperty("yearSigned")}\n")
                .ToList();

            return $"Contratos encontrados: {total}\n" +
                   $"Mostrando: {resultados.Count}\n\n" +
                   string.Join("\n", resultados);
        }
    }
}
