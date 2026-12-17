using ShopProject.Pages;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Navigation;

namespace ShopProject.Windows
{
    public partial class ShopWindow : Window
    {
        private readonly string currentRole;

        public ShopWindow(string role, string fullName)
        {
            InitializeComponent();

            currentRole = role;

            TxtFullName.Text = fullName;
            TxtRole.Text = role;

            ConfigureMenu();

            MainFrame.Navigate(
                new ProductsPage(currentRole));
        }

        private void ConfigureMenu()
        {
            bool canManage =
                currentRole == "Администратор" ||
                currentRole == "Менеджер";

            BtnOrders.Visibility = canManage
                ? Visibility.Visible
                : Visibility.Collapsed;
        }

        private void BtnProducts_Click(
            object sender, RoutedEventArgs e)
        {
            MainFrame.Navigate(
                new ProductsPage(currentRole));
        }

        private void BtnOrders_Click(
            object sender, RoutedEventArgs e)
        {
            if (currentRole != "Администратор" &&
                currentRole != "Менеджер")
            {
                return;
            }

            Frame frame = new Frame();

            frame.NavigationUIVisibility =
                NavigationUIVisibility.Hidden;

            Window ordersWindow = new Window
            {
                Title = "Заказы — МирИгрушек",

                Width = 900,
                Height = 600,

                MinWidth = 700,
                MinHeight = 450,

                Owner = this,

                WindowStartupLocation =
                    WindowStartupLocation.CenterOwner,

                ShowInTaskbar = false,

                Content = frame
            };

            frame.Navigate(
                new OrdersPage(currentRole));

            ordersWindow.ShowDialog();
        }

        private void BtnExit_Click(
            object sender, RoutedEventArgs e)
        {
            MainWindow window = new MainWindow();

            window.Show();

            Close();
        }
    }
}