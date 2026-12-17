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

namespace ShopProject.Pages
{
    public partial class OrdersPage : Page
    {
        private readonly string currentRole;


        private void ConfigureInterface()
        {
            bool isAdmin = currentRole == "Администратор";
            bool isManager = currentRole == "Менеджер";

            BtnAdd.Visibility = isAdmin
                ? Visibility.Visible
                : Visibility.Collapsed;

            BtnEdit.Visibility = isAdmin || isManager
                ? Visibility.Visible
                : Visibility.Collapsed;

            BtnDelete.Visibility = isAdmin
                ? Visibility.Visible
                : Visibility.Collapsed;
        }

        private void BtnBack_Click(object sender, RoutedEventArgs e)
        {
            NavigationService.Navigate(new ProductsPage(currentRole));
        }

        private void BtnAdd_Click(object sender, RoutedEventArgs e)
        {
            NavigationService.Navigate(new EditOrderPage());
        }

        private void BtnEdit_Click(object sender, RoutedEventArgs e)
        {
            if (ListOrders.SelectedItem == null)
            {
                MessageBox.Show("Выберите заказ.");
                return;
            }

            // Редактирование выбранного заказа.
        }

        private void BtnDelete_Click(object sender, RoutedEventArgs e)
        {
            if (ListOrders.SelectedItem == null)
            {
                MessageBox.Show("Выберите заказ.");
                return;
            }

            if (MessageBox.Show("Удалить выбранный заказ?",
                "Удаление",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question) == MessageBoxResult.Yes)
            {
                // Удаление заказа из базы данных.
            }
        }


        public OrdersPage(string role)
        {
            InitializeComponent();

            currentRole = role;

            ConfigureInterface();
            LoadOrders();
        }

        private void LoadOrders()
        {
            try
            {
                using (var db = new ToyShopEntities())
                {
                    var orders = db.Orders.ToList();

                    ListOrders.ItemsSource = orders;

                    TxtOrderCount.Text =
                        "Количество заказов: " + orders.Count;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка загрузки заказов: " + ex.Message);
            }
        }


    }
}
