
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.Text;
<<<<<<< Updated upstream
using System.Net.Http.Headers;
=======
>>>>>>> Stashed changes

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
<<<<<<< Updated upstream
            Console.WriteLine("5. Eliminar un contrato");
=======
>>>>>>> Stashed changes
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
<<<<<<< Updated upstream
                case "5":
                    await EliminarContrato();
                    break;
=======
>>>>>>> Stashed changes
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
        if (!int.TryParse(id, out _))
        {
            Console.WriteLine("El ID debe ser un numero.");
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

    static async Task CrearContrato()
    {
        Console.WriteLine("Introduce los datos del nuevo contrato:");
        Console.Write("Jugador: ");
        var player = Console.ReadLine();
        Console.Write("Equipo: ");
        var team = Console.ReadLine();
        Console.Write("Posicion: ");
        var position = Console.ReadLine();
<<<<<<< Updated upstream
=======

>>>>>>> Stashed changes
        Console.Write("Activo (true/false): ");
        if (!bool.TryParse(Console.ReadLine(), out bool isActive))
        {
            Console.WriteLine("Valor incorrecto.");
            return;
        }
        Console.Write("Año de firma: ");
        if (!int.TryParse(Console.ReadLine(), out int yearSigned)) return;
        Console.Write("Años de contrato: ");
        if (!int.TryParse(Console.ReadLine(), out int years)) return;
        Console.Write("Valor del contrato: ");
        if (!decimal.TryParse(Console.ReadLine(), out decimal value)) return;
        Console.Write("Cantidad garantizada: ");
        if (!decimal.TryParse(Console.ReadLine(), out decimal guaranteed)) return;
        Console.Write("Fecha de nacimiento (dd/mm/aaaa): ");
        if (!DateTime.TryParse(Console.ReadLine(), out DateTime dateOfBirth)) return;
        Console.Write("Altura: ");
        if (!decimal.TryParse(Console.ReadLine(), out decimal height)) return;
        Console.Write("Peso: ");
        if (!decimal.TryParse(Console.ReadLine(), out decimal weight)) return;
        Console.Write("Posicion en el draft (vacio si no tiene): ");
        var draft = Console.ReadLine();
        int? draftOverall = null;

        if (!string.IsNullOrWhiteSpace(draft))
        {
            if (!int.TryParse(draft, out int numeroDraft)) return;
            draftOverall = numeroDraft;
        }

        var nuevoContrato = new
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

        if (!int.TryParse(id, out _))
        {
            Console.WriteLine("El ID debe ser un numero.");
            return;
        }

        Console.WriteLine("Introduce los nuevos datos del contrato:");
        Console.Write("Jugador: ");
        var player = Console.ReadLine();
        Console.Write("Equipo: ");
        var team = Console.ReadLine();
        Console.Write("Posicion: ");
        var position = Console.ReadLine();
        Console.Write("Activo (true/false): ");
        if (!bool.TryParse(Console.ReadLine(), out bool isActive)) return;
        Console.Write("Año de firma: ");
        if (!int.TryParse(Console.ReadLine(), out int yearSigned)) return;
        Console.Write("Años de contrato: ");
        if (!int.TryParse(Console.ReadLine(), out int years)) return;
        Console.Write("Valor del contrato: ");
        if (!decimal.TryParse(Console.ReadLine(), out decimal value)) return;
        Console.Write("Cantidad garantizada: ");
        if (!decimal.TryParse(Console.ReadLine(), out decimal guaranteed)) return;
        Console.Write("Fecha de nacimiento (dd/mm/aaaa): ");
        if (!DateTime.TryParse(Console.ReadLine(), out DateTime dateOfBirth)) return;
        Console.Write("Altura: ");
        if (!decimal.TryParse(Console.ReadLine(), out decimal height)) return;
        Console.Write("Peso: ");
        if (!decimal.TryParse(Console.ReadLine(), out decimal weight)) return;
        Console.Write("Posicion en el draft (vacio si no tiene): ");
        var draft = Console.ReadLine();
        int? draftOverall = null;

        if (!string.IsNullOrWhiteSpace(draft))
        {
            if (!int.TryParse(draft, out int numeroDraft)) return;
            draftOverall = numeroDraft;
        }

        var contratoActualizado = new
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

<<<<<<< Updated upstream
    static async Task EliminarContrato()
    {
        Console.Write("Introduce el ID del contrato a eliminar: ");
        var id = Console.ReadLine();

        if (!int.TryParse(id, out _))
        {
            Console.WriteLine("El ID debe ser un numero.");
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
=======
>>>>>>> Stashed changes
}
