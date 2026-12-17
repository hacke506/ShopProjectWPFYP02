using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace ShopProject
{
    public partial class OrdersPage : Page
    {
        private readonly string currentRole;
        private readonly int? customerID;
        private bool isReady;

        public OrdersPage(string role, int? userID = null)
        {
            currentRole = role;
            customerID = role == "Клиент" ? userID : null;

            InitializeComponent();

            ConfigureInterface();

            if (!CanViewOrders())
                return;

            LoadStatuses();

            isReady = true;

            LoadOrders();
        }

        private bool CanViewOrders()
        {
            return currentRole == "Администратор" ||
                   currentRole == "Менеджер" ||
                   (currentRole == "Клиент" && customerID.HasValue);
        }

        private void ConfigureInterface()
        {
            bool isAdmin = currentRole == "Администратор";
            if (customerID.HasValue)
                TxtOrdersTitle.Text = "Мои заказы";

            BtnAdd.Visibility = isAdmin
                ? Visibility.Visible
                : Visibility.Collapsed;

            BtnEdit.Visibility = isAdmin
                ? Visibility.Visible
                : Visibility.Collapsed;

            BtnDelete.Visibility = isAdmin
                ? Visibility.Visible
                : Visibility.Collapsed;

            if (!CanViewOrders())
            {
                IsEnabled = false;
                MessageBox.Show("Недостаточно прав.");
            }
        }

        private void LoadStatuses()
        {
            try
            {
                using (var db = new BuildShopDBEntities())
                {
                    var statuses = db.OrderStatuses
                        .OrderBy(s => s.StatusName)
                        .ToList();

                    statuses.Insert(0, new OrderStatuses
                    {
                        StatusID = 0,
                        StatusName = "Все статусы"
                    });

                    ComboStatus.ItemsSource = statuses;
                    ComboStatus.DisplayMemberPath = "StatusName";
                    ComboStatus.SelectedValuePath = "StatusID";
                    ComboStatus.SelectedIndex = 0;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Ошибка загрузки статусов: " + ex.Message);
            }
        }

        private void LoadOrders()
        {
            if (!CanViewOrders())
                return;

            try
            {
                using (var db = new BuildShopDBEntities())
                {
                    var query = db.Orders.AsQueryable();
                    if (currentRole == "Клиент")
                    {
                        int id = customerID.Value;
                        query = query.Where(o => o.UserID == id);
                    }

                    string search = TxtSearch.Text.Trim();

                    if (!string.IsNullOrWhiteSpace(search))
                    {
                        int number;

                        if (int.TryParse(search, out number))
                        {
                            query = query.Where(o =>
                                o.OrderID == number ||
                                o.PickupCode.Contains(search));
                        }
                        else
                        {
                            query = query.Where(o =>
                                o.Users.LastName.Contains(search) ||
                                o.Users.FirstName.Contains(search) ||
                                o.Users.MiddleName.Contains(search) ||
                                o.PickupCode.Contains(search));
                        }
                    }

                    if (ComboStatus.SelectedValue is int)
                    {
                        int statusID =
                            (int)ComboStatus.SelectedValue;

                        if (statusID != 0)
                        {
                            query = query.Where(o =>
                                o.StatusID == statusID);
                        }
                    }

                    var orders = query
                        .OrderByDescending(o => o.OrderDate)
                        .Select(o => new
                        {
                            o.OrderID,
                            o.OrderDate,
                            o.DeliveryDate,
                            o.PickupCode,

                            FullName =
                                o.Users.LastName + " " +
                                o.Users.FirstName + " " +
                                (o.Users.MiddleName ?? ""),

                            Address =
                                o.PickupPoints.Streets.Cities.CityName +
                                ", " +
                                o.PickupPoints.Streets.StreetName +
                                ", " +
                                o.PickupPoints.HouseNumber,

                            StatusName =
                                o.OrderStatuses.StatusName,

                            TotalPrice = o.OrderItems
                                .Select(i => (decimal?)(
                                    i.Quantity *
                                    i.UnitPrice *
                                    (1m - i.DiscountAtOrder / 100m)
                                ))
                                .Sum() ?? 0m
                        })
                        .ToList();

                    OrdersGrid.ItemsSource = orders;

                    TxtOrderCount.Text =
                        "Количество заказов: " + orders.Count;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Ошибка загрузки заказов: " + ex.Message);
            }
        }

        private int GetSelectedOrderID()
        {
            var selected = OrdersGrid.SelectedItem;

            if (selected == null)
            {
                MessageBox.Show("Выберите заказ.");
                return 0;
            }

            return Convert.ToInt32(
                selected.GetType()
                        .GetProperty("OrderID")
                        .GetValue(selected));
        }

        private void TxtSearch_TextChanged(
            object sender, TextChangedEventArgs e)
        {
            if (isReady)
                LoadOrders();
        }

        private void ComboStatus_SelectionChanged(
            object sender, SelectionChangedEventArgs e)
        {
            if (isReady)
                LoadOrders();
        }

        private void BtnRefresh_Click(
            object sender, RoutedEventArgs e)
        {
            LoadOrders();
        }

        private void BtnDetails_Click(
            object sender, RoutedEventArgs e)
        {
            ShowOrderDetails();
        }

        private void OrdersGrid_MouseDoubleClick(
            object sender, MouseButtonEventArgs e)
        {
            if (OrdersGrid.SelectedItem != null)
                ShowOrderDetails();
        }

        private void ShowOrderDetails()
        {
            if (!CanViewOrders())
                return;

            int id = GetSelectedOrderID();

            if (id == 0)
                return;

            NavigationService.Navigate(
                new OrderDetailsPage(currentRole, id, customerID));
        }

        private void BtnAdd_Click(
            object sender, RoutedEventArgs e)
        {
            if (currentRole != "Администратор")
                return;

            NavigationService.Navigate(
                new EditOrderPage(currentRole));
        }

        private void BtnEdit_Click(
            object sender, RoutedEventArgs e)
        {
            if (currentRole != "Администратор")
                return;

            int id = GetSelectedOrderID();

            if (id == 0)
                return;

            try
            {
                using (var db = new BuildShopDBEntities())
                {
                    if (db.Orders.Any(o => o.OrderID == id && o.OrderStatuses.StatusName == "Выдан"))
                    {
                        MessageBox.Show("Выданный заказ нельзя изменить. Откройте его состав.");
                        return;
                    }
                }
                NavigationService.Navigate(new EditOrderPage(currentRole, id));
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка открытия заказа: " + ex.Message);
            }
        }



        private void BtnDelete_Click(
            object sender, RoutedEventArgs e)
        {
            if (currentRole != "Администратор")
                return;

            int id = GetSelectedOrderID();

            if (id == 0)
                return;

            MessageBoxResult result = MessageBox.Show(
                "Удалить заказ №" + id + " и все его позиции?",
                "Удаление заказа",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result != MessageBoxResult.Yes)
                return;

            try
            {
                using (var db = new BuildShopDBEntities())
                using (var transaction = db.Database.BeginTransaction(System.Data.IsolationLevel.Serializable))
                {
                    var order = db.Orders.Find(id);

                    if (order == null)
                    {
                        MessageBox.Show("Заказ не найден.");
                        return;
                    }

                    if (db.OrderStatuses.Any(st => st.StatusID == order.StatusID && st.StatusName == "Выдан"))
                    {
                        MessageBox.Show("Выданный заказ нельзя удалить, чтобы сохранить историю продаж.");
                        return;
                    }

                    var items = db.OrderItems
                        .Where(i => i.OrderID == id)
                        .ToList();

                    db.OrderItems.RemoveRange(items);
                    db.Orders.Remove(order);

                    db.SaveChanges();
                    transaction.Commit();
                }

                LoadOrders();

                MessageBox.Show("Заказ успешно удалён.");
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Ошибка удаления заказа: " + ex.Message);
            }
        }
    }
}