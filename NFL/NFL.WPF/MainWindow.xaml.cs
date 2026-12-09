using NFL.WPF.views;
using System.Net.Http;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace NFL.WPF
{
    public partial class MainWindow : Window
    {
        private readonly HttpClient client;

        public MainWindow(HttpClient client)
        {
            InitializeComponent();
            this.client = client;
        }

        private void AbrirContratos_Click(object sender, RoutedEventArgs e)
        {
            foreach (TabItem pestaña in tabPrincipal.Items)
            {
                if (pestaña.Header.ToString() == "Contratos")
                {
                    tabPrincipal.SelectedItem = pestaña;
                    return;
                }
            }

            TabItem nuevaPestaña = new TabItem();
            nuevaPestaña.Header = "Contratos";
            master vistaMaster = new master(client);
            vistaMaster.NuevoContratoSolicitado += AbrirNuevoContrato;
            vistaMaster.EditarContratoSolicitado += AbrirEditarContrato;
            nuevaPestaña.Content = vistaMaster;

            tabPrincipal.Items.Add(nuevaPestaña);
            tabPrincipal.SelectedItem = nuevaPestaña;
        }


        private void AbrirNuevoContrato()
        {
            foreach (TabItem pestaña in tabPrincipal.Items)
            {
                if (pestaña.Header.ToString() == "Nuevo contrato")
                {
                    tabPrincipal.SelectedItem = pestaña;
                    return;
                }
            }

            TabItem nuevaPestaña = new TabItem();
            nuevaPestaña.Header = "Nuevo contrato";

            Detail vistaDetail = new Detail(client);

            vistaDetail.FormularioFinalizado += async () =>
            {
                tabPrincipal.Items.Remove(nuevaPestaña);

                foreach (TabItem pestaña in tabPrincipal.Items)
                {
                    if (pestaña.Content is master vistaMaster)
                    {
                        tabPrincipal.SelectedItem = pestaña;
                        await vistaMaster.CargarContratosAsync();
                        break;
                    }
                }
            };

            nuevaPestaña.Content = vistaDetail;
            tabPrincipal.Items.Add(nuevaPestaña);
            tabPrincipal.SelectedItem = nuevaPestaña;
        }

        private async void AbrirEditarContrato(int id)
        {
            string titulo = $"Editar contrato {id}";

            foreach (TabItem pestaña in tabPrincipal.Items)
            {
                if (pestaña.Header.ToString() == titulo)
                {
                    tabPrincipal.SelectedItem = pestaña;
                    return;
                }
            }

            TabItem nuevaPestaña = new TabItem();
            nuevaPestaña.Header = titulo;

            Detail vistaDetail = new Detail(client);

            vistaDetail.FormularioFinalizado += async () =>
            {
                tabPrincipal.Items.Remove(nuevaPestaña);

                foreach (TabItem pestaña in tabPrincipal.Items)
                {
                    if (pestaña.Content is master vistaMaster)
                    {
                        tabPrincipal.SelectedItem = pestaña;
                        await vistaMaster.CargarContratosAsync();
                        break;
                    }
                }
            };

            nuevaPestaña.Content = vistaDetail;
            tabPrincipal.Items.Add(nuevaPestaña);
            tabPrincipal.SelectedItem = nuevaPestaña;

            await vistaDetail.CargarContratoAsync(id);
        }

        private void AbrirConfiguracion_Click(object sender, RoutedEventArgs e)
        {
            foreach (TabItem pestaña in tabPrincipal.Items)
            {
                if (pestaña.Header.ToString() == "Configuracion")
                {
                    tabPrincipal.SelectedItem = pestaña;
                    return;
                }
            }

            TabItem nuevaPestaña = new TabItem();
            nuevaPestaña.Header = "Configuracion";
            nuevaPestaña.Content = new Configuracion(client);

            tabPrincipal.Items.Add(nuevaPestaña);
            tabPrincipal.SelectedItem = nuevaPestaña;
        }

        private void AbrirMCP_Click(object sender, RoutedEventArgs e)
        {
            foreach (TabItem pestaña in tabPrincipal.Items)
            {
                if (pestaña.Header.ToString() == "Consultas MCP")
                {
                    tabPrincipal.SelectedItem = pestaña;
                    return;
                }
            }

            TabItem nuevaPestaña = new TabItem();
            nuevaPestaña.Header = "Consultas MCP";
            nuevaPestaña.Content = new MCP(client);

            tabPrincipal.Items.Add(nuevaPestaña);
            tabPrincipal.SelectedItem = nuevaPestaña;
        }

    }
}