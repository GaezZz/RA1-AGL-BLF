using System.Threading.Tasks;
using System;
using System.Windows;
using System.Windows.Controls;
using System.Net.Http;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace NFL.WPF.views
{
    public partial class master : UserControl
    {
        private readonly HttpClient client;
        public event Action? NuevoContratoSolicitado;
        public event Action<int>? EditarContratoSolicitado;
        public master(HttpClient client)
        {
            InitializeComponent();
            this.client = client;
        }

        private async void CargarContratos(object sender, RoutedEventArgs e)
        {
            await CargarContratosAsync();
        }

        public async Task CargarContratosAsync()
        {
            if (!btnActualizar.IsEnabled) return;
            btnActualizar.IsEnabled = false;
            txtMensaje.Text = "Cargando contratos...";

            try
            {
                HttpResponseMessage response = await client.GetAsync("http://localhost:5143/api/contratos");

                if (response.IsSuccessStatusCode)
                {
                    var responseBody = await response.Content.ReadAsStringAsync();
                    var contratos = JsonConvert.DeserializeObject<JArray>(responseBody);

                    if (contratos == null) return;

                    dgContratos.ItemsSource = contratos.Select(c => new
                    {
                        IdContrato = (int?)c["idContrato"],
                        Player = (string?)c["player"],
                        Team = (string?)c["team"],
                        Position = (string?)c["position"],
                        Years = (int?)c["years"],
                        Value = (decimal?)c["value"]
                    }).ToList();

                    txtMensaje.Text = $"Contratos cargados: {contratos.Count}";
                }
                else
                {
                    txtMensaje.Text = "Error al obtener los contratos: " + response.StatusCode;
                }
            }
            catch (Exception ex)
            {
                txtMensaje.Text = "Error: " + ex.Message;
            }
            finally
            {
                btnActualizar.IsEnabled = true;
            }

        }

        private async void EliminarContrato_Click(object sender, RoutedEventArgs e)
        {
            if (dgContratos.SelectedValue == null)
            {
                txtMensaje.Text = "Selecciona un contrato para eliminar.";
                return;
            }

            var id = dgContratos.SelectedValue;

            var confirmacion = MessageBox.Show(
                $"¿Quieres eliminar el contrato con ID {id}?",
                "Confirmar eliminacion",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (confirmacion != MessageBoxResult.Yes)
                return;

            btnEliminar.IsEnabled = false;

            try
            {
                HttpResponseMessage response = await client.DeleteAsync($"http://localhost:5143/api/contratos/{id}");

                if (response.IsSuccessStatusCode)
                {
                    await CargarContratosAsync();
                }
                else
                {
                    txtMensaje.Text = "Error al eliminar: " + response.StatusCode;
                }
            }
            catch (Exception ex)
            {
                txtMensaje.Text = "Error: " + ex.Message;
            }
            finally
            {
                btnEliminar.IsEnabled = true;
            }
        }
        private void AnadirContrato_Click(object sender, RoutedEventArgs e)
        {
            NuevoContratoSolicitado?.Invoke();
        }
        private void EditarContrato_Click(object sender, RoutedEventArgs e)
        {
            if (dgContratos.SelectedValue is not int id)
            {
                txtMensaje.Text = "Selecciona un contrato para editar.";
                return;
            }

            EditarContratoSolicitado?.Invoke(id);
        }
    }
}
