using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace ShopProject
{
    public partial class EditOrderPage : Page
    {
        private readonly string currentRole;
        private readonly int orderID;

        private readonly ObservableCollection<OrderProduct> items =
            new ObservableCollection<OrderProduct>();

        public class OrderProduct
        {
            public int ProductID { get; set; }
            public string Article { get; set; }
            public string ProductName { get; set; }
            public int Quantity { get; set; }
            public decimal UnitPrice { get; set; }
            public decimal Discount { get; set; }

            public decimal Total
            {
                get
                {
                    return Quantity * UnitPrice *
                           (1m - Discount / 100m);
                }
            }
        }

        public EditOrderPage(string role, int id = 0)
        {
            InitializeComponent();

            currentRole = role;
            orderID = id;

            ItemsGrid.ItemsSource = items;

            if (currentRole != "Администратор")
            {
                IsEnabled = false;
                MessageBox.Show("Недостаточно прав.");
                return;
            }

            try
            {
                LoadComboBoxes();

                if (orderID == 0)
                {
                    TxtTitle.Text = "Добавление заказа";

                    DateOrder.SelectedDate = DateTime.Today;

                    DateDelivery.SelectedDate =
                        DateTime.Today.AddDays(3);
                    var newStatus = ((System.Collections.Generic.IEnumerable<OrderStatuses>)ComboStatus.ItemsSource)
                        .FirstOrDefault(st => st.StatusName == "Новый");
                    if (newStatus != null) ComboStatus.SelectedValue = newStatus.StatusID;
                }
                else
                {
                    TxtTitle.Text = "Редактирование заказа №" +
                                    orderID;

                    LoadOrder();
                }
            }
            catch (Exception ex)
            {
                IsEnabled = false;

                MessageBox.Show(
                    "Ошибка загрузки: " + ex.Message);
            }
        }

        private void LoadComboBoxes()
        {
            using (var db = new BuildShopDBEntities())
            {
                ComboUser.ItemsSource = db.Users
                    .Where(u => (u.Roles.RoleName.Trim() == "Клиент" ||
                        u.Roles.RoleName.Trim() == "Авторизированный клиент" ||
                        u.Roles.RoleName.Trim() == "Авторизованный клиент") ||
                        (u.Roles.RoleName == "Гость" && u.Login == GuestCheckoutIdentity.ReservedLogin))
                    .OrderBy(u => u.LastName)
                    .Select(u => new
                    {
                        u.UserID,

                        FullName = u.LastName + " " +
                                   u.FirstName + " " +
                                   (u.MiddleName ?? "")
                    })
                    .ToList();

                ComboUser.DisplayMemberPath = "FullName";
                ComboUser.SelectedValuePath = "UserID";

                ComboPickupPoint.ItemsSource = db.PickupPoints
                    .Select(p => new
                    {
                        p.PickupPointID,

                        Address =
                            p.Streets.Cities.CityName + ", " +
                            p.Streets.StreetName + ", " +
                            p.HouseNumber
                    })
                    .ToList();

                ComboPickupPoint.DisplayMemberPath = "Address";

                ComboPickupPoint.SelectedValuePath =
                    "PickupPointID";

                ComboStatus.ItemsSource =
                    db.OrderStatuses.ToList();

                ComboStatus.DisplayMemberPath = "StatusName";
                ComboStatus.SelectedValuePath = "StatusID";

                ComboProduct.ItemsSource = db.Products
                    .OrderBy(p => p.ProductName)
                    .ToList();

                ComboProduct.DisplayMemberPath = "ProductName";
                ComboProduct.SelectedValuePath = "ProductID";
            }
        }

        private void LoadOrder()
        {
            using (var db = new BuildShopDBEntities())
            {
                var order = db.Orders.Find(orderID);

                if (order == null)
                {
                    IsEnabled = false;
                    MessageBox.Show("Заказ не найден.");
                    return;
                }

                if (db.OrderStatuses.Any(st => st.StatusID == order.StatusID && st.StatusName == "Выдан"))
                {
                    MessageBox.Show("Выданный заказ нельзя изменить. Его состав доступен в списке заказов.");
                    BtnSave.IsEnabled = false;
                    return;
                }

                ComboUser.SelectedValue = order.UserID;

                ComboPickupPoint.SelectedValue =
                    order.PickupPointID;

                ComboStatus.SelectedValue = order.StatusID;

                DateOrder.SelectedDate = order.OrderDate;

                DateDelivery.SelectedDate =
                    order.DeliveryDate;

                TxtPickupCode.Text = order.PickupCode;

                var orderItems = db.OrderItems
                    .Where(i => i.OrderID == orderID)
                    .Select(i => new
                    {
                        i.ProductID,
                        i.Products.Article,
                        i.Products.ProductName,
                        i.Quantity,
                        i.UnitPrice,
                        i.DiscountAtOrder
                    })
                    .ToList();

                items.Clear();

                foreach (var item in orderItems)
                {
                    items.Add(new OrderProduct
                    {
                        ProductID = item.ProductID,
                        Article = item.Article,
                        ProductName = item.ProductName,
                        Quantity = item.Quantity,
                        UnitPrice = item.UnitPrice,
                        Discount = item.DiscountAtOrder
                    });
                }

                UpdateTotal();
            }
        }

        private void BtnAddProduct_Click(
            object sender, RoutedEventArgs e)
        {
            if (currentRole != "Администратор")
                return;

            if (ComboProduct.SelectedValue == null)
            {
                MessageBox.Show("Выберите товар.");
                return;
            }

            int quantity;

            if (!int.TryParse(TxtQuantity.Text, out quantity) ||
                quantity <= 0)
            {
                MessageBox.Show("Введите корректное количество.");
                return;
            }

            int productID = (int)ComboProduct.SelectedValue;

            try
            {
                using (var db = new BuildShopDBEntities())
                {
                    var product = db.Products.Find(productID);

                    if (product == null)
                    {
                        MessageBox.Show("Товар не найден.");
                        return;
                    }

                    var existing = items.FirstOrDefault(
                        i => i.ProductID == productID);

                    int currentQuantity = existing == null
                        ? 0
                        : existing.Quantity;

                    if ((long)currentQuantity + quantity >
                        product.StockQuantity)
                    {
                        MessageBox.Show(
                            "Недостаточно товара на складе.");

                        return;
                    }

                    if (existing != null)
                    {
                        existing.Quantity += quantity;
                        ItemsGrid.Items.Refresh();
                    }
                    else
                    {
                        items.Add(new OrderProduct
                        {
                            ProductID = product.ProductID,
                            Article = product.Article,
                            ProductName = product.ProductName,
                            Quantity = quantity,
                            UnitPrice = product.Price,
                            Discount = Convert.ToDecimal(
                                product.Discount)
                        });
                    }

                    TxtQuantity.Text = "1";

                    UpdateTotal();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Ошибка добавления товара: " + ex.Message);
            }
        }

        private void BtnRemoveProduct_Click(
            object sender, RoutedEventArgs e)
        {
            if (currentRole != "Администратор")
                return;

            var selected =
                ItemsGrid.SelectedItem as OrderProduct;

            if (selected == null)
            {
                MessageBox.Show("Выберите товар из заказа.");
                return;
            }

            items.Remove(selected);

            UpdateTotal();
        }

        private void BtnChangeQuantity_Click(object sender, RoutedEventArgs e)
        {
            if (currentRole != "Администратор")
                return;

            var selected = ItemsGrid.SelectedItem as OrderProduct;
            int quantity;
            if (selected == null)
            {
                MessageBox.Show("Выберите позицию заказа.");
                return;
            }

            if (!int.TryParse(TxtQuantity.Text, out quantity) || quantity <= 0)
            {
                MessageBox.Show("Укажите новое количество.");
                return;
            }

            try
            {
                using (var db = new BuildShopDBEntities())
                {
                    var product = db.Products.Find(selected.ProductID);
                    if (product == null || quantity > product.StockQuantity)
                    {
                        MessageBox.Show("Недостаточно товара на складе.");
                        return;
                    }
                    selected.Quantity = quantity;
                }
                ItemsGrid.Items.Refresh();
                UpdateTotal();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка изменения количества: " + ex.Message);
            }
        }

        private void UpdateTotal()
        {
            decimal total = items.Sum(i => i.Total);

            TxtTotal.Text = "Итого: " +
                            total.ToString("N2") +
                            " руб.";
        }

        private void BtnSave_Click(
            object sender, RoutedEventArgs e)
        {
            if (currentRole != "Администратор")
                return;

            if (ComboUser.SelectedValue == null ||
                ComboPickupPoint.SelectedValue == null ||
                ComboStatus.SelectedValue == null)
            {
                MessageBox.Show("Заполните все списки.");
                return;
            }

            if (!DateOrder.SelectedDate.HasValue ||
                !DateDelivery.SelectedDate.HasValue)
            {
                MessageBox.Show("Укажите даты заказа.");
                return;
            }

            if (DateDelivery.SelectedDate.Value.Date <
                DateOrder.SelectedDate.Value.Date)
            {
                MessageBox.Show(
                    "Дата доставки не может быть раньше даты заказа.");

                return;
            }

            string code = TxtPickupCode.Text.Trim();
            if (code.Length != 6 || code.Any(ch => ch < '0' || ch > '9'))
            {
                MessageBox.Show("Код получения должен состоять из шести цифр.");
                return;
            }

            if (items.Count == 0)
            {
                MessageBox.Show(
                    "Добавьте хотя бы один товар в заказ.");

                return;
            }

            try
            {
                using (var db = new BuildShopDBEntities())
                using (var transaction =
                    db.Database.BeginTransaction(System.Data.IsolationLevel.Serializable))
                {
                    int statusID = (int)ComboStatus.SelectedValue;
                    var status = db.OrderStatuses.Find(statusID);
                    if (status == null)
                    {
                        MessageBox.Show("Статус заказа не найден.");
                        return;
                    }

                    int customerID = (int)ComboUser.SelectedValue;
                    if (!db.Users.Any(u => u.UserID == customerID &&
                        ((u.Roles.RoleName.Trim() == "Клиент" ||
                        u.Roles.RoleName.Trim() == "Авторизированный клиент" ||
                        u.Roles.RoleName.Trim() == "Авторизованный клиент") ||
                         (u.Roles.RoleName == "Гость" && u.Login == GuestCheckoutIdentity.ReservedLogin))))
                    {
                        MessageBox.Show("Выбранный покупатель недоступен.");
                        return;
                    }

                    bool isIssued = status.StatusName == "Выдан";
                    bool isCancelled = status.StatusName == "Отменён";
                    foreach (var item in items)
                    {
                        var product =
                            db.Products.Find(item.ProductID);

                        if (product == null)
                        {
                            MessageBox.Show(
                                "Один из товаров больше не существует.");

                            return;
                        }

                        if (!isCancelled && item.Quantity > product.StockQuantity)
                        {
                            MessageBox.Show(
                                "Недостаточно товара: " +
                                item.ProductName);

                            return;
                        }
                    }

                    Orders order;

                    if (orderID == 0)
                    {
                        order = new Orders();

                        db.Orders.Add(order);
                    }
                    else
                    {
                        order = db.Orders.Find(orderID);

                        if (order == null)
                        {
                            MessageBox.Show("Заказ не найден.");
                            return;
                        }

                        if (db.OrderStatuses.Any(st => st.StatusID == order.StatusID && st.StatusName == "Выдан"))
                        {
                            MessageBox.Show("Выданный заказ нельзя изменить.");
                            return;
                        }
                    }

                    order.UserID =
                        (int)ComboUser.SelectedValue;

                    order.PickupPointID =
                        (int)ComboPickupPoint.SelectedValue;

                    order.StatusID =
                        (int)ComboStatus.SelectedValue;

                    order.OrderDate =
                        DateOrder.SelectedDate.Value.Date;

                    order.DeliveryDate =
                        DateDelivery.SelectedDate.Value.Date;

                    order.PickupCode = code;

                    db.SaveChanges();

                    if (orderID != 0)
                    {
                        var oldItems = db.OrderItems
                            .Where(i => i.OrderID == orderID)
                            .ToList();

                        db.OrderItems.RemoveRange(oldItems);

                        db.SaveChanges();
                    }

                    foreach (var item in items)
                    {
                        var orderItem = new OrderItems
                        {
                            OrderID = order.OrderID,
                            ProductID = item.ProductID,
                            Quantity = item.Quantity,
                            UnitPrice = item.UnitPrice,
                            DiscountAtOrder = item.Discount
                        };

                        db.OrderItems.Add(orderItem);

                        // Stock is reduced once, when an order is marked as issued.
                        if (isIssued)
                            db.Products.Find(item.ProductID).StockQuantity -= item.Quantity;
                    }

                    db.SaveChanges();

                    transaction.Commit();
                }

                MessageBox.Show("Заказ успешно сохранён.");

                NavigationService.Navigate(
                    new OrdersPage(currentRole));
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Ошибка сохранения заказа: " + ex.Message);
            }
        }

        private void BtnBack_Click(
            object sender, RoutedEventArgs e)
        {
            NavigationService.Navigate(
                new OrdersPage(currentRole));
        }
    }
}