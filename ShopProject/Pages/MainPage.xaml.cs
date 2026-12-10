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

        public MainPage()
        {
            InitializeComponent();
            SetupRoleAccess();
            LoadProducts();
        }

        private void SetupRoleAccess()
        {
            var user = MainWindow.CurrentUser;

            // Гость (null) или Авторизированный клиент (RoleID == 3)
            if (user == null || user.RoleID == 3)
            {
                FilterPanel.Visibility = Visibility.Collapsed;
                OrdersBtn.Visibility = Visibility.Collapsed;
                AddBtn.Visibility = Visibility.Collapsed;
                DeleteBtn.Visibility = Visibility.Collapsed;
            }
            // Менеджер (RoleID == 2)
            else if (user.RoleID == 2)
            {
                AddBtn.Visibility = Visibility.Collapsed;
                DeleteBtn.Visibility = Visibility.Collapsed;
            }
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
                    (p.Description != null && p.Description.ToLower().Contains(query)) ||
                    p.Categories.CategoryName.ToLower().Contains(query) ||
                    p.Manufacturers.ManufacturerName.ToLower().Contains(query) ||
                    p.Suppliers.SupplierName.ToLower().Contains(query));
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

        private void DeleteBtn_Click(object sender, RoutedEventArgs e)
        {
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
            var win = new ProductEditWindow(null);
            if (win.ShowDialog() == true)
            {
                LoadProducts();
            }
        }

        private void ProductsList_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (MainWindow.CurrentUser?.RoleID != 1) return;

            var selected = ProductsList.SelectedItem as Products;
            if (selected != null)
            {
                var win = new ProductEditWindow(selected);
                if (win.ShowDialog() == true)
                {
                    LoadProducts();
                }
            }
        }

        private void OrdersBtn_Click(object sender, RoutedEventArgs e)
        {
            NavigationService.Navigate(new OrdersPage());
        }
    }
}