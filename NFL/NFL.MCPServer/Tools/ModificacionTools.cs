
using System.Collections.Concurrent;
using System.ComponentModel;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using ModelContextProtocol.Server;

namespace NFL.MCPServer.Tools
{
    [McpServerToolType]
    public static class ModificacionTools
    {
        private static readonly HttpClient client = new HttpClient();

        private record PlanModificacion(
            int Id,
            string Original,
            string Modificado,
            DateTimeOffset Caducidad);

        private static readonly ConcurrentDictionary<string, PlanModificacion>
            pendientes = new();

        [McpServerTool(Name = "preparar_modificacion_contrato")]
        [Description("Prepara la modificacion de un contrato por ID. Solo modifica los campos solicitados expresamente. No inventes el ID. No guarda cambios todavia.")]
        public static async Task<string> PrepararModificacionContrato(
            int idContrato,
            [Description("Nuevo valor total en dolares completos")]
            decimal? valor = null,
            [Description("Nueva cantidad garantizada en dolares completos")]
            decimal? garantizado = null,
            [Description("Nueva duracion del contrato en años")]
            int? duracion = null,
            [Description("Nuevo equipo, usando nombres cortos")]
            string? equipo = null,
            [Description("True para activo y false para inactivo")]
            bool? activo = null)
        {
            if (idContrato <= 0)
                return "El ID del contrato no es valido.";

            using var respuesta = await client.GetAsync(
                $"http://localhost:5143/api/contratos/{idContrato}");

            if (respuesta.StatusCode == HttpStatusCode.NotFound)
                return "No se ha encontrado ese contrato.";

            respuesta.EnsureSuccessStatusCode();

            string original =
                await respuesta.Content.ReadAsStringAsync();

            var contrato = JsonNode.Parse(original)?.AsObject();

            if (contrato == null)
                return "No se ha podido obtener el contrato.";

            string jugador = contrato["player"]?.ToString() ?? "";

            var cambios = new List<string>();

            void Cambiar(string campo, JsonNode? nuevoValor)
            {
                if (JsonNode.DeepEquals(contrato[campo], nuevoValor))
                    return;

                cambios.Add(
                    $"{campo}: {contrato[campo]} -> {nuevoValor}");

                contrato[campo] = nuevoValor;
            }

            if (valor.HasValue)
            {
                if (valor.Value < 0)
                    return "El valor no puede ser negativo.";

                Cambiar("value", JsonValue.Create(valor.Value));
            }

            if (garantizado.HasValue)
            {
                if (garantizado.Value < 0)
                    return "La cantidad garantizada no puede ser negativa.";

                Cambiar("guaranteed",
                    JsonValue.Create(garantizado.Value));
            }

            if (duracion.HasValue)
            {
                if (duracion.Value <= 0)
                    return "La duracion debe ser superior a cero.";

                Cambiar("years", JsonValue.Create(duracion.Value));
            }

            if (equipo != null)
            {
                if (string.IsNullOrWhiteSpace(equipo))
                    return "El equipo no puede estar vacio.";

                Cambiar("team", JsonValue.Create(equipo.Trim()));
            }

            if (activo.HasValue)
            {
                Cambiar("isActive", JsonValue.Create(activo.Value));
            }

            decimal valorFinal =
                contrato["value"]?.GetValue<decimal>() ?? 0;

            decimal garantizadoFinal =
                contrato["guaranteed"]?.GetValue<decimal>() ?? 0;

            if (garantizadoFinal > valorFinal)
            {
                return "La cantidad garantizada no puede superar " +
                       "el valor total del contrato.";
            }

            if (cambios.Count == 0)
                return "No se han indicado cambios nuevos.";

            foreach (var pendiente in pendientes)
            {
                if (pendiente.Value.Caducidad <= DateTimeOffset.UtcNow)
                    pendientes.TryRemove(pendiente.Key, out _);
            }

            string idConfirmacion = Guid.NewGuid().ToString("N");

            pendientes[idConfirmacion] = new PlanModificacion(
                idContrato,
                original,
                contrato.ToJsonString(),
                DateTimeOffset.UtcNow.AddMinutes(5));

            string mensaje =
                $"Operacion: Modificar contrato\n" +
                $"ID: {idContrato}\n" +
                $"Jugador: {jugador}\n\n" +
                $"Cambios solicitados:\n" +
                string.Join("\n", cambios) +
                "\n\nPendiente de confirmacion." +
                "\nNo se ha modificado ningun contrato.";

            return JsonSerializer.Serialize(new
            {
                tipo = "confirmacion_modificacion",
                idConfirmacion,
                idContrato,
                jugador,
                cambios,
                mensaje
            });
        }

        [McpServerTool(Name = "confirmar_modificacion_contrato")]
        [Description("Ejecuta una modificacion previamente confirmada por el usuario.")]
        public static async Task<string> ConfirmarModificacionContrato(
            string idConfirmacion)
        {
            if (string.IsNullOrWhiteSpace(idConfirmacion))
                return "Confirmacion no valida.";

            if (!pendientes.TryRemove(idConfirmacion, out var plan))
                return "No existe una modificacion pendiente.";

            if (plan.Caducidad <= DateTimeOffset.UtcNow)
                return "La confirmacion ha caducado.";

            string url =
                $"http://localhost:5143/api/contratos/{plan.Id}";

            using var respuestaActual = await client.GetAsync(url);

            if (respuestaActual.StatusCode == HttpStatusCode.NotFound)
                return "El contrato ya no existe.";

            respuestaActual.EnsureSuccessStatusCode();

            string actual =
                await respuestaActual.Content.ReadAsStringAsync();

            if (!JsonNode.DeepEquals(
                JsonNode.Parse(actual),
                JsonNode.Parse(plan.Original)))
            {
                return "El contrato ha cambiado. " +
                       "Prepara la modificacion de nuevo.";
            }

            using var contenido = new StringContent(
                plan.Modificado,
                Encoding.UTF8,
                "application/json");

            using var respuesta = await client.PutAsync(
                url, contenido);

            if (!respuesta.IsSuccessStatusCode)
            {
                return $"Error al modificar el contrato: " +
                       $"{respuesta.StatusCode}";
            }

            return $"Contrato modificado correctamente.\n" +
                   $"ID: {plan.Id}";
        }
    }
}
