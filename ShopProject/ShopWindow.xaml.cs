using System.Windows;
using System.Windows.Controls;

namespace ShopProject
{
    public partial class ShopWindow : Window
    {
        private readonly string currentRole;

        public ShopWindow(string role, string fullName)
        {
            InitializeComponent();

            currentRole = role;

            TxtRole.Text = role;
            TxtFullName.Text = fullName;

            ConfigureInterface();
            ShowProducts();
        }

        private void ConfigureInterface()
        {
            bool isAdmin = currentRole == "Администратор";
            bool isManager = currentRole == "Менеджер";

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

        private void BtnExit_Click(object sender, RoutedEventArgs e)
        {
            MainWindow window = new MainWindow();

            window.Show();
            Close();
        }
    }
}
