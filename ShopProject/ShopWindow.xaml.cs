using System.Windows;
using System.Windows.Controls;

namespace ShopProject
{
    public partial class ShopWindow : Window
    {
        private readonly string currentRole;
        private readonly string currentLogin;
        private readonly CustomerCart cart;

        public ShopWindow(string role, string fullName, string login = null, int? userID = null)
        {
            InitializeComponent();

            currentRole = role;
            currentLogin = login;
            cart = role == "Гость" || (role == "Клиент" && userID.HasValue)
                ? new CustomerCart(userID)
                : null;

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
            BtnCart.Visibility = cart != null ? Visibility.Visible : Visibility.Collapsed;
            BtnOrders.Content = currentRole == "Клиент" ? "Мои заказы" : "Заказы";
            BtnExit.Content = currentRole == "Гость" ? "Войти" : "Выйти";
            BtnOrders.Visibility = isAdmin || isManager || (cart != null && cart.UserID.HasValue)
                ? Visibility.Visible
                : Visibility.Collapsed;
        }

        private void ShowProducts()
        {
            MainFrame.Navigate(new ProductsPage(currentRole, cart));
        }

        private void BtnProducts_Click(object sender, RoutedEventArgs e)
        {
            ShowProducts();
        }

        private void BtnOrders_Click(object sender, RoutedEventArgs e)
        {
            if (currentRole != "Администратор" &&
                currentRole != "Менеджер" && (cart == null || !cart.UserID.HasValue))
                return;

            MainFrame.Navigate(new OrdersPage(currentRole, cart == null ? (int?)null : cart.UserID));
        }

        private void BtnCart_Click(object sender, RoutedEventArgs e)
        {
            if (cart != null)
                MainFrame.Navigate(new CartPage(cart));
        }

        private void BtnProfile_Click(object sender, RoutedEventArgs e)
        {
            if (!string.IsNullOrEmpty(currentLogin))
                MainFrame.Navigate(new ProfilePage(TxtFullName.Text, currentRole, currentLogin));
        }

        private void BtnExit_Click(object sender, RoutedEventArgs e)
        {
            if (cart != null && cart.Lines.Count > 0 &&
                MessageBox.Show("В корзине остались товары. Выйти без оформления заказа?",
                    "Выход", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
                return;

            MainWindow window = new MainWindow();

            Application.Current.MainWindow = window;
            window.Show();
            Close();
        }
    }
}
