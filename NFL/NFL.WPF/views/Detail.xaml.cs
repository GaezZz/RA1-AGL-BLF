
using System;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Net.Http;
using System.Globalization;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.Threading.Tasks;

namespace NFL.WPF.views
{
    public partial class Detail : UserControl
    {
        private readonly HttpClient client;
        private int? idContrato = null;
        public event Action? FormularioFinalizado;

        public Detail(HttpClient client)
        {
            InitializeComponent();
            this.client = client;
        }

        private async void GuardarContrato_Click(object sender, RoutedEventArgs e)
        {
            txtMensaje.Foreground = Brushes.Red;

            var player = txtJugador.Text;
            var team = txtEquipo.Text;
            var position = txtPosicion.Text;
            bool isActive = chkActivo.IsChecked == true;

            if (string.IsNullOrWhiteSpace(player) ||
                string.IsNullOrWhiteSpace(team) ||
                string.IsNullOrWhiteSpace(position))
            {
                txtMensaje.Text = "Completa los campos de jugador, equipo y posicion.";
                return;
            }

            if (!int.TryParse(txtAnioFirma.Text, out int yearSigned) ||
                !int.TryParse(txtAnios.Text, out int years))
            {
                txtMensaje.Text = "Introduce correctamente los años.";
                return;
            }

            if (!LeerDecimal(txtValor.Text, out decimal value) ||
                !LeerDecimal(txtGarantizado.Text, out decimal guaranteed) ||
                !LeerDecimal(txtAltura.Text, out decimal height) ||
                !LeerDecimal(txtPeso.Text, out decimal weight))
            {
                txtMensaje.Text = "Introduce correctamente los valores numericos.";
                return;
            }

            if (!dpNacimiento.SelectedDate.HasValue)
            {
                txtMensaje.Text = "Selecciona la fecha de nacimiento.";
                return;
            }

            DateTime dateOfBirth = dpNacimiento.SelectedDate.Value;

            int? draftOverall = null;

            if (!string.IsNullOrWhiteSpace(txtDraft.Text))
            {
                if (!int.TryParse(txtDraft.Text, out int numeroDraft))
                {
                    txtMensaje.Text = "La posicion en el draft debe ser un numero.";
                    return;
                }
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

            btnGuardar.IsEnabled = false;
            btnCancelar.IsEnabled = false;
            txtMensaje.Text = "";

            try
            {
                HttpResponseMessage response;

                if (idContrato == null)
                {
                    response = await client.PostAsync(
                        "http://localhost:5143/api/contratos", data);
                }
                else
                {
                    response = await client.PutAsync(
                        $"http://localhost:5143/api/contratos/{idContrato}", data);
                }

                if (response.IsSuccessStatusCode)
                {
                    FormularioFinalizado?.Invoke();
                }
                else
                {
                    txtMensaje.Text = "Error al guardar el contrato: " + response.StatusCode;
                }
            }
            catch (Exception ex)
            {
                txtMensaje.Text = "Error: " + ex.Message;
            }
            finally
            {
                btnGuardar.IsEnabled = true;
                btnCancelar.IsEnabled = true;
            }
        }

        private bool LeerDecimal(string texto, out decimal numero)
        {
            return decimal.TryParse(texto.Trim().Replace(',', '.'),
                NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign,
                CultureInfo.InvariantCulture, out numero);
        }
        private void Cancelar_Click(object sender, RoutedEventArgs e)
        {
            FormularioFinalizado?.Invoke();
        }

        public async Task CargarContratoAsync(int id)
        {
            idContrato = id;
            txtTitulo.Text = $"Editar contrato - ID {id}";
            btnGuardar.Content = "Guardar cambios";
            btnGuardar.IsEnabled = false;
            btnCancelar.IsEnabled = false;
            txtMensaje.Text = "Cargando contrato...";

            try
            {
                HttpResponseMessage response = await client.GetAsync($"http://localhost:5143/api/contratos/{id}");

                if (response.IsSuccessStatusCode)
                {
                    var json = await response.Content.ReadAsStringAsync();
                    var contrato = JsonConvert.DeserializeObject<JObject>(json);

                    if (contrato == null)
                    {
                        txtMensaje.Text = "No se han recibido datos.";
                        return;
                    }

                    txtJugador.Text = contrato["player"]?.ToString();
                    txtEquipo.Text = contrato["team"]?.ToString();
                    txtPosicion.Text = contrato["position"]?.ToString();
                    txtAnioFirma.Text = contrato["yearSigned"]?.ToString();
                    txtAnios.Text = contrato["years"]?.ToString();
                    txtValor.Text = contrato["value"]?.ToString();
                    txtGarantizado.Text = contrato["guaranteed"]?.ToString();
                    txtAltura.Text = contrato["height"]?.ToString();
                    txtPeso.Text = contrato["weight"]?.ToString();
                    txtDraft.Text = contrato["draftOverall"]?.ToString();

                    dpNacimiento.SelectedDate = (DateTime?)contrato["dateOfBirth"];
                    chkActivo.IsChecked = (bool?)contrato["isActive"] == true;

                    txtMensaje.Text = "";
                    btnGuardar.IsEnabled = true;
                }
                else
                {
                    txtMensaje.Text = "Error al cargar: " + response.StatusCode;
                }
            }
            catch (Exception ex)
            {
                txtMensaje.Text = "Error: " + ex.Message;
            }
            finally
            {
                btnCancelar.IsEnabled = true;
            }
        }

    }
}
