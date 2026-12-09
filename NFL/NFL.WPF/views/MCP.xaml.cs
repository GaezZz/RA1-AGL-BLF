
using System;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace NFL.WPF.views
{
    public partial class MCP : UserControl
    {
        private readonly HttpClient client;

        public MCP(HttpClient client)
        {
            InitializeComponent();
            this.client = client;
        }

        private async void EnviarConsulta_Click(
            object sender, RoutedEventArgs e)
        {
            string pregunta = txtConsulta.Text.Trim();

            if (string.IsNullOrWhiteSpace(pregunta))
            {
                txtMensaje.Foreground = Brushes.Red;
                txtMensaje.Text = "Introduce una pregunta.";
                return;
            }

            btnEnviar.IsEnabled = false;
            btnLimpiar.IsEnabled = false;

            txtRespuesta.Clear();
            txtMensaje.Foreground = Brushes.Black;
            txtMensaje.Text = "Procesando consulta...";

            try
            {
                var consulta = new { Pregunta = pregunta };

                string json = JsonConvert.SerializeObject(consulta);

                using var data = new StringContent(
                    json, Encoding.UTF8, "application/json");

                using HttpResponseMessage response =
                    await client.PostAsync(
                    "http://localhost:5143/api/mcp/consultar",
                    data);

                if (!response.IsSuccessStatusCode)
                {
                    txtMensaje.Foreground = Brushes.Red;
                    txtMensaje.Text = "Error: " + response.StatusCode;

                    txtRespuesta.Text =
                        await response.Content.ReadAsStringAsync();

                    return;
                }

                string resultado =
                    await response.Content.ReadAsStringAsync();

                var respuesta = JObject.Parse(resultado);

                string texto =
                    respuesta["respuesta"]?.ToString() ?? "";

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

                string tipo =
                    operacion?["tipo"]?.ToString() ?? "";

                if (operacion != null)
                {
                    switch (tipo)
                    {
                        case "confirmacion_eliminacion":
                            await ConfirmarOperacion(
                                operacion,
                                "confirmar-eliminacion",
                                "Confirmar eliminacion",
                                "¿Deseas eliminar estos contratos?",
                                MessageBoxImage.Warning);
                            return;

                        case "confirmacion_modificacion":
                            await ConfirmarOperacion(
                                operacion,
                                "confirmar-modificacion",
                                "Confirmar modificacion",
                                "¿Deseas guardar estos cambios?",
                                MessageBoxImage.Question);
                            return;

                        case "confirmacion_creacion":
                            await ConfirmarOperacion(
                                operacion,
                                "confirmar-creacion",
                                "Confirmar creacion",
                                "¿Deseas crear este contrato?",
                                MessageBoxImage.Question);
                            return;
                    }
                }

                txtRespuesta.Text = texto;

                txtMensaje.Foreground = Brushes.Green;
                txtMensaje.Text = "Consulta completada.";
            }
            catch (Exception ex)
            {
                txtMensaje.Foreground = Brushes.Red;
                txtMensaje.Text = "Error: " + ex.Message;
            }
            finally
            {
                btnEnviar.IsEnabled = true;
                btnLimpiar.IsEnabled = true;
            }
        }

        private async Task ConfirmarOperacion(
            JObject operacion,
            string endpoint,
            string titulo,
            string pregunta,
            MessageBoxImage icono)
        {
            string idConfirmacion =
                operacion["idConfirmacion"]?.ToString() ?? "";

            string mensaje =
                operacion["mensaje"]?.ToString() ?? "";

            if (string.IsNullOrWhiteSpace(mensaje) ||
                !Guid.TryParseExact(idConfirmacion, "N", out _))
            {
                txtMensaje.Foreground = Brushes.Red;
                txtMensaje.Text = "Operacion no valida.";
                return;
            }

            txtRespuesta.Text = mensaje;

            if (endpoint == "confirmar-eliminacion")
            {
                string equipo =
                    operacion["equipo"]?.ToString() ?? "";

                int total =
                    operacion["total"]?.Value<int>() ?? 0;

                if (total <= 0 ||
                    string.IsNullOrWhiteSpace(equipo))
                {
                    txtMensaje.Foreground = Brushes.Red;
                    txtMensaje.Text = "Operacion no valida.";
                    return;
                }

                pregunta =
                    $"¿Seguro que deseas eliminar {total} " +
                    $"contratos de {equipo}?\n\n" +
                    "Esta operacion no se puede deshacer.";
            }

            var confirmacion = MessageBox.Show(
                mensaje + "\n\n" + pregunta,
                titulo,
                MessageBoxButton.YesNo,
                icono,
                MessageBoxResult.No);

            if (confirmacion != MessageBoxResult.Yes)
            {
                txtMensaje.Foreground = Brushes.Black;
                txtMensaje.Text = "Operacion cancelada.";

                txtRespuesta.Text =
                    "No se ha realizado ningun cambio.";

                return;
            }

            txtMensaje.Text = "Ejecutando operacion...";

            var solicitud = new
            {
                IdConfirmacion = idConfirmacion
            };

            string json =
                JsonConvert.SerializeObject(solicitud);

            using var data = new StringContent(
                json,
                Encoding.UTF8,
                "application/json");

            using HttpResponseMessage response =
                await client.PostAsync(
                    $"http://localhost:5143/api/mcp/{endpoint}",
                    data);

            string resultado =
                await response.Content.ReadAsStringAsync();

            if (response.IsSuccessStatusCode)
            {
                var respuesta = JObject.Parse(resultado);

                txtRespuesta.Text =
                    respuesta["respuesta"]?.ToString() ?? "";

                txtMensaje.Foreground = Brushes.Black;
                txtMensaje.Text =
                    "Operacion finalizada. Revisa el resultado.";
            }
            else
            {
                txtMensaje.Foreground = Brushes.Red;

                txtMensaje.Text =
                    "Error: " + response.StatusCode;

                txtRespuesta.Text = resultado;
            }
        }

        private void Limpiar_Click(
            object sender, RoutedEventArgs e)
        {
            txtConsulta.Clear();
            txtRespuesta.Clear();
            txtMensaje.Text = "";
        }
    }
}
