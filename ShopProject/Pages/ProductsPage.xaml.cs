using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace ShopProject
{
    public partial class ProductsPage : Page
    {
        private readonly string currentRole;
        private bool isReady;
        private readonly CustomerCart cart;

        public ProductsPage(string role, CustomerCart cart = null)
        {
            currentRole = role;
            this.cart = role == "Клиент" && cart != null && cart.UserID.HasValue ? cart : null;

            InitializeComponent();

            ConfigureInterface();
            LoadFilters();

            isReady = true;

            LoadProducts();
        }

        private void ConfigureInterface()
        {
            bool canManage =
                currentRole == "Администратор" ||
                currentRole == "Менеджер";

            FilterPanel.Visibility = currentRole == "Гость" ? Visibility.Collapsed : Visibility.Visible;
            ClientPanel.Visibility = cart != null ? Visibility.Visible : Visibility.Collapsed;
            UpdateCartInfo();

            bool isAdmin = currentRole == "Администратор";
            ManagePanel.Visibility = canManage ? Visibility.Visible : Visibility.Collapsed;
            BtnAdd.Visibility = isAdmin ? Visibility.Visible : Visibility.Collapsed;
            BtnDelete.Visibility = isAdmin ? Visibility.Visible : Visibility.Collapsed;
        }

        private void UpdateCartInfo()
        {
            if (cart != null)
                TxtCartInfo.Text = "В корзине: " + cart.Lines.Sum(i => (long)i.Quantity);
        }

        private void BtnAddToCart_Click(object sender, RoutedEventArgs e)
        {
            if (cart == null) return;

            int id = GetSelectedProductID();
            if (id == 0) return;

            int quantity;
            if (!int.TryParse(TxtCartQuantity.Text, out quantity) || quantity <= 0)
            {
                MessageBox.Show("Введите положительное количество.");
                return;
            }

            try
            {
                using (var db = new BuildShopDBEntities())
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
                        line = new CartLine { ProductID = id, Article = p.Article, ProductName = p.ProductName };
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

        private void BtnOpenCart_Click(object sender, RoutedEventArgs e)
        {
            if (cart != null)
                NavigationService.Navigate(new CartPage(cart));
        }

        private void LoadFilters()
        {
            try
            {
                using (var db = new BuildShopDBEntities())
                {
                    var categories = db.Categories
                        .OrderBy(c => c.CategoryName)
                        .ToList();

                    categories.Insert(0, new Categories
                    {
                        CategoryID = 0,
                        CategoryName = "Все категории"
                    });

                    ComboCategory.ItemsSource = categories;
                    ComboCategory.DisplayMemberPath = "CategoryName";
                    ComboCategory.SelectedValuePath = "CategoryID";
                    ComboCategory.SelectedIndex = 0;

                    var suppliers = db.Suppliers
                        .OrderBy(s => s.SupplierName)
                        .ToList();

                    suppliers.Insert(0, new Suppliers
                    {
                        SupplierID = 0,
                        SupplierName = "Все поставщики"
                    });

                    ComboSupplier.ItemsSource = suppliers;
                    ComboSupplier.DisplayMemberPath = "SupplierName";
                    ComboSupplier.SelectedValuePath = "SupplierID";
                    ComboSupplier.SelectedIndex = 0;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Ошибка загрузки фильтров: " + ex.Message);
            }
        }

        private void LoadProducts()
        {
            try
            {
                using (var db = new BuildShopDBEntities())
                {
                    var query = db.Products.AsQueryable();

                    string search = TxtSearch.Text.Trim();

                    if (!string.IsNullOrWhiteSpace(search))
                    {
                        query = query.Where(p =>
                            p.ProductName.Contains(search) ||
                            p.Article.Contains(search) ||
                            p.Description.Contains(search) ||
                            p.Categories.CategoryName.Contains(search) ||
                            p.Manufacturers.ManufacturerName.Contains(search) ||
                            p.Suppliers.SupplierName.Contains(search));
                    }

                    if (ComboCategory.SelectedValue is int)
                    {
                        int categoryID =
                            (int)ComboCategory.SelectedValue;

                        if (categoryID != 0)
                        {
                            query = query.Where(p =>
                                p.CategoryID == categoryID);
                        }
                    }

                    if (ComboSupplier.SelectedValue is int)
                    {
                        int supplierID =
                            (int)ComboSupplier.SelectedValue;

                        if (supplierID != 0)
                        {
                            query = query.Where(p =>
                                p.SupplierID == supplierID);
                        }
                    }

                    switch (ComboSort.SelectedIndex)
                    {
                        case 1:
                            query = query.OrderBy(p => p.Price * (1m - p.Discount / 100m));
                            break;

                        case 2:
                            query = query.OrderByDescending(p => p.Price * (1m - p.Discount / 100m));
                            break;

                        case 3:
                            query = query.OrderBy(p => p.StockQuantity);
                            break;

                        case 4:
                            query = query.OrderByDescending(
                                p => p.StockQuantity);
                            break;

                        default:
                            query = query.OrderBy(p => p.ProductID);
                            break;
                    }

                    var products = query.Select(p => new
                    {
                        p.ProductID,
                        p.Article,
                        p.ProductName,
                        p.Description,
                        p.Price,
                        p.Discount,
                        p.StockQuantity,
                        p.Photo,

                        CategoryName = p.Categories.CategoryName,
                        ManufacturerName = p.Manufacturers.ManufacturerName,
                        SupplierName = p.Suppliers.SupplierName,
                        UnitName = p.Units.UnitName
                    })
                    .ToList()
                    .Select(p => new
                    {
                        p.ProductID,
                        p.Article,
                        p.ProductName,
                        p.Description,
                        p.Price,
                        p.Discount,
                        p.StockQuantity,

                        Photo = ProductPhotos.LoadForProduct(p.Photo, p.Article),
                        HasDiscount = p.Discount > 0m,
                        HasLargeDiscount = p.Discount > 15m,
                        FinalPrice = p.Price * (1m - p.Discount / 100m),

                        p.CategoryName,
                        p.ManufacturerName,
                        p.SupplierName,
                        p.UnitName
                    })
                    .ToList();

                    ListProducts.ItemsSource = products;

                    TxtProductCount.Text =
                        "Количество товаров: " + products.Count;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Ошибка загрузки товаров: " + ex.Message);
            }
        }

        private int GetSelectedProductID()
        {
            if (!(ListProducts.SelectedValue is int))
            {
                MessageBox.Show("Выберите товар.");
                return 0;
            }

            return (int)ListProducts.SelectedValue;
        }

        private void BtnAdd_Click(object sender, RoutedEventArgs e)
        {
            if (currentRole == "Администратор")
                NavigationService.Navigate(new EditProductPage(currentRole));
        }

        private void ListProducts_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (ListProducts.SelectedItem != null)
                BtnEdit_Click(sender, e);
        }

        private void BtnEdit_Click(object sender, RoutedEventArgs e)
        {
            if (currentRole != "Администратор" && currentRole != "Менеджер")
                return;

            int id = GetSelectedProductID();
            if (id != 0)
                NavigationService.Navigate(new EditProductPage(currentRole, id));
        }

        private void BtnDelete_Click(object sender, RoutedEventArgs e)
        {
            if (currentRole != "Администратор")
                return;

            int id = GetSelectedProductID();
            if (id == 0 || MessageBox.Show("Удалить выбранный товар?", "Удаление",
                MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
                return;

            try
            {
                using (var db = new BuildShopDBEntities())
                {
                    var product = db.Products.Find(id);
                    if (product == null)
                    {
                        LoadProducts();
                        return;
                    }

                    if (db.OrderItems.Any(i => i.ProductID == id))
                    {
                        MessageBox.Show("Товар входит в заказ. Удаление невозможно.");
                        return;
                    }

                    db.Products.Remove(product);
                    db.SaveChanges();
                }
                LoadProducts();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка удаления товара: " + ex.Message);
            }
        }

        private void TxtSearch_TextChanged(
            object sender, TextChangedEventArgs e)
        {
            if (isReady)
                LoadProducts();
        }

        private void Filter_Changed(
            object sender, SelectionChangedEventArgs e)
        {
            if (isReady)
                LoadProducts();
        }

        private void BtnReset_Click(
            object sender, RoutedEventArgs e)
        {
            isReady = false;

            TxtSearch.Clear();
            ComboCategory.SelectedIndex = 0;
            ComboSupplier.SelectedIndex = 0;
            ComboSort.SelectedIndex = 0;

            isReady = true;

            LoadProducts();
        }
    }
}