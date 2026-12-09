// El controlador lo pongo para luego poder usarlo con las aplicaciones, para poder hacer el crud y eso

using Microsoft.AspNetCore.Mvc;
using NFL.API.Models; // Usamos la clase de los modelos
using NFL.API.Repositories; // Usamos la interfaz del repositorio

//parte jwt
using Microsoft.AspNetCore.Authorization;

namespace NFL.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")] // La ruta de acceso: por ejemplo api/contratos
    [Authorize] //aqui es donde me faltaba antes poner esto para que lo tuvieramos protegido con la key
    public class ContratosController : ControllerBase // Funciones para responder peticiones HTTP
    {
        private readonly IContratoRepository _repository;

        // Recibimos el repositorio por inyección de dependencias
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


        [HttpGet] // peticiones por GET /api/contratos
        public async Task<ActionResult<List<Contrato>>> ObtenerContratos()
        {
            var contratos = await _repository.ObtenerTodosAsync();
            return Ok(contratos);
        }

        [HttpGet("{id}")] // un solo contrato por su ID
        public async Task<ActionResult<Contrato>> ObtenerContrato(int id)
        {
            var jugadorId = await _repository.ObtenerPorIdAsync(id);

            if (jugadorId == null)
            {
                return NotFound();
            }

            return Ok(jugadorId);
        }

        [HttpPost] // Crear el contrato 
        public async Task<ActionResult<Contrato>> CrearContrato(Contrato nuevoContrato)
        {
            var creado = await _repository.CrearAsync(nuevoContrato);
            return CreatedAtAction(nameof(ObtenerContrato), new { id = creado.IdContrato }, creado);
        }

        [HttpPut("{id}")] // cambiar los valores de un contrato existente
        public async Task<ActionResult<Contrato>> ActualizarContrato(int id, Contrato contratoActualizado)
        {
            var actualizado = await _repository.ActualizarAsync(id, contratoActualizado);

            if (actualizado == null)
            {
                return NotFound();
            }

            return Ok(actualizado);
        }

        [HttpDelete("{id}")] // eliminar un contrato por ID
        public async Task<ActionResult> EliminarContrato(int id)
        {
            var eliminado = await _repository.EliminarAsync(id);

            if (!eliminado)
            {
                return NotFound();
            }

            return NoContent();
        }

        //Con el modo de persistnecia de memoria pasar los datos al sql
        [HttpPost("importar-a-mysql")]
        public async Task<IActionResult> ImportarDataSetAMysql(
        [FromServices] DataSetContratoRepository dataSetRepo,
        [FromServices] EfContratoRepository efRepo)
        {
            var contratosEnDataSet = await dataSetRepo.ObtenerTodosAsync();

            int importados = 0;
            foreach (var contrato in contratosEnDataSet)
            {
                
                contrato.IdContrato = 0;
                await efRepo.CrearAsync(contrato);
                importados++;
            }

            return Ok(new
            {
                mensaje = "Importación desde DataSet a MySQL completada.",
                registrosImportados = importados
            });
        }
    }
}