
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

//modificacion usando options
using Microsoft.Extensions.Options;
using NFL.API.Options;

namespace NFL.API.MCPClient
{
    public class EnrutadorLLM
    {
        private static readonly HttpClient http = new HttpClient();

        // parte usando options
        private readonly McpSettings _settings;

        public EnrutadorLLM(IOptions<McpSettings> options)
        {
            _settings = options.Value;
        }

        public async Task<string> Consultar(string pregunta)
        {
            var transporte = new HttpClientTransport(
                new HttpClientTransportOptions
                {
                    Endpoint = new Uri(_settings.Endpoint)
                });

            await using var cliente = await McpClient.CreateAsync(transporte);

            string[] permitidas =
            {
                "contar_contratos",
                "contrato_mas_caro",
                "contar_activos",
                "buscar_por_equipo",
                "valor_medio",
                "contratos_superiores",
                "buscar_contratos",
                "preparar_eliminacion_equipo",
                "preparar_modificacion_contrato",
                "preparar_creacion_contrato"
            };

            var herramientas = (await cliente.ListToolsAsync())
                .Where(h => permitidas.Contains(h.Name))
                .ToList();

            var tools = herramientas.Select(h => new
            {
                type = "function",
                function = new
                {
                    name = h.Name,
                    description = h.Description,
                    parameters = h.JsonSchema
                }
            }).ToArray();

            var peticion = new
            {
                model = _settings.Modelo, //cambio usando options

                messages = new[]
                {
                    new
                    {
                        role = "system",
                        content = "Eres un asistente especializado en contratos de la NFL. " +
                                  "Interpreta las preguntas del usuario en lenguaje natural. " +
                                  "Selecciona la herramienta adecuada para responder. " +
                                  "No inventes datos ni parametros. " +
                                  "Los equipos se identifican por nombres como Chiefs, Bills o Cowboys. " +
                                  "Las cantidades monetarias se expresan en dolares completos. " +
                                  "Convierte los millones y miles a su valor numerico completo. " +
                                  "200 millones son 200000000 y 500 mil son 500000. " +
                                  "Si el usuario solicita un numero concreto de contratos, " +
                                  "incluye siempre el parametro limite en buscar_contratos. " +
                                  "Por ejemplo, los 5 contratos mas caros significa limite 5 y ascendente false. " +
                                  "Los 10 contratos mas baratos significa limite 10 y ascendente true. " +
                                  "Respeta todos los filtros solicitados. " +
                                  "Si ninguna herramienta permite resolver la consulta, no ejecutes ninguna."
                    },
                    new
                    {
                        role = "user",
                        content = pregunta
                    }
                },

                tools,
                temperature = 0,
                stream = false
            };

            using var response = await http.PostAsJsonAsync(
                "http://localhost:1234/v1/chat/completions",
                peticion);

            response.EnsureSuccessStatusCode();

            string json = await response.Content.ReadAsStringAsync();

            using var documento = JsonDocument.Parse(json);

            var mensaje = documento.RootElement
                .GetProperty("choices")[0]
                .GetProperty("message");

            if (!mensaje.TryGetProperty("tool_calls", out var llamadas)
                || llamadas.ValueKind != JsonValueKind.Array
                || llamadas.GetArrayLength() == 0)
            {
                return "No se ha encontrado una herramienta para esa consulta.";
            }

            if (llamadas.GetArrayLength() != 1)
            {
                return "Realiza una sola consulta cada vez.";
            }

            var funcion = llamadas[0].GetProperty("function");

            string nombre = funcion.GetProperty("name").GetString() ?? "";

            if (!herramientas.Any(h => h.Name == nombre))
            {
                return "Herramienta no permitida.";
            }

            string argumentosJson = funcion
                .GetProperty("arguments").GetString() ?? "{}";

            var argumentos = JsonSerializer.Deserialize<
                Dictionary<string, object?>>(argumentosJson)
                ?? new Dictionary<string, object?>();

            // Comprobar el limite solicitado por el usuario
            if (nombre == "buscar_contratos")
            {
                var coincidencia = Regex.Match(
                    pregunta,
                    @"\b(?:los|dime|dame|muestra|muéstrame|enséñame|lista)\s+([0-9]+)\s+contratos\b",
                    RegexOptions.IgnoreCase);

                if (coincidencia.Success)
                {
                    if (!int.TryParse(coincidencia.Groups[1].Value,
                        out int limite) || limite < 1 || limite > 100)
                    {
                        return "El limite debe estar entre 1 y 100 contratos.";
                    }

                    argumentos["limite"] = limite;
                }
            }

            var resultado = await cliente.CallToolAsync(
                nombre, argumentos);

            string respuesta = string.Join("\n",
                resultado.Content
                    .OfType<TextContentBlock>()
                    .Select(c => c.Text));

            if (resultado.IsError == true)
            {
                throw new Exception(respuesta);
            }

            return respuesta;
        }
    }
}
