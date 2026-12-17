using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace ShopProject.Pages
{
    public partial class ProductsPage : Page
    {
        private readonly string currentRole;
        private bool isReady;

        public ProductsPage(string role)
        {
            currentRole = role;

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

            FilterPanel.Visibility = canManage
                ? Visibility.Visible
                : Visibility.Collapsed;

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

        private void LoadSuppliers()
        {
            if (!CanManage())
                return;

            try
            {
                using (var db = new ToyShopEntities())
                {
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

                    if (CanManage())
                    {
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

                        if (ComboSort.SelectedIndex == 1)
                        {
                            query = query.OrderBy(p =>
                                p.StockQuantity);
                        }
                        else if (ComboSort.SelectedIndex == 2)
                        {
                            query = query.OrderByDescending(p =>
                                p.StockQuantity);
                        }
                        else
                        {
                            query = query.OrderBy(p =>
                                p.ProductID);
                        }
                    }
                    else
                    {
                        query = query.OrderBy(p => p.ProductID);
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