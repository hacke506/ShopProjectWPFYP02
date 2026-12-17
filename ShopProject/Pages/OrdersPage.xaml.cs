using System;
using System.Data.Entity;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using ShopProject.Windows;

namespace ShopProject.Pages
{
    public partial class OrdersPage : Page
    {
        public OrdersPage()
        {
            InitializeComponent();
            if (MainWindow.CurrentUser?.RoleID != 1)
            {
                AdminOrderPanel.Visibility = Visibility.Collapsed;
            }
            if (MainWindow.CurrentUser?.RoleID == 3) Title = "Мои заказы";
            LoadOrders();
        }

        private void LoadOrders()
        {
            var user = MainWindow.CurrentUser;
            if (user == null) return;
            try
            {
                using (var db = new BicycleShopDBEntities1())
                {
                    var query = db.Orders.Include(o => o.OrderStatuses)
                        .Include(o => o.PickupPoints).Include(o => o.OrderItems);
                    if (user.RoleID != 1 && user.RoleID != 2)
                    {
                        int id = user.UserID;
                        query = query.Where(o => o.UserID == id);
                    }

                    OrdersList.ItemsSource = query.OrderByDescending(o => o.OrderDate).ToList();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка загрузки заказов: " + ex.Message);
            }
        }

        private void AddOrderBtn_Click(object sender, RoutedEventArgs e)
        {
            if (MainWindow.CurrentUser?.RoleID != 1) return;
            var win = new OrderEditWindow(null);
            if (win.ShowDialog() == true) LoadOrders();
        }

        private void OrdersList_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (MainWindow.CurrentUser?.RoleID != 1) return;

            if (OrdersList.SelectedItem is Orders selected)
            {
                var win = new OrderEditWindow(selected);
                if (win.ShowDialog() == true) LoadOrders();
            }
        }

        private void DeleteOrderBtn_Click(object sender, RoutedEventArgs e)
        {
            if (MainWindow.CurrentUser?.RoleID != 1) return;
            if (!(OrdersList.SelectedItem is Orders selected))
            {
                MessageBox.Show("Выберите заказ для удаления.", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (MessageBox.Show($"Удалить заказ №{selected.OrderID}?", "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
            {
                using (var db = new BicycleShopDBEntities1())
                {
                    var order = db.Orders.Find(selected.OrderID);
                    if (order != null)
                    {
                        db.Orders.Remove(order);
                        db.SaveChanges();
                    }
                }
                LoadOrders();
            }
        }
    }
}