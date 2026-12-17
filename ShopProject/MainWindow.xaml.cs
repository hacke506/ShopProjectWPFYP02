using System;
using System.Linq;
using System.Windows;
using System.Data.Entity;
using System.Security.Cryptography;

namespace ShopProject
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

            if (string.IsNullOrWhiteSpace(login) ||
                string.IsNullOrEmpty(password))
            {
                MessageBox.Show("Введите логин и пароль.");
                return;
            }

            try
            {
                using (var db = new BuildShopDBEntities())
                {
                    var user = db.Users
                        .AsNoTracking()
                        .Include(u => u.Roles)
                        .FirstOrDefault(u => u.Login.Trim() == login);

                    if (user == null || GuestCheckoutIdentity.IsReservedLogin(login) ||
                        user.Roles == null || string.IsNullOrWhiteSpace(user.Roles.RoleName) ||
                        user.Roles.RoleName.Trim() == "Гость")
                    {
                        MessageBox.Show("Неверный логин или пароль. Используйте данные из BuildShopDB.sql.",
                            "Авторизация", MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }

                    if (!VerifyPassword(password,
                        user.PasswordSalt,
                        user.PasswordHash))
                    {
                        MessageBox.Show("Неверный логин или пароль.");
                        return;
                    }

                    string fullName = user.LastName + " " +
                                      user.FirstName + " " +
                                      (user.MiddleName ?? "");

                    string role = user.Roles.RoleName.Trim();
                    if (role == "Авторизированный клиент" || role == "Авторизованный клиент")
                        role = "Клиент";

                    OpenShop(role, fullName.Trim(), user.Login, user.UserID);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось выполнить вход. Проверьте подключение к BuildShopDB.\n" + ex.Message,
                    "Ошибка авторизации", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private bool VerifyPassword(string password,
                                    byte[] salt,
                                    byte[] hash)
        {
            if (salt == null || salt.Length != 16 || hash == null || hash.Length != 32)
                return false;

            using (var pbkdf2 = new Rfc2898DeriveBytes(
                password,
                salt,
                600000,
                HashAlgorithmName.SHA256))
            {
                byte[] passwordHash = pbkdf2.GetBytes(hash.Length);

                int difference = 0;

                for (int i = 0; i < hash.Length; i++)
                {
                    difference |= passwordHash[i] ^ hash[i];
                }

                return difference == 0;
            }
        }

        private void BtnGuest_Click(object sender, RoutedEventArgs e)
        {
            OpenShop("Гость", "Гость");
        }

        private void OpenShop(string role, string fullName, string login = null, int? userID = null)
        {
            ShopWindow window = new ShopWindow(role, fullName, login, userID);

            Application.Current.MainWindow = window;
            window.Show();
            Close();
        }
    }
}