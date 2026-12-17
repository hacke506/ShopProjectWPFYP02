using ShopProject.Pages;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Navigation;

namespace ShopProject.Windows
{
    public partial class ShopWindow : Window
    {
        private readonly string currentRole;
        private readonly CustomerCart cart;

        public ShopWindow(string role, string fullName, int? userID = null)
        {
            InitializeComponent();

            currentRole = role;
            if (role == "Гость" || (role != "Администратор" && role != "Менеджер" && userID.HasValue))
                cart = new CustomerCart(userID);

            TxtFullName.Text = fullName;
            TxtRole.Text = role;

            ConfigureMenu();

            MainFrame.Navigate(new ProductsPage(currentRole, cart));
        }

        private void ConfigureMenu()
        {
            bool canManage = currentRole == "Администратор" ||
                             currentRole == "Менеджер";

            BtnOrders.Content = canManage ? "Заказы" : "Мои заказы";
            BtnOrders.Visibility = canManage || (cart != null && cart.UserID.HasValue)
                ? Visibility.Visible
                : Visibility.Collapsed;
        }

        private void BtnProducts_Click(object sender, RoutedEventArgs e)
        {
            MainFrame.Navigate(new ProductsPage(currentRole, cart));
        }

        private void BtnOrders_Click(object sender, RoutedEventArgs e)
        {
            if (currentRole != "Администратор" &&
                currentRole != "Менеджер" && (cart == null || !cart.UserID.HasValue))
            {
                return;
            }

            Frame ordersFrame = new Frame();

            ordersFrame.NavigationUIVisibility =
                NavigationUIVisibility.Hidden;

            Window ordersWindow = new Window
            {
                Title = "Заказы — МирИгрушек",
                Width = 850,
                Height = 550,
                MinWidth = 650,
                MinHeight = 400,
                Owner = this,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                ShowInTaskbar = false,
                Content = ordersFrame
            };

            ordersFrame.Navigate(new OrdersPage(currentRole, cart == null ? (int?)null : cart.UserID));

            ordersWindow.ShowDialog();
        }

        private void BtnExit_Click(object sender, RoutedEventArgs e)
        {
            if (cart != null && cart.Lines.Count > 0 && MessageBox.Show(
                "В корзине остались товары. Выйти без оформления заказа?", "Выход",
                MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
                return;

            MainWindow window = new MainWindow();

            window.Show();

            Close();
        }
    }
}