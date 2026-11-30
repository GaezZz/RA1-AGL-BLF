// El controlador lo pongo para luego poder usarlo con las aplicaciones, para poder hacer el crud y eso

using Microsoft.AspNetCore.Mvc;
using NFL.API.Models; // Usamos la clase de los modelos
using NFL.API.Repositories; // Usamos la interfaz del repositorio

namespace NFL.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")] // La ruta de acceso: por ejemplo api/contratos
    public class ContratosController : ControllerBase // Funciones para responder peticiones HTTP
    {
        private readonly IContratoRepository _repository;

        // Recibimos el repositorio por inyección de dependencias (DataSet, EF, etc.)
        public ContratosController(IContratoRepository repository)
        {
            _repository = repository;
        }

        [HttpPost("cargar-csv")] //subir un csv
        public async Task<IActionResult> CargarCsv(IFormFile archivo)
        {
            if (archivo == null || archivo.Length == 0)
                return BadRequest(new { mensaje = "Debes seleccionar un archivo CSV válido." });

            using var stream = archivo.OpenReadStream();
            int totalCargados = await _repository.CargarDesdeCsvAsync(stream);

            return Ok(new { mensaje = $"Dataset cargado en memoria correctamente.", totalRegistros = totalCargados });
        }


        [HttpGet] // Atendemos las peticiones por GET /api/contratos
        public async Task<ActionResult<List<Contrato>>> ObtenerContratos()
        {
            var contratos = await _repository.ObtenerTodosAsync();
            return Ok(contratos);
        }

        [HttpGet("{id}")] // Obtener un solo contrato por su ID
        public async Task<ActionResult<Contrato>> ObtenerContrato(int id)
        {
            var jugadorId = await _repository.ObtenerPorIdAsync(id);

            if (jugadorId == null)
            {
                return NotFound();
            }

            return Ok(jugadorId);
        }

        [HttpPost] // Crear un contrato nuevo
        public async Task<ActionResult<Contrato>> CrearContrato(Contrato nuevoContrato)
        {
            var creado = await _repository.CrearAsync(nuevoContrato);
            return CreatedAtAction(nameof(ObtenerContrato), new { id = creado.IdContrato }, creado);
        }

        [HttpPut("{id}")] // Modificar valores de un contrato existente
        public async Task<ActionResult<Contrato>> ActualizarContrato(int id, Contrato contratoActualizado)
        {
            var actualizado = await _repository.ActualizarAsync(id, contratoActualizado);

            if (actualizado == null)
            {
                return NotFound();
            }

            return Ok(actualizado);
        }

        [HttpDelete("{id}")] // Borrar un contrato por ID
        public async Task<ActionResult> EliminarContrato(int id)
        {
            var eliminado = await _repository.EliminarAsync(id);

            if (!eliminado)
            {
                return NotFound();
            }

            return NoContent(); // Éxito sin contenido (204)
        }
    }
}