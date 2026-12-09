
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

namespace NFL.API.MCPClient
{
    public class ClienteMCP
    {
        public async Task<string> EjecutarHerramienta(
            string herramienta,
            Dictionary<string, object?> argumentos)
        {
            var transporte = new HttpClientTransport(
                new HttpClientTransportOptions
                {
                    Endpoint = new Uri("http://127.0.0.1:5080/mcp")
                });

            await using var cliente = await McpClient.CreateAsync(transporte);

            var resultado = await cliente.CallToolAsync(
                herramienta, argumentos);

            string respuesta = string.Join("\n", resultado.Content
                .OfType<TextContentBlock>()
                .Select(c => c.Text));

            if (resultado.IsError == true)
            {
                throw new Exception(respuesta);
            }

            return respuesta;
        }

        public async Task<string> ProbarConexion(string mensaje)
        {
            return await EjecutarHerramienta(
                "echo",
                new Dictionary<string, object?>
                {
                    ["message"] = mensaje
                });
        }
    }
}
