using System.Windows;
using System.Windows.Controls;

namespace ShopProject
{
    public partial class ShopWindow : Window
    {
        private readonly string currentRole;
        private readonly string currentLogin;

        public ShopWindow(string role, string fullName, string login = null)
        {
            InitializeComponent();

            currentRole = role;
            currentLogin = login;

            TxtRole.Text = role;
            TxtFullName.Text = fullName;

            ConfigureInterface();
            ShowProducts();
        }

        private void ConfigureInterface()
        {
            bool isAdmin = currentRole == "Администратор";
            bool isManager = currentRole == "Менеджер";

            BtnProfile.Visibility = string.IsNullOrEmpty(currentLogin) ? Visibility.Collapsed : Visibility.Visible;
            BtnOrders.Visibility = isAdmin || isManager
                ? Visibility.Visible
                : Visibility.Collapsed;
        }

        private void ShowProducts()
        {
            MainFrame.Navigate(new ProductsPage(currentRole));
        }

        private void BtnProducts_Click(object sender, RoutedEventArgs e)
        {
            ShowProducts();
        }

        private void BtnOrders_Click(object sender, RoutedEventArgs e)
        {
            if (currentRole != "Администратор" &&
                currentRole != "Менеджер")
                return;

            MainFrame.Navigate(new OrdersPage(currentRole));
        }

        private void BtnProfile_Click(object sender, RoutedEventArgs e)
        {
            if (!string.IsNullOrEmpty(currentLogin))
                MainFrame.Navigate(new ProfilePage(TxtFullName.Text, currentRole, currentLogin));
        }

        private void BtnExit_Click(object sender, RoutedEventArgs e)
        {
            MainWindow window = new MainWindow();

            Application.Current.MainWindow = window;
            window.Show();
            Close();
        }
    }
}
