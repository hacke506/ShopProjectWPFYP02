using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using ShopProject.Windows;

namespace ShopProject.Pages
{
    public partial class MainPage : Page
    {
        private List<Products> _allProducts = new List<Products>();
        private CustomerCart cart;
        internal bool HasCartItems => cart != null && cart.Lines.Count > 0;

        public MainPage()
        {
            InitializeComponent();
            SetupRoleAccess();
            LoadProducts();
        }

        private void SetupRoleAccess()
        {
            var user = MainWindow.CurrentUser;
            bool isAdmin = user != null && user.RoleID == 1;
            bool isManager = user != null && user.RoleID == 2;
            bool isClient = user != null && user.RoleID == 3;

            FilterPanel.Visibility = user == null ? Visibility.Collapsed : Visibility.Visible;
            OrdersBtn.Visibility = isAdmin || isManager || isClient ? Visibility.Visible : Visibility.Collapsed;
            OrdersBtn.Content = isClient ? "Мои заказы" : "Заказы";
            AddBtn.Visibility = isAdmin ? Visibility.Visible : Visibility.Collapsed;
            EditBtn.Visibility = isAdmin ? Visibility.Visible : Visibility.Collapsed;
            DeleteBtn.Visibility = isAdmin ? Visibility.Visible : Visibility.Collapsed;

            if (isClient)
                cart = new CustomerCart(user.UserID);

            ClientPanel.Visibility = cart != null ? Visibility.Visible : Visibility.Collapsed;
            UpdateCartInfo();
        }

        public void LoadProducts()
        {
            try
            {
                using (var db = new BicycleShopDBEntities1())
                {
                    _allProducts = db.Products
                        .Include(p => p.Categories)
                        .Include(p => p.Manufacturers)
                        .Include(p => p.Suppliers)
                        .Include(p => p.Units)
                        .ToList();

                    int previousCategory = CategoryBox.SelectedValue is int ? (int)CategoryBox.SelectedValue : 0;
                    var categories = db.Categories.OrderBy(c => c.CategoryName).ToList();
                    categories.Insert(0, new Categories { CategoryID = 0, CategoryName = "Все категории" });
                    CategoryBox.ItemsSource = categories;
                    CategoryBox.SelectedValue = categories.Any(c => c.CategoryID == previousCategory) ? previousCategory : 0;
                }
                UpdateList();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки товаров:\n{ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void UpdateList()
        {
            if (_allProducts == null || ProductsList == null) return;

            IEnumerable<Products> list = _allProducts;

            // 1. Поиск по всем текстовым полям
            string query = SearchBox?.Text.Trim().ToLower() ?? "";
            if (!string.IsNullOrEmpty(query))
            {
                list = list.Where(p =>
                    p.ProductName.ToLower().Contains(query) ||
                    p.ProductArticle.ToLower().Contains(query) ||
                    (p.Description != null && p.Description.ToLower().Contains(query)) ||
                    p.Categories.CategoryName.ToLower().Contains(query) ||
                    p.Manufacturers.ManufacturerName.ToLower().Contains(query) ||
                    p.Suppliers.SupplierName.ToLower().Contains(query));
            }

            if (CategoryBox != null && CategoryBox.SelectedValue is int && (int)CategoryBox.SelectedValue != 0)
            {
                int categoryID = (int)CategoryBox.SelectedValue;
                list = list.Where(p => p.CategoryID == categoryID);
            }

            // 2. Фильтр по скидке
            if (DiscountBox != null)
            {
                switch (DiscountBox.SelectedIndex)
                {
                    case 1: list = list.Where(p => p.Discount >= 0 && p.Discount < 12); break;
                    case 2: list = list.Where(p => p.Discount >= 12 && p.Discount < 19); break;
                    case 3: list = list.Where(p => p.Discount >= 19); break;
                }
            }

            // 3. Сортировка
            if (SortBox != null)
            {
                switch (SortBox.SelectedIndex)
                {
                    case 1: list = list.OrderBy(p => p.FinalPrice); break;
                    case 2: list = list.OrderByDescending(p => p.FinalPrice); break;
                    case 3: list = list.OrderBy(p => p.StockQuantity); break;
                    case 4: list = list.OrderByDescending(p => p.StockQuantity); break;
                    case 5: list = list.OrderBy(p => p.Discount); break;
                    case 6: list = list.OrderByDescending(p => p.Discount); break;
                }
            }

            ProductsList.ItemsSource = list.ToList();
        }

        private void FilterChanged(object sender, EventArgs e) => UpdateList();

        private void UpdateCartInfo()
        {
            if (cart != null)
                TxtCartInfo.Text = "В корзине: " + cart.Lines.Sum(i => (long)i.Quantity);
        }

        private void BtnAddToCart_Click(object sender, RoutedEventArgs e)
        {
            if (cart == null) return;
            var selected = ProductsList.SelectedItem as Products;
            if (selected == null)
            {
                MessageBox.Show("Выберите товар.");
                return;
            }

            int quantity;
            if (!int.TryParse(TxtCartQuantity.Text, out quantity) || quantity <= 0)
            {
                MessageBox.Show("Введите положительное количество.");
                return;
            }

            string id = selected.ProductArticle;
            try
            {
                using (var db = new BicycleShopDBEntities1())
                {
                    var p = db.Products.Find(id);
                    if (p == null)
                    {
                        MessageBox.Show("Товар больше недоступен.");
                        LoadProducts();
                        return;
                    }

                    var line = cart.Lines.FirstOrDefault(i => i.ProductID == id);
                    long requested = (line == null ? 0L : line.Quantity) + quantity;
                    if (requested > p.StockQuantity)
                    {
                        MessageBox.Show("Недостаточно товара на складе.");
                        return;
                    }

                    if (line == null)
                    {
                        line = new CartLine { ProductID = id, Article = p.ProductArticle, ProductName = p.ProductName };
                        cart.Lines.Add(line);
                    }
                    line.Quantity = (int)requested;
                    line.UnitPrice = p.Price;
                    line.Discount = p.Discount;
                    UpdateCartInfo();
                    TxtCartQuantity.Text = "1";
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка добавления товара: " + ex.Message);
            }
        }

        private void BtnCart_Click(object sender, RoutedEventArgs e)
        {
            if (cart == null) return;
            var window = new CartWindow(cart) { Owner = Window.GetWindow(this) };
            window.ShowDialog();
            UpdateCartInfo();
            LoadProducts();
        }

        private void DeleteBtn_Click(object sender, RoutedEventArgs e)
        {
            if (MainWindow.CurrentUser?.RoleID != 1) return;
            var selected = ProductsList.SelectedItem as Products;
            if (selected == null)
            {
                MessageBox.Show("Выберите товар из списка для удаления.", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (MessageBox.Show($"Удалить товар «{selected.ProductName}»?", "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
                return;

            using (var db = new BicycleShopDBEntities1())
            {
                bool isInOrder = db.OrderItems.Any(oi => oi.ProductArticle == selected.ProductArticle);
                if (isInOrder)
                {
                    MessageBox.Show("Невозможно удалить товар, так как он присутствует в оформленных заказах!", "Ошибка удаления", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                var item = db.Products.Find(selected.ProductArticle);
                if (item != null)
                {
                    db.Products.Remove(item);
                    db.SaveChanges();
                }
            }

            LoadProducts();
            MessageBox.Show("Товар успешно удален.", "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void AddBtn_Click(object sender, RoutedEventArgs e)
        {
            if (MainWindow.CurrentUser?.RoleID != 1) return;
            var win = new ProductEditWindow(null);
            if (win.ShowDialog() == true)
            {
                LoadProducts();
            }
        }

        private void ProductsList_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            EditSelectedProduct(false);
        }

        private void EditBtn_Click(object sender, RoutedEventArgs e)
        {
            EditSelectedProduct(true);
        }

        private void EditSelectedProduct(bool showWarning)
        {
            if (MainWindow.CurrentUser?.RoleID != 1) return;
            var selected = ProductsList.SelectedItem as Products;
            if (selected == null)
            {
                if (showWarning) MessageBox.Show("Выберите товар для редактирования.");
                return;
            }

            try
            {
                var win = new ProductEditWindow(selected) { Owner = Window.GetWindow(this) };
                if (win.ShowDialog() == true)
                    LoadProducts();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось открыть карточку товара: " + ex.Message);
            }
        }

        private void OrdersBtn_Click(object sender, RoutedEventArgs e)
        {
            if (MainWindow.CurrentUser != null)
                NavigationService.Navigate(new OrdersPage());
        }
    }
}