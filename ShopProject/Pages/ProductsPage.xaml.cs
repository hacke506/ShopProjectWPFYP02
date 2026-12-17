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
