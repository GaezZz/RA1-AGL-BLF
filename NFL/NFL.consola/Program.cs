
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.Text;
using System.Net.Http.Headers;
using System.IO;
using System.Globalization;

internal class Program
{
    static readonly HttpClient client = new HttpClient();
    static string jwtToken = "";

    static async Task Main(string[] args)
    {
        Console.WriteLine("=== INICIO DE SESION NFL ===");

        bool autenticado = await AutenticarYObtenerToken();

        if (!autenticado)
        {
            Console.WriteLine("No se ha podido iniciar sesion.");
            return;
        }

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", jwtToken);

        Console.WriteLine("Sesion iniciada correctamente.");

        while (true)
        {
            Console.WriteLine("\n=== CONTRATOS NFL ===");
            Console.WriteLine("1. Obtener todos los contratos");
            Console.WriteLine("2. Obtener un contrato por ID");
            Console.WriteLine("3. Crear un contrato");
            Console.WriteLine("4. Actualizar un contrato");
            Console.WriteLine("5. Eliminar un contrato");
            Console.WriteLine("6. Importar dataset");
            Console.WriteLine("7. Realizar consulta MCP");
            Console.WriteLine("0. Salir");
            Console.Write("Elige una opcion: ");

            var opcion = Console.ReadLine();

            switch (opcion)
            {
                case "1":
                    await ObtenerContratos();
                    break;
                case "2":
                    Console.Write("Introduce el ID del contrato: ");
                    var id = Console.ReadLine() ?? "";
                    await ObtenerContratoPorId(id);
                    break;
                case "3":
                    await CrearContrato();
                    break;
                case "4":
                    await ActualizarContrato();
                    break;
                case "5":
                    await EliminarContrato();
                    break;
                case "6":
                    await ImportarCSV();
                    break;
                case "7":
                    await ConsultarMCP();
                    break;
                case "0":
                    return;
                default:
                    Console.WriteLine("Opcion no valida.");
                    break;
            }
        }
    }

    static async Task<bool> AutenticarYObtenerToken()
    {
        Console.Write("Nombre de usuario: ");
        var username = Console.ReadLine();
        Console.Write("Contraseña: ");
        var password = Console.ReadLine();

        var credenciales = new { User = username, Password = password };
        var json = JsonConvert.SerializeObject(credenciales);
        var data = new StringContent(json, Encoding.UTF8, "application/json");

        try
        {
            HttpResponseMessage response = await client.PostAsync("http://localhost:5143/api/auth/login", data);

            if (response.IsSuccessStatusCode)
            {
                var result = await response.Content.ReadAsStringAsync();
                var tokenResponse = JsonConvert.DeserializeObject<JObject>(result);
                jwtToken = tokenResponse?["token"]?.ToString() ?? "";

                if (string.IsNullOrEmpty(jwtToken)) return false;

                return true;
            }

            Console.WriteLine("Error de autenticacion: " + response.StatusCode);
            return false;
        }
        catch (Exception ex)
        {
            Console.WriteLine("Error: " + ex.Message);
            return false;
        }
    }

    static async Task ObtenerContratos()
    {
        try
        {
            HttpResponseMessage response = await client.GetAsync("http://localhost:5143/api/contratos");

            if (response.IsSuccessStatusCode)
            {
                var responseBody = await response.Content.ReadAsStringAsync();
                var contratos = JsonConvert.DeserializeObject<JArray>(responseBody);

                if (contratos == null) return;

                foreach (var contrato in contratos)
                {
                    Console.WriteLine($"ID: {contrato["idContrato"]}");
                    Console.WriteLine($"Jugador: {contrato["player"]}");
                    Console.WriteLine($"Equipo: {contrato["team"]}");
                    Console.WriteLine("----------------------");
                }
            }
            else
            {
                Console.WriteLine("Error al obtener los contratos.");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine("Error: " + ex.Message);
        }
    }

    static async Task ObtenerContratoPorId(string id)
    {
        if (!int.TryParse(id, out int numeroId) || numeroId <= 0)
        {
            Console.WriteLine("El ID debe ser un numero entero positivo.");
            return;
        }

        try
        {
            HttpResponseMessage response = await client.GetAsync($"http://localhost:5143/api/contratos/{id}");

            if (response.IsSuccessStatusCode)
            {
                var responseBody = await response.Content.ReadAsStringAsync();
                var contrato = JsonConvert.DeserializeObject<JObject>(responseBody);

                if (contrato == null) return;

                Console.WriteLine($"ID: {contrato["idContrato"]}");
                Console.WriteLine($"Jugador: {contrato["player"]}");
                Console.WriteLine($"Equipo: {contrato["team"]}");
                Console.WriteLine($"Posicion: {contrato["position"]}");
                Console.WriteLine($"Activo: {contrato["isActive"]}");
                Console.WriteLine($"Año de firma: {contrato["yearSigned"]}");
                Console.WriteLine($"Años de contrato: {contrato["years"]}");
                Console.WriteLine($"Valor: {contrato["value"]}");
                Console.WriteLine($"Garantizado: {contrato["guaranteed"]}");
                Console.WriteLine($"Fecha de nacimiento: {contrato["dateOfBirth"]}");
                Console.WriteLine($"Altura: {contrato["height"]}");
                Console.WriteLine($"Peso: {contrato["weight"]}");
                Console.WriteLine($"Draft: {contrato["draftOverall"]}");
            }
            else
            {
                Console.WriteLine($"Error al obtener el contrato con ID {id}. Codigo de estado: {response.StatusCode}");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine("Error: " + ex.Message);
        }
    }

    // Lee y valida los datos para crear o actualizar un contrato.
    static object? LeerDatosContrato()
    {
        Console.Write("Jugador: ");
        string player = Console.ReadLine()?.Trim() ?? "";
        Console.Write("Equipo: ");
        string team = Console.ReadLine()?.Trim() ?? "";
        Console.Write("Posicion: ");
        string position = Console.ReadLine()?.Trim() ?? "";

        if (string.IsNullOrWhiteSpace(player) ||
            string.IsNullOrWhiteSpace(team) ||
            string.IsNullOrWhiteSpace(position))
        {
            Console.WriteLine("Jugador, equipo y posicion son obligatorios.");
            return null;
        }

        Console.Write("Activo (true/false): ");
        if (!bool.TryParse(Console.ReadLine(), out bool isActive))
        {
            Console.WriteLine("Introduce true o false.");
            return null;
        }

        Console.Write("Año de firma: ");
        if (!int.TryParse(Console.ReadLine(), out int yearSigned) ||
            yearSigned < 1920 || yearSigned > DateTime.Today.Year + 1)
        {
            Console.WriteLine("El año de firma no es valido.");
            return null;
        }

        Console.Write("Años de contrato: ");
        if (!int.TryParse(Console.ReadLine(), out int years) || years <= 0)
        {
            Console.WriteLine("La duracion debe ser un numero entero positivo.");
            return null;
        }

        Console.Write("Valor del contrato ($): ");
        if (!LeerDecimal(Console.ReadLine(), out decimal value) || value < 0)
        {
            Console.WriteLine("El valor debe ser un numero no negativo.");
            return null;
        }

        Console.Write("Cantidad garantizada ($): ");
        if (!LeerDecimal(Console.ReadLine(), out decimal guaranteed) ||
            guaranteed < 0 || guaranteed > value)
        {
            Console.WriteLine("La cantidad garantizada debe estar entre cero y el valor total.");
            return null;
        }

        Console.Write("Fecha de nacimiento (dd/mm/aaaa): ");
        if (!DateTime.TryParseExact(Console.ReadLine()?.Trim(), "dd/MM/yyyy",
            CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime dateOfBirth) ||
            dateOfBirth.Year < 1900 || dateOfBirth.Date >= DateTime.Today ||
            dateOfBirth.Year > yearSigned)
        {
            Console.WriteLine("Introduce una fecha de nacimiento valida (dd/mm/aaaa).");
            return null;
        }

        Console.Write("Altura (metros): ");
        if (!LeerDecimal(Console.ReadLine(), out decimal height) || height <= 0)
        {
            Console.WriteLine("La altura debe ser un numero positivo.");
            return null;
        }

        Console.Write("Peso (unidad del dataset): ");
        if (!LeerDecimal(Console.ReadLine(), out decimal weight) || weight <= 0)
        {
            Console.WriteLine("El peso debe ser un numero positivo.");
            return null;
        }

        Console.Write("Posicion en el draft (vacio si no tiene): ");
        string? draft = Console.ReadLine();
        int? draftOverall = null;
        if (!string.IsNullOrWhiteSpace(draft))
        {
            if (!int.TryParse(draft, out int numeroDraft) || numeroDraft <= 0)
            {
                Console.WriteLine("La posicion en el draft debe ser un entero positivo.");
                return null;
            }
            draftOverall = numeroDraft;
        }

        return new
        {
            Player = player,
            Team = team,
            Position = position,
            IsActive = isActive,
            YearSigned = yearSigned,
            Years = years,
            Value = value,
            Guaranteed = guaranteed,
            DateOfBirth = dateOfBirth,
            Height = height,
            Weight = weight,
            DraftOverall = draftOverall
        };
    }

    static bool LeerDecimal(string? texto, out decimal numero)
    {
        return decimal.TryParse(
            texto?.Trim().Replace(',', '.'),
            NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign,
            CultureInfo.InvariantCulture, out numero);
    }

    static async Task CrearContrato()
    {
        Console.WriteLine("Introduce los datos del nuevo contrato:");
        var nuevoContrato = LeerDatosContrato();
        if (nuevoContrato == null) return;

        var json = JsonConvert.SerializeObject(nuevoContrato);
        var data = new StringContent(json, Encoding.UTF8, "application/json");

        try
        {
            HttpResponseMessage response = await client.PostAsync("http://localhost:5143/api/contratos", data);

            if (response.IsSuccessStatusCode)
            {
                Console.WriteLine("Contrato creado con exito.");
            }
            else
            {
                Console.WriteLine("Error al crear el contrato: " + response.StatusCode);
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine("Error: " + ex.Message);
        }
    }

    static async Task ActualizarContrato()
    {
        Console.Write("Introduce el ID del contrato a actualizar: ");
        var id = Console.ReadLine();

        if (!int.TryParse(id, out int numeroId) || numeroId <= 0)
        {
            Console.WriteLine("El ID debe ser un numero entero positivo.");
            return;
        }

        Console.WriteLine("Introduce los nuevos datos del contrato:");
        var contratoActualizado = LeerDatosContrato();
        if (contratoActualizado == null) return;

        var json = JsonConvert.SerializeObject(contratoActualizado);
        var data = new StringContent(json, Encoding.UTF8, "application/json");

        try
        {
            HttpResponseMessage response = await client.PutAsync($"http://localhost:5143/api/contratos/{id}", data);

            if (response.IsSuccessStatusCode)
            {
                Console.WriteLine("Contrato actualizado con exito.");
            }
            else
            {
                Console.WriteLine($"Error al actualizar el contrato con ID {id}. Codigo de estado: {response.StatusCode}");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine("Error: " + ex.Message);
        }
    }

    static async Task EliminarContrato()
    {
        Console.Write("Introduce el ID del contrato a eliminar: ");
        var id = Console.ReadLine();

        if (!int.TryParse(id, out int numeroId) || numeroId <= 0)
        {
            Console.WriteLine("El ID debe ser un numero entero positivo.");
            return;
        }

        Console.WriteLine($"Vas a eliminar el contrato con ID {numeroId}.");
        Console.Write("Escribe SI para confirmar: ");
        if (!string.Equals(Console.ReadLine()?.Trim(), "SI", StringComparison.OrdinalIgnoreCase))
        {
            Console.WriteLine("Eliminacion cancelada.");
            return;
        }

        try
        {
            HttpResponseMessage response = await client.DeleteAsync($"http://localhost:5143/api/contratos/{id}");

            if (response.IsSuccessStatusCode)
            {
                Console.WriteLine("Contrato eliminado con exito.");
            }
            else
            {
                Console.WriteLine($"Error al eliminar el contrato con ID {id}. Codigo de estado: {response.StatusCode}");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine("Error: " + ex.Message);
        }
    }

    static async Task ImportarCSV()
    {
        Console.Write("Introduce la ruta del archivo CSV: ");
        var ruta = Console.ReadLine()?.Trim().Trim('"');

        if (!File.Exists(ruta))
        {
            Console.WriteLine("El archivo no existe.");
            return;
        }

        Console.WriteLine("La importacion sustituira los contratos actuales.");
        Console.Write("¿Deseas continuar? (s/n): ");

        if (Console.ReadLine()?.ToLower() != "s")
        {
            Console.WriteLine("Importacion cancelada.");
            return;
        }

        try
        {
            using var archivo = File.OpenRead(ruta);
            using var contenido = new StreamContent(archivo);
            using var formulario = new MultipartFormDataContent();

            formulario.Add(contenido, "archivo", Path.GetFileName(ruta));

            HttpResponseMessage response = await client.PostAsync(
                "http://localhost:5143/api/contratos/cargar-csv",
                formulario);

            if (response.IsSuccessStatusCode)
            {
                var json = await response.Content.ReadAsStringAsync();
                var resultado = JObject.Parse(json);

                Console.WriteLine("Importacion completada correctamente.");
                Console.WriteLine("Registros cargados: " + resultado["totalRegistros"]);
            }
            else
            {
                Console.WriteLine("Error al importar: " + response.StatusCode);
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine("Error: " + ex.Message);
        }
    }




    static async Task ConsultarMCP()
    {
        Console.WriteLine("\n--- CONSULTAS MCP ---");
        Console.Write("Introduce tu consulta: ");

        string pregunta = Console.ReadLine() ?? "";

        if (string.IsNullOrWhiteSpace(pregunta))
        {
            Console.WriteLine("Introduce una pregunta.");
            return;
        }

        try
        {
            var consulta = new { Pregunta = pregunta };

            string json = JsonConvert.SerializeObject(consulta);

            using var data = new StringContent(
                json, Encoding.UTF8, "application/json");

            using HttpResponseMessage response = await client.PostAsync(
                "http://localhost:5143/api/mcp/consultar", data);

            if (!response.IsSuccessStatusCode)
            {
                Console.WriteLine("Error: " + response.StatusCode);
                return;
            }

            string resultado =
                await response.Content.ReadAsStringAsync();

            var respuesta = JObject.Parse(resultado);

            string texto = respuesta["respuesta"]?.ToString() ?? "";

            JObject? operacion = null;

            if (texto.TrimStart().StartsWith("{"))
            {
                try
                {
                    operacion = JObject.Parse(texto);
                }
                catch (JsonException)
                {
                    // Es una respuesta de texto normal
                }
            }

            string tipo = operacion?["tipo"]?.ToString() ?? "";

            if (operacion != null &&
                (tipo == "confirmacion_eliminacion" ||
                 tipo == "confirmacion_modificacion" ||
                 tipo == "confirmacion_creacion"))
            {
                string idConfirmacion =
                    operacion["idConfirmacion"]?.ToString() ?? "";

                string mensaje =
                    operacion["mensaje"]?.ToString() ?? "";

                if (!Guid.TryParseExact(idConfirmacion, "N", out _) ||
                    string.IsNullOrWhiteSpace(mensaje))
                {
                    Console.WriteLine("Operacion no valida.");
                    return;
                }

                Console.WriteLine("\n" + mensaje);

                string endpoint;

                switch (tipo)
                {
                    case "confirmacion_eliminacion":

                        string equipo =
                            operacion["equipo"]?.ToString() ?? "";

                        int total =
                            operacion["total"]?.Value<int>() ?? 0;

                        if (total <= 0 ||
                            string.IsNullOrWhiteSpace(equipo))
                        {
                            Console.WriteLine("Operacion no valida.");
                            return;
                        }

                        Console.WriteLine(
                            $"\nVas a eliminar {total} contratos de {equipo}.");

                        Console.WriteLine(
                            "Esta operacion no se puede deshacer.");

                        endpoint = "confirmar-eliminacion";
                        break;

                    case "confirmacion_modificacion":

                        int idContrato =
                            operacion["idContrato"]?.Value<int>() ?? 0;

                        if (idContrato <= 0)
                        {
                            Console.WriteLine("Operacion no valida.");
                            return;
                        }

                        Console.WriteLine(
                            $"\nVas a modificar el contrato con ID {idContrato}.");

                        endpoint = "confirmar-modificacion";
                        break;

                    case "confirmacion_creacion":

                        string jugador =
                            operacion["jugador"]?.ToString() ?? "";

                        if (string.IsNullOrWhiteSpace(jugador))
                        {
                            Console.WriteLine("Operacion no valida.");
                            return;
                        }

                        Console.WriteLine(
                            $"\nVas a crear un contrato para {jugador}.");

                        endpoint = "confirmar-creacion";
                        break;

                    default:
                        return;
                }

                Console.Write("Escribe SI para confirmar: ");

                string confirmacion = Console.ReadLine() ?? "";

                if (!confirmacion.Trim().Equals(
                    "SI", StringComparison.OrdinalIgnoreCase))
                {
                    Console.WriteLine("Operacion cancelada.");
                    return;
                }

                var solicitud = new
                {
                    IdConfirmacion = idConfirmacion
                };

                string jsonConfirmacion =
                    JsonConvert.SerializeObject(solicitud);

                using var dataConfirmacion = new StringContent(
                    jsonConfirmacion,
                    Encoding.UTF8,
                    "application/json");

                Console.WriteLine("Ejecutando operacion...");

                using HttpResponseMessage respuestaConfirmacion =
                    await client.PostAsync(
                        $"http://localhost:5143/api/mcp/{endpoint}",
                        dataConfirmacion);

                string contenido =
                    await respuestaConfirmacion.Content.ReadAsStringAsync();

                if (respuestaConfirmacion.IsSuccessStatusCode)
                {
                    var resultadoFinal = JObject.Parse(contenido);

                    Console.WriteLine(
                        resultadoFinal["respuesta"]?.ToString());
                }
                else
                {
                    Console.WriteLine("Error: " + contenido);
                }

                return;
            }

            Console.WriteLine("\nRespuesta:");
            Console.WriteLine(texto);
        }
        catch (Exception ex)
        {
            Console.WriteLine("Error: " + ex.Message);
        }
    }

}

