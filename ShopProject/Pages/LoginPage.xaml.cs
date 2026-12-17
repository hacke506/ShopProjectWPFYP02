using System;
using System.Linq;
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
                string hash = ComputeSha256(password);

                using (var db = new BicycleShopDBEntities1())
                {
                    var user = db.Users.FirstOrDefault(u => u.Login == login && u.Password == hash);

                    if (user == null || GuestCheckoutIdentity.IsReservedLogin(login) || user.Roles.RoleName == "Гость")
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
                MessageBox.Show($"Ошибка подключения к базе данных:\n{ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void GuestButton_Click(object sender, RoutedEventArgs e)
        {
            MainWindow.CurrentUser = null;
            NavigationService.Navigate(new MainPage());
        }

        /// <summary>
        /// Вычисляет SHA-256 хеш строки в верхнем регистре (аналогично HASHBYTES в SQL Server).
        /// </summary>
        private string ComputeSha256(string input)
        {
            using (SHA256 sha256 = SHA256.Create())
            {
                byte[] bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(input));
                StringBuilder sb = new StringBuilder();
                foreach (byte b in bytes)
                {
                    sb.Append(b.ToString("X2"));
                }
                return sb.ToString();
            }
        }
    }
}