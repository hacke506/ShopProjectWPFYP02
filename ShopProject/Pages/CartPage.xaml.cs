using System;
using System.Data;
using System.Linq;
using System.Security.Cryptography;
using System.Windows;
using System.Windows.Controls;

namespace ShopProject
{
    public partial class CartPage : Page
    {
        private readonly CustomerCart cart;
        private bool pickupLoaded;

        public CartPage(CustomerCart cart)
        {
            this.cart = cart ?? throw new ArgumentNullException("cart");
            InitializeComponent();

            CartGrid.ItemsSource = cart.Lines;
            TxtDelivery.Text = "Ориентировочная дата получения: " +
                DateTime.Today.AddDays(3).ToString("dd.MM.yyyy");

            try
            {
                using (var db = new BuildShopDBEntities())
                {
                    ComboPickupPoint.ItemsSource = db.PickupPoints.Select(p => new
                    {
                        p.PickupPointID,
                        Address = p.Streets.Cities.CityName + ", " + p.Streets.StreetName +
                            ", д. " + p.HouseNumber
                    }).ToList();
                    pickupLoaded = true;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось загрузить пункты выдачи: " + ex.Message);
            }

            UpdateTotal();
        }

        private void UpdateTotal()
        {
            CartGrid.Items.Refresh();
            TxtTotal.Text = "Итого: " + cart.Lines.Sum(i => i.Total).ToString("N2") + " руб.";
            BtnCheckout.IsEnabled = cart.UserID.HasValue && pickupLoaded && cart.Lines.Count > 0;
        }

        private void CartGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            var line = CartGrid.SelectedItem as CartLine;
            if (line != null)
                TxtQuantity.Text = line.Quantity.ToString();
        }

        private void BtnBack_Click(object sender, RoutedEventArgs e)
        {
            NavigationService.Navigate(new ProductsPage("Клиент", cart));
        }

        private void BtnQuantity_Click(object sender, RoutedEventArgs e)
        {
            var line = CartGrid.SelectedItem as CartLine;
            int quantity;
            if (line == null)
            {
                MessageBox.Show("Выберите позицию в корзине.");
                return;
            }

            if (!int.TryParse(TxtQuantity.Text, out quantity) || quantity <= 0)
            {
                MessageBox.Show("Введите положительное количество.");
                return;
            }

            try
            {
                using (var db = new BuildShopDBEntities())
                {
                    var p = db.Products.Find(line.ProductID);
                    if (p == null || quantity > p.StockQuantity)
                    {
                        MessageBox.Show("Недостаточно товара на складе.");
                        return;
                    }

                    line.Quantity = quantity;
                    line.UnitPrice = p.Price;
                    line.Discount = p.Discount;
                }
                UpdateTotal();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка изменения количества: " + ex.Message);
            }
        }

        private void BtnRemove_Click(object sender, RoutedEventArgs e)
        {
            var line = CartGrid.SelectedItem as CartLine;
            if (line == null)
            {
                MessageBox.Show("Выберите позицию в корзине.");
                return;
            }

            cart.Lines.Remove(line);
            UpdateTotal();
        }

        private void BtnCheckout_Click(object sender, RoutedEventArgs e)
        {
            if (!cart.UserID.HasValue)
            {
                MessageBox.Show("Для оформления заказа войдите как клиент.");
                return;
            }

            if (cart.Lines.Count == 0)
            {
                MessageBox.Show("Добавьте товары в корзину.");
                return;
            }

            if (!(ComboPickupPoint.SelectedValue is int))
            {
                MessageBox.Show("Выберите пункт выдачи.");
                return;
            }

            int pickupID = (int)ComboPickupPoint.SelectedValue;
            if (MessageBox.Show("Оформить заказ на сумму " +
                cart.Lines.Sum(i => i.Total).ToString("N2") + " руб.?",
                "Подтверждение заказа", MessageBoxButton.YesNo,
                MessageBoxImage.Question) != MessageBoxResult.Yes)
                return;

            int newOrderID;
            string pickupCode;
            try
            {
                using (var db = new BuildShopDBEntities())
                using (var transaction = db.Database.BeginTransaction(IsolationLevel.Serializable))
                {
                    if (!cart.UserID.HasValue || !db.Users.Any(u => u.UserID == cart.UserID.Value && (u.Roles.RoleName.Trim() == "Клиент" ||
                        u.Roles.RoleName.Trim() == "Авторизированный клиент" ||
                        u.Roles.RoleName.Trim() == "Авторизованный клиент")))
                    {
                        MessageBox.Show("Сеанс клиента недействителен. Войдите снова.");
                        return;
                    }

                    if (!db.PickupPoints.Any(p => p.PickupPointID == pickupID))
                    {
                        MessageBox.Show("Пункт выдачи недоступен.");
                        return;
                    }

                    var status = db.OrderStatuses.FirstOrDefault(st => st.StatusName.Trim() == "Новый");
                    if (status == null)
                    {
                        MessageBox.Show("В базе отсутствует статус «Новый».");
                        return;
                    }

                    bool changed = false;

                    // Check each product again and use the latest price from the database.
                    foreach (var line in cart.Lines)
                    {
                        var product = db.Products.Find(line.ProductID);
                        if (product == null || line.Quantity <= 0 || line.Quantity > product.StockQuantity)
                        {
                            MessageBox.Show("Недоступное количество: " + line.ProductName +
                                ". Измените количество или удалите товар из корзины.");
                            UpdateTotal();
                            return;
                        }

                        if (line.UnitPrice != product.Price || line.Discount != product.Discount)
                        {
                            line.UnitPrice = product.Price;
                            line.Discount = product.Discount;
                            changed = true;
                        }
                    }

                    if (changed)
                    {
                        UpdateTotal();
                        MessageBox.Show("Цены изменились. Проверьте новую сумму и подтвердите заказ снова.");
                        return;
                    }

                    pickupCode = CreatePickupCode(db);
                    var order = new Orders
                    {
                        UserID = cart.UserID.Value,
                        PickupPointID = pickupID,
                        StatusID = status.StatusID,
                        OrderDate = DateTime.Today,
                        DeliveryDate = DateTime.Today.AddDays(3),
                        PickupCode = pickupCode
                    };

                    db.Orders.Add(order);
                    db.SaveChanges();

                    foreach (var line in cart.Lines)
                    {
                        db.OrderItems.Add(new OrderItems
                        {
                            OrderID = order.OrderID,
                            ProductID = line.ProductID,
                            Quantity = line.Quantity,
                            UnitPrice = line.UnitPrice,
                            DiscountAtOrder = line.Discount
                        });
                    }

                    db.SaveChanges();
                    transaction.Commit();
                    newOrderID = order.OrderID;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось оформить заказ: " + ex.Message);
                return;
            }

            cart.Lines.Clear();
            UpdateTotal();
            MessageBox.Show("Заказ №" + newOrderID + " оформлен. Код получения: " + pickupCode +
                "\nСохраните номер заказа и код получения.", "Заказ оформлен",
                MessageBoxButton.OK, MessageBoxImage.Information);
            NavigationService.Navigate(new OrdersPage("Клиент", cart.UserID));
        }

        private static string CreatePickupCode(BuildShopDBEntities db)
        {
            var bytes = new byte[4];
            using (var random = RandomNumberGenerator.Create())
            {
                for (int attempt = 0; attempt < 30; attempt++)
                {
                    random.GetBytes(bytes);
                    string code = (100000u + BitConverter.ToUInt32(bytes, 0) % 900000u).ToString();
                    if (!db.Orders.Any(o => o.PickupCode == code))
                        return code;
                }
            }
            throw new InvalidOperationException("Не удалось сформировать код получения. Повторите попытку.");
        }
    }
}
