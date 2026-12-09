
using System;
using System.IO;
using System.Net.Http;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;
using Newtonsoft.Json.Linq;

namespace NFL.WPF.views
{
    public partial class Configuracion : UserControl
    {
        private readonly HttpClient client;

        public Configuracion(HttpClient client)
        {
            InitializeComponent();
            this.client = client;
        }

        private void Examinar_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog ventana = new OpenFileDialog();

            ventana.Title = "Seleccionar dataset de Kaggle";
            ventana.Filter = "Archivos CSV (*.csv)|*.csv";

            if (ventana.ShowDialog() == true)
            {
                txtRutaArchivo.Text = ventana.FileName;
                btnImportarMemoria.IsEnabled = true;
                txtMensaje.Text = "";
            }
        }

        private async void ImportarMemoria_Click(object sender, RoutedEventArgs e)
        {
            string ruta = txtRutaArchivo.Text;

            if (!File.Exists(ruta))
            {
                txtMensaje.Foreground = Brushes.Red;
                txtMensaje.Text = "Selecciona un archivo valido.";
                return;
            }

            var confirmacion = MessageBox.Show(
                "La importacion sustituira los contratos actuales. ¿Deseas continuar?",
                "Confirmar importacion",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (confirmacion != MessageBoxResult.Yes)
                return;

            btnImportarMemoria.IsEnabled = false;
            btnExaminar.IsEnabled = false;

            txtMensaje.Foreground = Brushes.Black;
            txtMensaje.Text = "Importando datos...";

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

                    txtMensaje.Foreground = Brushes.Green;
                    txtMensaje.Text = "Importacion completada. Registros cargados: "
                        + resultado["totalRegistros"];
                }
                else
                {
                    txtMensaje.Foreground = Brushes.Red;
                    txtMensaje.Text = "Error al importar: " + response.StatusCode;
                }
            }
            catch (Exception ex)
            {
                txtMensaje.Foreground = Brushes.Red;
                txtMensaje.Text = "Error: " + ex.Message;
            }
            finally
            {
                btnImportarMemoria.IsEnabled = true;
                btnExaminar.IsEnabled = true;
            }
        }
    }
}
