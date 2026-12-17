using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using ShopProject.Windows;

namespace ShopProject.Pages
{
    public partial class ProductsPage : Page
    {
        private readonly string currentRole;
        private bool isReady;
        private readonly CustomerCart cart;

        public ProductsPage(string role, CustomerCart cart = null)
        {
            currentRole = role;
            this.cart = role != "Гость" && cart != null && cart.UserID.HasValue ? cart : null;

            InitializeComponent();

            ConfigureInterface();
            LoadSuppliers();

            isReady = true;

            Loaded += ProductsPage_Loaded;
        }

        private void ProductsPage_Loaded(
            object sender, RoutedEventArgs e)
        {
            LoadProducts();
        }

        private bool CanManage()
        {
            return currentRole == "Администратор" ||
                   currentRole == "Менеджер";
        }

        private void ConfigureInterface()
        {
            bool isAdmin = currentRole == "Администратор";
            bool canManage = CanManage();

            FilterPanel.Visibility = currentRole == "Гость" ? Visibility.Collapsed : Visibility.Visible;
            ClientPanel.Visibility = cart != null ? Visibility.Visible : Visibility.Collapsed;
            UpdateCartInfo();

            BtnAddProduct.Visibility = isAdmin
                ? Visibility.Visible
                : Visibility.Collapsed;

            BtnEditProduct.Visibility = canManage
                ? Visibility.Visible
                : Visibility.Collapsed;

            BtnDeleteProduct.Visibility = isAdmin
                ? Visibility.Visible
                : Visibility.Collapsed;
        }

        private void UpdateCartInfo()
        {
            if (cart != null)
                TxtCartInfo.Text = "В корзине: " + cart.Lines.Sum(i => (long)i.Quantity);
        }

        private void BtnAddToCart_Click(object sender, RoutedEventArgs e)
        {
            if (cart == null) return;
            if (!(ListProducts.SelectedValue is int))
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

            int id = (int)ListProducts.SelectedValue;
            try
            {
                using (var db = new ToyShopEntities())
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

        private void BtnCart_Click(object sender, RoutedEventArgs e)
        {
            if (cart == null) return;
            var window = new CartWindow(cart) { Owner = Window.GetWindow(this) };
            window.ShowDialog();
            UpdateCartInfo();
            LoadProducts();
        }

        private void LoadSuppliers()
        {
            try
            {
                using (var db = new ToyShopEntities())
                {
                    var categories = db.Categories.OrderBy(c => c.CategoryName).ToList();
                    categories.Insert(0, new Categories { CategoryID = 0, CategoryName = "Все категории" });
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
                    "Ошибка загрузки поставщиков: " + ex.Message);
            }
        }

        private void LoadProducts()
        {
            try
            {
                using (var db = new ToyShopEntities())
                {
                    var query = db.Products.AsQueryable();

                    string search = TxtSearch.Text.Trim();
                    if (!string.IsNullOrWhiteSpace(search))
                        query = query.Where(p => p.ProductName.Contains(search) ||
                            p.Article.Contains(search) || p.Description.Contains(search) ||
                            p.Categories.CategoryName.Contains(search) ||
                            p.Manufacturers.ManufacturerName.Contains(search) ||
                            p.Suppliers.SupplierName.Contains(search));

                    if (ComboCategory.SelectedValue is int && (int)ComboCategory.SelectedValue != 0)
                    {
                        int categoryID = (int)ComboCategory.SelectedValue;
                        query = query.Where(p => p.CategoryID == categoryID);
                    }

                    if (ComboSupplier.SelectedValue is int && (int)ComboSupplier.SelectedValue != 0)
                    {
                        int supplierID = (int)ComboSupplier.SelectedValue;
                        query = query.Where(p => p.SupplierID == supplierID);
                    }

                    switch (ComboSort.SelectedIndex)
                    {
                        case 1: query = query.OrderBy(p => p.StockQuantity); break;
                        case 2: query = query.OrderByDescending(p => p.StockQuantity); break;
                        case 3: query = query.OrderBy(p => p.Price * (1m - p.Discount / 100m)); break;
                        case 4: query = query.OrderByDescending(p => p.Price * (1m - p.Discount / 100m)); break;
                        case 5: query = query.OrderBy(p => p.Discount); break;
                        case 6: query = query.OrderByDescending(p => p.Discount); break;
                        default: query = query.OrderBy(p => p.ProductID); break;
                    }

                    ListProducts.ItemsSource = query
                        .Select(p => new
                        {
                            p.ProductID,
                            p.Article,
                            p.ProductName,
                            p.Description,
                            p.Price,
                            p.Discount,
                            p.StockQuantity,
                            p.Photo,

                            CategoryName =
                                p.Categories.CategoryName,

                            ManufacturerName =
                                p.Manufacturers.ManufacturerName,

                            SupplierName =
                                p.Suppliers.SupplierName,

                            UnitName =
                                p.Units.UnitName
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

                            Photo = GetPhoto(p.Photo),

                            p.CategoryName,
                            p.ManufacturerName,
                            p.SupplierName,
                            p.UnitName
                        })
                        .ToList();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Ошибка загрузки товаров: " + ex.Message);
            }
        }

        private string GetPhoto(string photo)
        {
            if (string.IsNullOrWhiteSpace(photo))
            {
                return "pack://application:,,,/Icons/picture.png";
            }

            if (Path.IsPathRooted(photo) && File.Exists(photo))
            {
                return new Uri(photo).AbsoluteUri;
            }

            string path = "pack://application:,,,/images/"
                          + Path.GetFileName(photo);

            try
            {
                var resource = Application.GetResourceStream(
                    new Uri(path));

                if (resource != null)
                {
                    resource.Stream.Dispose();
                    return path;
                }
            }
            catch
            {
                // Если фотография отсутствует.
            }

            return "pack://application:,,,/Icons/picture.png";
        }

        private void TxtSearch_TextChanged(
            object sender, TextChangedEventArgs e)
        {
            if (isReady)
                LoadProducts();
        }

        private void ComboSupplier_SelectionChanged(
            object sender, SelectionChangedEventArgs e)
        {
            if (isReady)
                LoadProducts();
        }

        private void ComboSort_SelectionChanged(
            object sender, SelectionChangedEventArgs e)
        {
            if (isReady)
                LoadProducts();
        }

        private void BtnAddProduct_Click(
            object sender, RoutedEventArgs e)
        {
            if (currentRole != "Администратор")
                return;

            NavigationService.Navigate(
                new EditProductPage(currentRole));
        }

        private void BtnEditProduct_Click(
            object sender, RoutedEventArgs e)
        {
            EditSelectedProduct();
        }

        private void ListProducts_MouseDoubleClick(
            object sender, MouseButtonEventArgs e)
        {
            if (CanManage() && ListProducts.SelectedItem != null)
            {
                EditSelectedProduct();
            }
        }

        private void EditSelectedProduct()
        {
            if (!CanManage())
                return;

            if (ListProducts.SelectedValue == null)
            {
                MessageBox.Show("Выберите товар.");
                return;
            }

            int productID = (int)ListProducts.SelectedValue;

            NavigationService.Navigate(
                new EditProductPage(currentRole, productID));
        }

        private void BtnDeleteProduct_Click(
            object sender, RoutedEventArgs e)
        {
            if (currentRole != "Администратор")
                return;

            if (ListProducts.SelectedValue == null)
            {
                MessageBox.Show("Выберите товар.");
                return;
            }

            int productID = (int)ListProducts.SelectedValue;

            MessageBoxResult result = MessageBox.Show(
                "Вы действительно хотите удалить товар?",
                "Удаление товара",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result != MessageBoxResult.Yes)
                return;

            try
            {
                using (var db = new ToyShopEntities())
                {
                    var product = db.Products.Find(productID);

                    if (product == null)
                        return;

                    if (product.OrderItems.Any())
                    {
                        MessageBox.Show(
                            "Нельзя удалить товар, который находится в заказах.");

                        return;
                    }

                    db.Products.Remove(product);
                    db.SaveChanges();
                }

                LoadProducts();

                MessageBox.Show("Товар удалён.");
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Ошибка удаления товара: " + ex.Message);
            }
        }
    }
}