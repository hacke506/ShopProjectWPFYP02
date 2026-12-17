using System;
using System.Data.Entity;
using System.Linq;
using System.Security.Cryptography;
using System.Windows;

namespace ShopProject.Windows
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
        }

        private void BtnLogin_Click(object sender, RoutedEventArgs e)
        {
            string login = TxtLogin.Text.Trim();
            string password = TxtPassword.Password;

            if (string.IsNullOrWhiteSpace(login) || string.IsNullOrEmpty(password))
            {
                MessageBox.Show("Введите логин и пароль.", "Авторизация",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                using (var db = new ToyShopEntities())
                {
                    var user = db.Users.AsNoTracking().Include(u => u.Roles)
                        .FirstOrDefault(u => u.Login.Trim() == login);

                    if (user == null || GuestCheckoutIdentity.IsReservedLogin(login) ||
                        user.Roles == null || !VerifyPassword(password, user.PasswordSalt, user.PasswordHash))
                    {
                        MessageBox.Show("Неверный логин или пароль.", "Авторизация",
                            MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }

                    string role = user.Roles.RoleName?.Trim();
                    if (role == "Авторизированный клиент" || role == "Авторизованный клиент")
                        role = "Клиент";

                    if (role != "Администратор" && role != "Менеджер" && role != "Клиент")
                    {
                        MessageBox.Show("Роль пользователя недоступна.");
                        return;
                    }

                    string fullName = (user.LastName + " " + user.FirstName + " " +
                        (user.MiddleName ?? "")).Trim();
                    var window = new ShopWindow(role, fullName, user.UserID);
                    Application.Current.MainWindow = window;
                    window.Show();
                    Close();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка авторизации: " + ex.Message,
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // Parameters verified against the original test workbook and SQL dump.
        private static bool VerifyPassword(string password, byte[] salt, byte[] hash)
        {
            if (salt == null || salt.Length != 16 || hash == null || hash.Length != 32)
                return false;

            using (var pbkdf2 = new Rfc2898DeriveBytes(password, salt, 600000,
                HashAlgorithmName.SHA256))
            {
                byte[] result = pbkdf2.GetBytes(hash.Length);
                int difference = 0;
                for (int i = 0; i < hash.Length; i++)
                    difference |= result[i] ^ hash[i];
                return difference == 0;
            }
        }

        private void BtnGuest_Click(object sender, RoutedEventArgs e)
        {
            var window = new ShopWindow("Гость", "Гость");
            Application.Current.MainWindow = window;
            window.Show();
            Close();
        }
    }
}
