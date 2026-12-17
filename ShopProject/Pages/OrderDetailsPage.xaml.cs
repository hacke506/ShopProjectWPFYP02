using System;
using System.Data.Entity;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace ShopProject
{
    public partial class OrderDetailsPage : Page
    {
        private readonly string currentRole;

        public OrderDetailsPage(string role, int id)
        {
            InitializeComponent();
            currentRole = role;
            if (role != "Администратор" && role != "Менеджер")
            {
                IsEnabled = false;
                return;
            }

            try
            {
                using (var db = new BuildShopDBEntities())
                {
                    var order = db.Orders
                        .Include(o => o.Users)
                        .Include(o => o.OrderStatuses)
                        .Include(o => o.PickupPoints.Streets.Cities)
                        .FirstOrDefault(o => o.OrderID == id);

                    if (order == null)
                    {
                        TxtTitle.Text = "Заказ не найден";
                        return;
                    }

                    TxtTitle.Text = "Заказ №" + id;
                    TxtCustomer.Text = "Покупатель: " + order.Users.LastName + " " +
                        order.Users.FirstName + " " + (order.Users.MiddleName ?? "");
                    TxtStatus.Text = "Статус: " + order.OrderStatuses.StatusName;
                    TxtAddress.Text = "Пункт выдачи: " + order.PickupPoints.Streets.Cities.CityName +
                        ", " + order.PickupPoints.Streets.StreetName + ", д. " + order.PickupPoints.HouseNumber;
                    TxtOrderDate.Text = "Дата оформления: " + order.OrderDate.ToString("dd.MM.yyyy");
                    TxtDeliveryDate.Text = "Дата доставки: " + order.DeliveryDate.ToString("dd.MM.yyyy");
                    TxtPickupCode.Text = "Код выдачи: " + order.PickupCode;

                    var items = db.OrderItems.Where(i => i.OrderID == id)
                        .Select(i => new
                        {
                            i.Products.Article,
                            i.Products.ProductName,
                            i.Quantity,
                            i.UnitPrice,
                            Discount = i.DiscountAtOrder,
                            Total = i.Quantity * i.UnitPrice * (1m - i.DiscountAtOrder / 100m)
                        }).ToList();
                    ItemsGrid.ItemsSource = items;
                    TxtTotal.Text = "Итого: " + items.Sum(i => i.Total).ToString("N2") + " руб.";
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка загрузки заказа: " + ex.Message);
            }
        }

        private void BtnBack_Click(object sender, RoutedEventArgs e)
        {
            NavigationService.Navigate(new OrdersPage(currentRole));
        }
    }
}
