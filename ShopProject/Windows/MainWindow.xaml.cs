using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace ShopProject.Windows
{
    /// <summary>
    /// Логика взаимодействия для MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
        }

        private void BtnLogin_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(TxtLogin.Text) ||
                string.IsNullOrWhiteSpace(TxtPassword.Password))
            {
                MessageBox.Show(
                    "Введите логин и пароль.",
                    "Предупреждение",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return;
            }


            using (var db = new ToyShopEntities())
            {
                string login = TxtLogin.Text.Trim();

                var user = db.Users.FirstOrDefault(u => u.Login == login);

                if (user == null)
                {
                    MessageBox.Show("Пользователь не найден.");
                    return;
                }

                MessageBox.Show("Пользователь найден. Роль: "
                    + user.Roles.RoleName);


                string fullName = user.LastName + " "
                + user.FirstName + " "
                + user.MiddleName;

                ShopWindow window = new ShopWindow(
                    user.Roles.RoleName,
                    fullName);

                window.Show();
                Close();
            }


        }




        private void BtnGuest_Click(object sender, RoutedEventArgs e)
        {
            ShopWindow window = new ShopWindow("Гость", "Гость");
            window.Show();
            Close();
        }
    }
}
