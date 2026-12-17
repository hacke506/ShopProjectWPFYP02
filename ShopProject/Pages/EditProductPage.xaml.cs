using Microsoft.Win32;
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
    public partial class EditProductPage : Page
    {
        private string photoPath;

        public EditProductPage()
        {
            InitializeComponent();
        }

        private void BtnPhoto_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog dialog = new OpenFileDialog();

            dialog.Filter = "Изображения|*.jpg;*.jpeg;*.png;*.bmp";

            if (dialog.ShowDialog() == true)
            {
                photoPath = dialog.FileName;

                ImgProduct.Source = new BitmapImage(
                    new Uri(photoPath));
            }
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            if (NavigationService.CanGoBack)
            {
                NavigationService.GoBack();
            }
        }

        private void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            decimal price;
            int quantity;
            decimal discount;

            if (string.IsNullOrWhiteSpace(TxtArticle.Text) ||
                string.IsNullOrWhiteSpace(TxtProductName.Text))
            {
                MessageBox.Show("Заполните артикул и наименование.");
                return;
            }

            if (ComboCategory.SelectedItem == null ||
                ComboManufacturer.SelectedItem == null ||
                ComboSupplier.SelectedItem == null ||
                ComboUnit.SelectedItem == null)
            {
                MessageBox.Show("Заполните выпадающие списки.");
                return;
            }

            if (!decimal.TryParse(TxtPrice.Text, out price) ||
                price < 0)
            {
                MessageBox.Show("Введите корректную цену.");
                return;
            }

            if (!int.TryParse(TxtQuantity.Text, out quantity) ||
                quantity < 0)
            {
                MessageBox.Show("Введите корректное количество.");
                return;
            }

            if (!decimal.TryParse(TxtDiscount.Text, out discount) ||
                discount < 0 || discount > 100)
            {
                MessageBox.Show("Скидка должна быть от 0 до 100%.");
                return;
            }

            // Сохранение товара в базу данных.
        }
    }
}
