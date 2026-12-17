using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace ShopProject.Pages
{
    public partial class OrdersPage : Page
    {
        private readonly string currentRole;
        private readonly int? customerID;

        public OrdersPage(string role, int? userID = null)
        {
            InitializeComponent();

            currentRole = role;
            customerID = role != "Администратор" && role != "Менеджер" && role != "Гость" ? userID : null;
            if (customerID.HasValue) TxtOrdersTitle.Text = "Мои заказы";

            LoadOrders();
        }

        private void LoadOrders()
        {
            if (currentRole != "Администратор" &&
                currentRole != "Менеджер" && !customerID.HasValue)
            {
                return;
            }

            try
            {
                using (var db = new ToyShopEntities())
                {
                    var query = db.Orders.AsQueryable();
                    if (customerID.HasValue)
                    {
                        int id = customerID.Value;
                        query = query.Where(o => o.UserID == id);
                    }
                    var orders = (
                        from order in query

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