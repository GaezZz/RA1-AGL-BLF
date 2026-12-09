
using System.Collections.Concurrent;
using System.ComponentModel;
using System.Net.Http.Json;
using System.Text.Json;
using ModelContextProtocol.Server;

namespace NFL.MCPServer.Tools
{
    [McpServerToolType]
    public static class GestionTools
    {
        private static readonly HttpClient client = new HttpClient();

        private record PlanEliminacion(
            string Equipo,
            int[] Ids,
            DateTimeOffset Caducidad);

        private static readonly ConcurrentDictionary<string, PlanEliminacion>
            pendientes = new();

        private static async Task<JsonElement[]> ObtenerContratos()
        {
            return await client.GetFromJsonAsync<JsonElement[]>(
                "http://localhost:5143/api/contratos")
                ?? throw new Exception("No se han recibido datos.");
        }

        [McpServerTool(Name = "preparar_eliminacion_equipo")]
        [Description("Prepara la eliminacion de los contratos de un equipo cuando el usuario solicita borrarlos. No elimina datos.")]
        public static async Task<string> PrepararEliminacionEquipo(
            string equipo)
        {
            if (string.IsNullOrWhiteSpace(equipo))
                return "Debes indicar un equipo.";

            equipo = equipo.Trim();

            var contratos = await ObtenerContratos();

            var equipos = contratos
                .Select(c => c.GetProperty("team").GetString())
                .OfType<string>()
                .Where(e => !string.IsNullOrWhiteSpace(e))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            var equipoEncontrado = equipos.FirstOrDefault(e =>
                string.Equals(e, equipo,
                    StringComparison.OrdinalIgnoreCase));

            if (equipoEncontrado == null)
            {
                var coincidencias = equipos.Where(e =>
                    equipo.EndsWith(" " + e,
                        StringComparison.OrdinalIgnoreCase) ||
                    e.EndsWith(" " + equipo,
                        StringComparison.OrdinalIgnoreCase))
                    .ToList();

                if (coincidencias.Count > 1)
                    return "Especifica el equipo: " +
                           string.Join(", ", coincidencias);

                equipoEncontrado = coincidencias.FirstOrDefault();
            }

            if (equipoEncontrado == null)
                return "No se ha encontrado ese equipo.";

            var seleccionados = contratos.Where(c =>
                string.Equals(
                    c.GetProperty("team").GetString(),
                    equipoEncontrado,
                    StringComparison.OrdinalIgnoreCase))
                .ToList();

            if (seleccionados.Count == 0)
                return "No hay contratos para eliminar.";

            int[] ids = seleccionados
                .Select(c => c.GetProperty("idContrato").GetInt32())
                .Distinct()
                .ToArray();

            // Eliminar solicitudes caducadas
            foreach (var pendiente in pendientes)
            {
                if (pendiente.Value.Caducidad <= DateTimeOffset.UtcNow)
                    pendientes.TryRemove(pendiente.Key, out _);
            }

            // Crear un identificador unico de confirmacion
            string idConfirmacion = Guid.NewGuid().ToString("N");

            pendientes[idConfirmacion] = new PlanEliminacion(
                equipoEncontrado,
                ids,
                DateTimeOffset.UtcNow.AddMinutes(5));

            var ejemplos = seleccionados.Take(10)
                .Select(c =>
                    $"ID: {c.GetProperty("idContrato")} | " +
                    $"{c.GetProperty("player")}")
                .ToList();

            string mensaje =
                $"Operacion: Eliminar contratos\n" +
                $"Equipo: {equipoEncontrado}\n" +
                $"Contratos afectados: {ids.Length}\n\n" +
                string.Join("\n", ejemplos) +
                "\n\nPendiente de confirmacion." +
                "\nNo se ha eliminado ningun contrato.";

            return JsonSerializer.Serialize(new
            {
                tipo = "confirmacion_eliminacion",
                idConfirmacion,
                equipo = equipoEncontrado,
                total = ids.Length,
                mensaje
            });
        }

        [McpServerTool(Name = "confirmar_eliminacion_equipo")]
        [Description("Ejecuta una eliminacion previamente preparada y confirmada expresamente por el usuario.")]
        public static async Task<string> ConfirmarEliminacionEquipo(
            string idConfirmacion)
        {
            if (string.IsNullOrWhiteSpace(idConfirmacion))
                return "Confirmacion no valida.";

            if (!pendientes.TryRemove(idConfirmacion, out var plan))
                return "No existe una eliminacion pendiente.";

            if (plan.Caducidad <= DateTimeOffset.UtcNow)
                return "La confirmacion ha caducado.";

            var contratos = await ObtenerContratos();

            var idsActuales = contratos
                .Where(c => string.Equals(
                    c.GetProperty("team").GetString(),
                    plan.Equipo,
                    StringComparison.OrdinalIgnoreCase))
                .Select(c => c.GetProperty("idContrato").GetInt32())
                .ToHashSet();

            if (!idsActuales.SetEquals(plan.Ids))
                return "Los contratos han cambiado. Prepara la eliminacion de nuevo.";

            int eliminados = 0;

            foreach (int id in plan.Ids)
            {
                try
                {
                    using var respuesta = await client.DeleteAsync(
                        $"http://localhost:5143/api/contratos/{id}");

                    if (!respuesta.IsSuccessStatusCode)
                    {
                        return $"Eliminacion interrumpida.\n" +
                               $"Eliminados: {eliminados}\n" +
                               $"Error en contrato ID {id}: " +
                               $"{respuesta.StatusCode}";
                    }

                    eliminados++;
                }
                catch (HttpRequestException)
                {
                    return $"Error de conexion.\n" +
                           $"Eliminaciones confirmadas: {eliminados}\n" +
                           $"Comprueba el estado del contrato ID {id}.";
                }
                catch (TaskCanceledException)
                {
                    return $"Tiempo de espera agotado.\n" +
                           $"Eliminaciones confirmadas: {eliminados}\n" +
                           $"Comprueba el estado del contrato ID {id}.";
                }
            }

            return $"Eliminacion completada.\n" +
                   $"Equipo: {plan.Equipo}\n" +
                   $"Contratos eliminados: {eliminados}";
        }
    }
}
