using System;
using System.Linq;
using System.Data.Entity;
using System.Security.Cryptography;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using ShopProject.Windows;

namespace ShopProject.Pages
{
    public partial class LoginPage : Page
    {
        public LoginPage()
        {
            InitializeComponent();
        }

        private void LoginButton_Click(object sender, RoutedEventArgs e)
        {
            string login = LoginBox.Text.Trim();
            string password = PasswordBox.Password;

            if (string.IsNullOrEmpty(login) || string.IsNullOrEmpty(password))
            {
                MessageBox.Show("Пожалуйста, введите логин и пароль.", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                using (var db = new BicycleShopDBEntities1())
                {
                    var user = db.Users.AsNoTracking().Include(u => u.Roles)
                        .FirstOrDefault(u => u.Login.Trim() == login);

                    if (user == null || GuestCheckoutIdentity.IsReservedLogin(login) ||
                        user.Roles == null || string.IsNullOrWhiteSpace(user.Roles.RoleName) ||
                        !IsSupportedRole(user.Roles.RoleName) ||
                        !VerifyPassword(password, user.Password))
                    {
                        MessageBox.Show("Неверный логин или пароль. Проверьте раскладку клавиатуры и повторите ввод.", "Ошибка авторизации", MessageBoxButton.OK, MessageBoxImage.Error);
                        return;
                    }

                    MainWindow.CurrentUser = user;
                    NavigationService.Navigate(new MainPage());
                }
            }
            catch (Exception ex)
            {
                MainWindow.CurrentUser = null;
                MessageBox.Show($"Не удалось выполнить вход. Проверьте подключение к BicycleShopDB:\n{ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void GuestButton_Click(object sender, RoutedEventArgs e)
        {
            MainWindow.CurrentUser = null;
            NavigationService.Navigate(new MainPage());
        }

        private static bool IsSupportedRole(string role)
        {
            role = role?.Trim();
            return role == "Администратор" || role == "Менеджер" || role == "Клиент" ||
                   role == "Авторизированный клиент" || role == "Авторизованный клиент";
        }

        private static bool VerifyPassword(string password, string storedPassword)
        {
            if (string.IsNullOrEmpty(storedPassword))
                return false;

            // The imported legacy database can contain plain text or a SHA-256
            // value written by SQL Server (NVARCHAR/UTF-16LE) or C# (UTF-8).
            string hash = storedPassword.Trim();
            bool prefixed = hash.StartsWith("0x", StringComparison.OrdinalIgnoreCase);
            if (prefixed)
                hash = hash.Substring(2);

            if (hash.Length == 64 && hash.All(Uri.IsHexDigit))
            {
                return string.Equals(hash, ComputeSha256(password, Encoding.UTF8),
                           StringComparison.OrdinalIgnoreCase) ||
                       string.Equals(hash, ComputeSha256(password, Encoding.Unicode),
                           StringComparison.OrdinalIgnoreCase);
            }

            // Do not interpret invalid prefixed hash data as a plain password.
            return !prefixed && string.Equals(storedPassword, password, StringComparison.Ordinal);
        }

        private static string ComputeSha256(string input, Encoding encoding)
        {
            using (SHA256 sha256 = SHA256.Create())
            {
                byte[] bytes = sha256.ComputeHash(encoding.GetBytes(input));
                return BitConverter.ToString(bytes).Replace("-", "");
            }
        }
    }
}
