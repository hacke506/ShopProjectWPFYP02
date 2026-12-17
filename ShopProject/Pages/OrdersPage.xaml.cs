using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace ShopProject.Pages
{
    public partial class OrdersPage : Page
    {
        private readonly string currentRole;

        public OrdersPage(string role)
        {
            InitializeComponent();

            currentRole = role;

            LoadOrders();
        }

        private void LoadOrders()
        {
            if (currentRole != "Администратор" &&
                currentRole != "Менеджер")
            {
                return;
            }

            try
            {
                using (var db = new ToyShopEntities())
                {
                    var orders = (
                        from order in db.Orders

                        join user in db.Users
                            on order.UserID equals user.UserID

                        join status in db.OrderStatuses
                            on order.StatusID equals status.StatusID

                        orderby order.OrderID

                        select new
                        {
                            order.OrderID,
                            order.OrderDate,
                            order.DeliveryDate,
                            order.PickupPointID,
                            order.PickupCode,

                            CustomerName = user.LastName + " " +
                                           user.FirstName + " " +
                                           (user.MiddleName ?? ""),

                            StatusName = status.StatusName
                        }
                    ).ToList();

                    ListOrders.ItemsSource = orders;

                    TxtOrderCount.Text =
                        "Количество заказов: " + orders.Count;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Ошибка загрузки заказов: " + ex.Message,
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void BtnBack_Click(object sender, RoutedEventArgs e)
        {
            Window window = Window.GetWindow(this);

            if (window != null)
            {
                window.Close();
            }
        }
    }
}