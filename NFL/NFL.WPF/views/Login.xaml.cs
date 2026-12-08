using System;
using System.Collections.Generic;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.Net.Http;
using System.Net.Http.Headers;


namespace NFL.WPF.views
{
    /// <summary>
    /// Lógica de interacción para Login.xaml
    /// </summary>
    public partial class Login : Window
    {
        static readonly HttpClient client = new HttpClient();
        static string jwtToken = "";
        public Login()
        {
            InitializeComponent();
        }

        private async void btnLogin_Click(object sender, RoutedEventArgs e)
        {
            var username = txtUsuario.Text;
            var password = txtPassword.Password;

            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            {
                txtMensaje.Text = "Introduce el usuario y la contraseña.";
                return;
            }

            var credenciales = new { User = username, Password = password };
            var json = JsonConvert.SerializeObject(credenciales);
            var data = new StringContent(json, Encoding.UTF8, "application/json");

            btnLogin.IsEnabled = false;
            txtMensaje.Text = "";
            txtMensaje.Foreground = Brushes.Red;

            try
            {
                HttpResponseMessage response = await client.PostAsync("http://localhost:5143/api/auth/login", data);

                if (response.IsSuccessStatusCode)
                {
                    var result = await response.Content.ReadAsStringAsync();
                    var tokenResponse = JsonConvert.DeserializeObject<JObject>(result);
                    jwtToken = tokenResponse?["token"]?.ToString() ?? "";

                    if (string.IsNullOrEmpty(jwtToken))
                    {
                        txtMensaje.Text = "No se ha recibido el token.";
                        return;
                    }

                    client.DefaultRequestHeaders.Authorization =
                        new AuthenticationHeaderValue("Bearer", jwtToken);

                    MainWindow ventana = new MainWindow(client);
                    Application.Current.MainWindow = ventana;
                    ventana.Show();
                    this.Close();
                }
                else
                {
                    txtMensaje.Text = "Error de autenticacion: " + response.StatusCode;
                }
            }
            catch (Exception ex)
            {
                txtMensaje.Text = "Error de conexion: " + ex.Message;
            }
            finally
            {
                btnLogin.IsEnabled = true;
            }
        }

    }
}
