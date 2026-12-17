using Microsoft.Win32;
using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;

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
                selectedPhoto = dialog.FileName;

                ShowPhoto(selectedPhoto);
            }
        }

        private void ShowPhoto(string path)
        {
            ProductImage.Source = null;

            if (string.IsNullOrWhiteSpace(path))
                return;

            try
            {
                if (!Path.IsPathRooted(path))
                {
                    path = Path.Combine(
                        AppDomain.CurrentDomain.BaseDirectory,
                        "Images",
                        Path.GetFileName(path));
                }

                if (!File.Exists(path))
                    return;

                BitmapImage image = new BitmapImage();

                image.BeginInit();
                image.CacheOption = BitmapCacheOption.OnLoad;
                image.UriSource = new Uri(path);
                image.EndInit();

                ProductImage.Source = image;
            }
            catch
            {
                ProductImage.Source = null;
            }
        }

        private void BtnRemovePhoto_Click(
            object sender, RoutedEventArgs e)
        {
            photo = null;
            selectedPhoto = null;
            ProductImage.Source = null;
        }

        private string SavePhoto()
        {
            if (string.IsNullOrWhiteSpace(selectedPhoto))
                return photo;

            string folder = Path.Combine(
                AppDomain.CurrentDomain.BaseDirectory,
                "Images");

            Directory.CreateDirectory(folder);

            string fileName = Guid.NewGuid().ToString()
                + Path.GetExtension(selectedPhoto);

            string destination = Path.Combine(folder, fileName);

            File.Copy(selectedPhoto, destination);

            return fileName;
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
            int discount;
            int quantity;

            if (!decimal.TryParse(TxtPrice.Text, out price) ||
                price <= 0)
            {
                MessageBox.Show("Введите корректную стоимость.");
                return;
            }

            if (!int.TryParse(TxtDiscount.Text, out discount) ||
                discount < 0 || discount > 100)
            {
                MessageBox.Show("Скидка должна быть от 0 до 100.");
                return;
            }

            if (!int.TryParse(TxtQuantity.Text, out quantity) ||
                quantity < 0)
            {
                MessageBox.Show("Введите корректное количество.");
                return;
            }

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

                    product.Photo = SavePhoto();

                    db.SaveChanges();

                    MessageBox.Show("Товар успешно сохранён.");

                    NavigationService.Navigate(
                        new ProductsPage(currentRole));
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка сохранения: " + ex.Message);
            }
        }

        private void BtnBack_Click(
            object sender, RoutedEventArgs e)
        {
            NavigationService.Navigate(
                new ProductsPage(currentRole));
        }
    }
};