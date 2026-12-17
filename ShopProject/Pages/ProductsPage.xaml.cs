using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace ShopProject.Pages
{
    /// <summary>
    /// Логика взаимодействия для ProductsPage.xaml
    /// </summary>
    public partial class ProductsPage : Page
    {
        private readonly string currentRole;

        public ProductsPage(string role)
        {
            InitializeComponent();

            currentRole = role;

            ConfigureInterface();
            LoadProducts();
        }

        private void LoadProducts()
        {
            try
            {
                using (var db = new ToyShopEntities())
                {
                    var rows = db.Products.Select(p => new
                    {
                        p.ProductID, p.Article, p.ProductName, p.Description,
                        p.Price, p.Discount, p.StockQuantity, p.Photo,
                        CategoryName = p.Categories.CategoryName,
                        ManufacturerName = p.Manufacturers.ManufacturerName,
                        SupplierName = p.Suppliers.SupplierName,
                        UnitName = p.Units.UnitName
                    }).ToList();
                    ListProducts.ItemsSource = rows.Select(p => new
                    {
                        p.ProductID, p.Article, p.ProductName, p.Description,
                        p.Price, p.Discount, p.StockQuantity,
                        p.CategoryName, p.ManufacturerName, p.SupplierName, p.UnitName,
                        DisplayPhoto = ResolvePhoto(p.Photo)
                    }).ToList();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка загрузки товаров: " + ex.Message);
            }
        }

        private string ResolvePhoto(string photo)
        {
            if (!string.IsNullOrWhiteSpace(photo))
            {
                string fileName = System.IO.Path.GetFileName(photo.Trim());
                string extension = System.IO.Path.GetExtension(fileName);

                if (string.Equals(extension, ".jpg", StringComparison.OrdinalIgnoreCase))
                    fileName = System.IO.Path.GetFileNameWithoutExtension(fileName) + ".JPG";

                string resourcePath = "pack://application:,,,/Images/" + Uri.EscapeDataString(fileName);
                try
                {
                    var resource = Application.GetResourceStream(new Uri(resourcePath, UriKind.Absolute));
                    if (resource != null)
                    {
                        resource.Stream.Dispose();
                        return resourcePath;
                    }
                }
                catch (System.IO.IOException)
                {
                    // Если фотография не найдена, используем заглушку.
                }
            }

            return "pack://application:,,,/Icons/picture.png";
        }

        private void ConfigureInterface()
        {
            if (currentRole == "Менеджер")
            {
                FilterPanel.Visibility = Visibility.Visible;
                BtnOrders.Visibility = Visibility.Visible;
            }

            if (currentRole == "Администратор")
            {
                FilterPanel.Visibility = Visibility.Visible;
                BtnOrders.Visibility = Visibility.Visible;
                BtnAddProduct.Visibility = Visibility.Visible;
            }
        }
    }
}
