
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using Microsoft.Extensions.Options;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using NFL.API.MCPClient;
using NFL.API.Options;

namespace NFL.API.Controllers
{
    [ApiController]
    [Route("api/mcp")]
    public class MCPController : ControllerBase
    {
        private readonly EnrutadorLLM _enrutadorLLM;
        private readonly McpSettings _mcpSettings;

        public MCPController(
            EnrutadorLLM enrutadorLLM,
            IOptions<McpSettings> options)
        {
            _enrutadorLLM = enrutadorLLM;
            _mcpSettings = options.Value;
        }

        [HttpGet("prueba")]
        public async Task<IActionResult> ProbarConexion(string mensaje)
        {
            try
            {
                ClienteMCP cliente = new ClienteMCP();

                string respuesta = await cliente.ProbarConexion(mensaje);

                return Ok(new { respuesta });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        [HttpGet("contar")]
        public async Task<IActionResult> ContarContratos()
        {
            try
            {
                ClienteMCP cliente = new ClienteMCP();

                string respuesta = await cliente.EjecutarHerramienta(
                    "contar_contratos",
                    new Dictionary<string, object?>());

                return Ok(new { respuesta });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        [HttpPost("consultar-llm")]
        public async Task<IActionResult> ConsultarLLM(
            [FromBody] ConsultaMCP consulta)
        {
            if (string.IsNullOrWhiteSpace(consulta.Pregunta))
            {
                return BadRequest(new
                {
                    error = "Introduce una pregunta."
                });
            }

            try
            {
                string respuesta = await _enrutadorLLM.Consultar(
                    consulta.Pregunta);

                return Ok(new { respuesta });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }


        [HttpPost("consultar")]
        public async Task<IActionResult> Consultar(
            [FromBody] ConsultaMCP consulta)
        {
            if (string.IsNullOrWhiteSpace(consulta.Pregunta))
            {
                return BadRequest(new
                {
                    error = "Introduce una pregunta."
                });
            }

            string modo = _mcpSettings.Enrutador;

            try
            {
                if (modo == "LLM")
                {
                    return await ConsultarLLM(consulta);
                }

                EnrutadorReglas enrutador = new EnrutadorReglas();

                string? herramienta = enrutador.ObtenerHerramienta(
                    consulta.Pregunta, out var argumentos);

                if (herramienta != null)
                {
                    ClienteMCP cliente = new ClienteMCP();

                    string respuesta = await cliente.EjecutarHerramienta(
                        herramienta, argumentos);

                    return Ok(new { respuesta });
                }

                if (modo == "Hibrido")
                {
                    return await ConsultarLLM(consulta);
                }

                return Ok(new
                {
                    respuesta = "No se ha encontrado una regla para esa consulta."
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }


        [HttpPost("confirmar-eliminacion")]
        public async Task<IActionResult> ConfirmarEliminacion(
            [FromBody] ConfirmacionMCP confirmacion,
            [FromServices] IConfiguration configuracion)
        {
            if (!ValidarToken(configuracion))
            {
                return Unauthorized(new
                {
                    error = "Debes iniciar sesion de nuevo."
                });
            }

            if (!Guid.TryParseExact(
                confirmacion.IdConfirmacion, "N", out _))
            {
                return BadRequest(new
                {
                    error = "Confirmacion no valida."
                });
            }

            try
            {
                ClienteMCP cliente = new ClienteMCP();

                string respuesta = await cliente.EjecutarHerramienta(
                    "confirmar_eliminacion_equipo",
                    new Dictionary<string, object?>
                    {
                        ["idConfirmacion"] = confirmacion.IdConfirmacion
                    });

                return Ok(new { respuesta });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        [HttpPost("confirmar-modificacion")]
        public async Task<IActionResult> ConfirmarModificacion(
            [FromBody] ConfirmacionMCP confirmacion,
            [FromServices] IConfiguration configuracion)
        {
            if (!ValidarToken(configuracion))
            {
                return Unauthorized(new
                {
                    error = "Debes iniciar sesion de nuevo."
                });
            }

            if (!Guid.TryParseExact(
                confirmacion.IdConfirmacion, "N", out _))
            {
                return BadRequest(new
                {
                    error = "Confirmacion no valida."
                });
            }

            try
            {
                ClienteMCP cliente = new ClienteMCP();

                string respuesta = await cliente.EjecutarHerramienta(
                    "confirmar_modificacion_contrato",
                    new Dictionary<string, object?>
                    {
                        ["idConfirmacion"] = confirmacion.IdConfirmacion
                    });

                return Ok(new { respuesta });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        [HttpPost("confirmar-creacion")]
        public async Task<IActionResult> ConfirmarCreacion(
            [FromBody] ConfirmacionMCP confirmacion,
            [FromServices] IConfiguration configuracion)
        {
            if (!ValidarToken(configuracion))
            {
                return Unauthorized(new
                {
                    error = "Debes iniciar sesion de nuevo."
                });
            }

            if (!Guid.TryParseExact(
                confirmacion.IdConfirmacion, "N", out _))
            {
                return BadRequest(new
                {
                    error = "Confirmacion no valida."
                });
            }

            try
            {
                ClienteMCP cliente = new ClienteMCP();

                string respuesta = await cliente.EjecutarHerramienta(
                    "confirmar_creacion_contrato",
                    new Dictionary<string, object?>
                    {
                        ["idConfirmacion"] = confirmacion.IdConfirmacion
                    });

                return Ok(new { respuesta });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        private bool ValidarToken(IConfiguration configuracion)
        {
            string cabecera = Request.Headers.Authorization.ToString();

            if (!cabecera.StartsWith(
                "Bearer ", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            string token = cabecera.Substring(7).Trim();

            string? clave = configuracion["Jwt:Key"];

            if (string.IsNullOrWhiteSpace(clave))
            {
                return false;
            }

            try
            {
                var parametros = new TokenValidationParameters
                {
                    ValidateIssuerSigningKey = true,

                    IssuerSigningKey = new SymmetricSecurityKey(
                        Encoding.ASCII.GetBytes(clave)),

                    ValidateIssuer = false,

                    ValidateAudience = false,

                    ValidateLifetime = true,

                    RequireExpirationTime = true,

                    RequireSignedTokens = true,

                    ValidAlgorithms = new[]
                    {
                        SecurityAlgorithms.HmacSha256
                    },

                    NameClaimType = ClaimTypes.Name,

                    ClockSkew = TimeSpan.Zero
                };

                var usuario = new JwtSecurityTokenHandler()
                    .ValidateToken(token, parametros, out _);

                return usuario.Identity?.IsAuthenticated == true &&
                       !string.IsNullOrWhiteSpace(
                           configuracion["Jwt:AdminUser"]) &&
                       usuario.Identity.Name ==
                           configuracion["Jwt:AdminUser"];
            }
            catch (SecurityTokenException)
            {
                return false;
            }
            catch (ArgumentException)
            {
                return false;
            }
        }
    }

    public class ConsultaMCP
    {
        public string Pregunta { get; set; } = "";
    }

    public class ConfirmacionMCP
    {
        public string IdConfirmacion { get; set; } = "";
    }
}
