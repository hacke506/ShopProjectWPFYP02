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
using System.Linq;
using System.Data.Entity;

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

        private void LoadProducts()
        {
            try
            {
                using (var db = new ToyShopEntities())
                {
                    ListProducts.ItemsSource = db.Products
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

                            CategoryName = p.Categories.CategoryName,
                            ManufacturerName = p.Manufacturers.ManufacturerName,
                            SupplierName = p.Suppliers.SupplierName,
                            UnitName = p.Units.UnitName


                        })
                        .ToList();



                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка загрузки товаров: " + ex.Message);
            }
        }
    }
}
