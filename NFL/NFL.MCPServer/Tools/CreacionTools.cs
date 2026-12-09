
using System.Collections.Concurrent;
using System.ComponentModel;
using System.Globalization;
using System.Text.Json;
using ModelContextProtocol.Server;
using System.Text;

namespace NFL.MCPServer.Tools
{
    [McpServerToolType]
    public static class CreacionTools
    {
        private static readonly HttpClient client = new HttpClient();

        private record PlanCreacion(
            string Contrato,
            DateTimeOffset Caducidad);

        private static readonly ConcurrentDictionary<string, PlanCreacion>
            pendientes = new();

        [McpServerTool(Name = "confirmar_creacion_contrato")]
        [Description("Ejecuta la creacion de un contrato previamente confirmado por el usuario.")]
        public static async Task<string> ConfirmarCreacionContrato(
            string idConfirmacion)
        {
            if (string.IsNullOrWhiteSpace(idConfirmacion))
                return "Confirmacion no valida.";

            if (!pendientes.TryRemove(idConfirmacion, out var plan))
                return "No existe una creacion pendiente.";

            if (plan.Caducidad <= DateTimeOffset.UtcNow)
                return "La confirmacion ha caducado.";

            using var contenido = new StringContent(
                plan.Contrato,
                Encoding.UTF8,
                "application/json");

            using var respuesta = await client.PostAsync(
                "http://localhost:5143/api/contratos",
                contenido);

            string resultado =
                await respuesta.Content.ReadAsStringAsync();

            if (!respuesta.IsSuccessStatusCode)
            {
                return $"Error al crear el contrato: " +
                       $"{respuesta.StatusCode}\n{resultado}";
            }

            return "Contrato creado correctamente.\n" +
                   resultado;
        }

        [McpServerTool(Name = "preparar_creacion_contrato")]
        [Description("Prepara la creacion de un contrato nuevo. No inventes datos que no haya proporcionado el usuario. No guarda el contrato todavia.")]
        public static string PrepararCreacionContrato(
            string jugador,
            string equipo,

            [Description("Posicion NFL, por ejemplo QB, WR o RB")]
            string posicion,

            [Description("True si esta activo, false si esta inactivo")]
            bool activo,

            [Description("Año de firma del contrato")]
            int anioFirma,

            [Description("Duracion del contrato en años")]
            int duracion,

            [Description("Valor total en dolares completos")]
            decimal valor,

            [Description("Cantidad garantizada en dolares completos")]
            decimal garantizado,

            [Description("Fecha de nacimiento en formato yyyy-MM-dd")]
            string fechaNacimiento,

            [Description("Altura en metros")]
            decimal altura,

            [Description("Peso numerico en la unidad utilizada por el dataset")]
            decimal peso,

            [Description("Posicion en el draft, si se conoce")]
            int? draft = null)
        {
            if (string.IsNullOrWhiteSpace(jugador) ||
                string.IsNullOrWhiteSpace(equipo) ||
                string.IsNullOrWhiteSpace(posicion))
            {
                return "El jugador, equipo y posicion son obligatorios.";
            }

            if (duracion <= 0)
                return "La duracion debe ser superior a cero.";

            if (valor < 0 || garantizado < 0)
                return "Las cantidades no pueden ser negativas.";

            if (garantizado > valor)
            {
                return "La cantidad garantizada no puede superar " +
                       "el valor total.";
            }

            if (altura <= 0 || peso <= 0)
                return "La altura y el peso deben ser positivos.";

            if (anioFirma < 1920 ||
                anioFirma > DateTime.Today.Year + 1)
            {
                return "El año de firma no es valido.";
            }

            if (draft.HasValue && draft.Value <= 0)
                return "La posicion del draft debe ser positiva.";

            if (!DateTime.TryParseExact(
                fechaNacimiento,
                "yyyy-MM-dd",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out DateTime nacimiento))
            {
                return "La fecha de nacimiento debe tener " +
                       "el formato yyyy-MM-dd.";
            }

            if (nacimiento.Year < 1900 ||
                nacimiento.Date >= DateTime.Today ||
                nacimiento.Year > anioFirma)
            {
                return "La fecha de nacimiento no es valida.";
            }

            jugador = jugador.Trim();
            equipo = equipo.Trim();
            posicion = posicion.Trim().ToUpperInvariant();

            var contrato = new
            {
                player = jugador,
                team = equipo,
                position = posicion,
                isActive = activo,
                yearSigned = anioFirma,
                years = duracion,
                value = valor,
                guaranteed = garantizado,
                dateOfBirth = nacimiento,
                height = altura,
                weight = peso,
                draftOverall = draft
            };

            foreach (var pendiente in pendientes)
            {
                if (pendiente.Value.Caducidad <= DateTimeOffset.UtcNow)
                    pendientes.TryRemove(pendiente.Key, out _);
            }

            string idConfirmacion = Guid.NewGuid().ToString("N");

            pendientes[idConfirmacion] = new PlanCreacion(
                JsonSerializer.Serialize(contrato),
                DateTimeOffset.UtcNow.AddMinutes(5));

            string mensaje =
                $"Operacion: Crear contrato\n\n" +
                $"Jugador: {jugador}\n" +
                $"Equipo: {equipo}\n" +
                $"Posicion: {posicion}\n" +
                $"Activo: {(activo ? "Si" : "No")}\n" +
                $"Año de firma: {anioFirma}\n" +
                $"Duracion: {duracion} años\n" +
                $"Valor: {valor:N2} $\n" +
                $"Garantizado: {garantizado:N2} $\n" +
                $"Nacimiento: {nacimiento:dd/MM/yyyy}\n" +
                $"Altura: {altura} m\n" +
                $"Peso (unidad del dataset): {peso}\n" +
                $"Draft: {draft?.ToString() ?? "No indicado"}\n\n" +
                "Pendiente de confirmacion.\n" +
                "No se ha creado ningun contrato.";

            return JsonSerializer.Serialize(new
            {
                tipo = "confirmacion_creacion",
                idConfirmacion,
                jugador,
                equipo,
                mensaje
            });
        }
    }
}
