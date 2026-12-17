using System.Windows;
using System.Windows.Navigation;
using ShopProject.Pages;

namespace ShopProject.Windows
{
    public partial class MainWindow : Window
    {
        // Текущий авторизованный пользователь (null, если вошел Гость)
        public static Users CurrentUser { get; set; }

        public static string CurrentRole
        {
            get
            {
                string role = CurrentUser?.Roles?.RoleName?.Trim();
                if (role == "Авторизированный клиент" || role == "Авторизованный клиент")
                    return "Клиент";
                return role ?? "Гость";
            }
        }

        public static bool IsAdministrator => CurrentRole == "Администратор";
        public static bool IsManager => CurrentRole == "Менеджер";
        public static bool IsClient => CurrentRole == "Клиент";

        public MainWindow()
        {
            InitializeComponent();
            MainFrame.Navigate(new LoginPage());
        }

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            if (MainFrame.Content is MainPage catalog && catalog.HasCartItems &&
                MessageBox.Show("В корзине остались товары. Выйти без оформления заказа?", "Выход",
                    MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
                return;

            if (MainFrame.CanGoBack)
            {
                MainFrame.GoBack();
            }
        }

        private void MainFrame_Navigated(object sender, NavigationEventArgs e)
        {
            // Обновляем заголовок окна под текущую страницу
            if (e.Content is LoginPage)
            {
                Title = "Авторизация";
            }
            else if (e.Content is System.Windows.Controls.Page page && !string.IsNullOrEmpty(page.Title))
            {
                this.Title = $"ООО «ВелосипедДрайв» — {page.Title}";
            }

            if (e.Content is LoginPage)
            {
                HeaderPanel.Visibility = Visibility.Collapsed;
                BackButton.Visibility = Visibility.Collapsed;
                CurrentUser = null;
                UserNameText.Text = "";
            }
            else
            {
                HeaderPanel.Visibility = Visibility.Visible;
                BackButton.Visibility = Visibility.Visible;
                // Если мы на странице заказов — кнопка возвращает к товарам, если на товарах — выходит в авторизацию
                BackButton.Content = (e.Content is OrdersPage) ? "Назад" : "Выйти";
                UserNameText.Text = CurrentUser != null
                    ? $"{CurrentUser.LastName} {CurrentUser.FirstName} {CurrentUser.Patronymic}".Trim()
                    : "Гость";
            }
        }
    }
}