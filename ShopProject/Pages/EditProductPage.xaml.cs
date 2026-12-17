using Microsoft.Win32;
using System;
using System.Linq;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;

namespace ShopProject
{
    public partial class EditProductPage : Page
    {
        private readonly int productID;
        private readonly string currentRole;

        private string photo;
        private string selectedPhoto;

        public EditProductPage(string role, int id = 0)
        {
            InitializeComponent();

            currentRole = role;
            productID = id;

            if (role != "Администратор" && (role != "Менеджер" || id == 0))
            {
                IsEnabled = false;
                MessageBox.Show("Недостаточно прав.");
                return;
            }

            try
            {
                LoadComboBoxes();
                if (productID != 0)
                {
                    TxtTitle.Text = "Редактирование товара";
                    LoadProduct();
                }
                else
                {
                    TxtTitle.Text = "Добавление товара";
                    TxtDiscount.Text = "0";
                    TxtQuantity.Text = "0";
                }
            }
            catch (Exception ex)
            {
                IsEnabled = false;
                MessageBox.Show("Ошибка загрузки товара: " + ex.Message);
            }
        }

        private void LoadComboBoxes()
        {
            using (var db = new BuildShopDBEntities())
            {
                ComboCategory.ItemsSource =
                    db.Categories.ToList();

                ComboCategory.DisplayMemberPath = "CategoryName";
                ComboCategory.SelectedValuePath = "CategoryID";

                ComboManufacturer.ItemsSource =
                    db.Manufacturers.ToList();

                ComboManufacturer.DisplayMemberPath =
                    "ManufacturerName";

                ComboManufacturer.SelectedValuePath =
                    "ManufacturerID";

                ComboSupplier.ItemsSource =
                    db.Suppliers.ToList();

                ComboSupplier.DisplayMemberPath = "SupplierName";
                ComboSupplier.SelectedValuePath = "SupplierID";

                ComboUnit.ItemsSource =
                    db.Units.ToList();

                ComboUnit.DisplayMemberPath = "UnitName";
                ComboUnit.SelectedValuePath = "UnitID";
            }
        }

        private void LoadProduct()
        {
            using (var db = new BuildShopDBEntities())
            {
                var product = db.Products.Find(productID);

                if (product == null)
                {
                    MessageBox.Show("Товар не найден.");
                    IsEnabled = false;
                    return;
                }

                TxtArticle.Text = product.Article;
                TxtProductName.Text = product.ProductName;
                TxtDescription.Text = product.Description;

                TxtPrice.Text = product.Price.ToString();
                TxtDiscount.Text = product.Discount.ToString();
                TxtQuantity.Text = product.StockQuantity.ToString();

                ComboCategory.SelectedValue = product.CategoryID;
                ComboManufacturer.SelectedValue =
                    product.ManufacturerID;

                ComboSupplier.SelectedValue = product.SupplierID;
                ComboUnit.SelectedValue = product.UnitID;

                photo = product.Photo;

                ShowPhoto(photo);
            }
        }

        private void BtnPhoto_Click(
            object sender, RoutedEventArgs e)
        {
            OpenFileDialog dialog = new OpenFileDialog();

            dialog.Title = "Выбор фотографии товара";
            dialog.Filter =
                "Изображения|*.jpg;*.jpeg;*.png;*.bmp";

            if (dialog.ShowDialog() == true)
            {
                var image = ProductPhotos.Load(dialog.FileName);
                if (image == null)
                {
                    MessageBox.Show("Не удалось открыть выбранное изображение.");
                    return;
                }
                selectedPhoto = dialog.FileName;
                ProductImage.Source = image;
            }
        }

        private void ShowPhoto(string path)
        {
            ProductImage.Source = ProductPhotos.LoadForProduct(path, TxtArticle.Text);
        }

        private void BtnRemovePhoto_Click(
            object sender, RoutedEventArgs e)
        {
            photo = null;
            selectedPhoto = null;
            ProductImage.Source = null;
        }

        private void BtnSave_Click(
            object sender, RoutedEventArgs e)
        {
            if (currentRole != "Администратор" &&
                currentRole != "Менеджер")
            {
                MessageBox.Show("Недостаточно прав.");
                return;
            }

            if (productID == 0 &&
                currentRole != "Администратор")
            {
                MessageBox.Show("Добавление товара запрещено.");
                return;
            }

            if (string.IsNullOrWhiteSpace(TxtArticle.Text) ||
                string.IsNullOrWhiteSpace(TxtProductName.Text))
            {
                MessageBox.Show("Заполните артикул и наименование.");
                return;
            }

            if (ComboCategory.SelectedValue == null ||
                ComboManufacturer.SelectedValue == null ||
                ComboSupplier.SelectedValue == null ||
                ComboUnit.SelectedValue == null)
            {
                MessageBox.Show("Заполните все выпадающие списки.");
                return;
            }

            decimal price;
            decimal discount;
            int quantity;

            if (!TryParseDecimal(TxtPrice.Text, out price) ||
                price < 0 || price > 9999999999.99m || decimal.Round(price, 2) != price)
            {
                MessageBox.Show("Введите корректную цену, не более двух знаков после запятой.");
                return;
            }

            if (!TryParseDecimal(TxtDiscount.Text, out discount) ||
                discount < 0 || discount > 100 || decimal.Round(discount, 2) != discount)
            {
                MessageBox.Show("Скидка должна быть от 0 до 100, не более двух знаков после запятой.");
                return;
            }

            if (!int.TryParse(TxtQuantity.Text, out quantity) ||
                quantity < 0)
            {
                MessageBox.Show("Введите корректное количество.");
                return;
            }

            if (TxtArticle.Text.Trim().Length > 30 || TxtProductName.Text.Trim().Length > 200 ||
                TxtDescription.Text.Trim().Length > 1000)
            {
                MessageBox.Show("Слишком длинный артикул, название или описание.");
                return;
            }

            string newPhoto = null;
            bool saved = false;
            try
            {
                using (var db = new BuildShopDBEntities())
                {
                    string article = TxtArticle.Text.Trim();

                    bool exists = db.Products.Any(p =>
                        p.Article == article &&
                        p.ProductID != productID);

                    if (exists)
                    {
                        MessageBox.Show(
                            "Товар с таким артикулом уже существует.");

                        return;
                    }

                    Products product;

                    if (productID == 0)
                    {
                        product = new Products();
                        db.Products.Add(product);
                    }
                    else
                    {
                        product = db.Products.Find(productID);

                        if (product == null)
                        {
                            MessageBox.Show("Товар не найден.");
                            return;
                        }
                    }

                    product.Article = article;
                    product.ProductName = TxtProductName.Text.Trim();
                    product.Description = TxtDescription.Text.Trim();

                    product.Price = price;
                    product.Discount = discount;
                    product.StockQuantity = quantity;

                    product.CategoryID =
                        (int)ComboCategory.SelectedValue;

                    product.ManufacturerID =
                        (int)ComboManufacturer.SelectedValue;

                    product.SupplierID =
                        (int)ComboSupplier.SelectedValue;

                    product.UnitID =
                        (int)ComboUnit.SelectedValue;

                    if (!string.IsNullOrEmpty(selectedPhoto))
                        newPhoto = ProductPhotos.Save(selectedPhoto);
                    product.Photo = newPhoto ?? photo;

                    db.SaveChanges();
                    saved = true;

                    MessageBox.Show("Товар успешно сохранён.");

                    NavigationService.Navigate(
                        new ProductsPage(currentRole));
                }
            }
            catch (Exception ex)
            {
                if (!saved) ProductPhotos.RemoveNewFile(newPhoto);
                MessageBox.Show("Ошибка сохранения: " + ex.Message);
            }
        }

        private static bool TryParseDecimal(string text, out decimal value)
        {
            return decimal.TryParse(text.Trim().Replace(',', '.'),
                NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign,
                CultureInfo.InvariantCulture, out value);
        }

        private void BtnBack_Click(
            object sender, RoutedEventArgs e)
        {
            NavigationService.Navigate(
                new ProductsPage(currentRole));
        }
    }
}
