using Microsoft.Win32;
using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;

namespace ShopProject.Pages
{
    public partial class EditProductPage : Page
    {
        private readonly string currentRole;
        private readonly int? productID;

        private string photoPath;
        private string newPhotoPath;

        public EditProductPage(string role, int? id = null)
        {
            currentRole = role;
            productID = id;

            InitializeComponent();

            LoadComboBoxes();

            if (productID.HasValue)
            {
                TxtTitle.Text = "Редактирование товара";
                LoadProduct();
            }
            else
            {
                TxtTitle.Text = "Добавление товара";

                TxtPrice.Text = "0";
                TxtQuantity.Text = "0";
                TxtDiscount.Text = "0";
            }
        }

        private void LoadComboBoxes()
        {
            try
            {
                using (var db = new ToyShopEntities())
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
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Ошибка загрузки данных: " + ex.Message);
            }
        }

        private void LoadProduct()
        {
            try
            {
                using (var db = new ToyShopEntities())
                {
                    var product = db.Products.Find(productID.Value);

                    if (product == null)
                    {
                        MessageBox.Show("Товар не найден.");
                        return;
                    }

                    TxtArticle.Text = product.Article;
                    TxtProductName.Text = product.ProductName;
                    TxtPrice.Text = product.Price.ToString();
                    TxtQuantity.Text = product.StockQuantity.ToString();
                    TxtDiscount.Text = product.Discount.ToString();
                    TxtDescription.Text = product.Description;

                    ComboCategory.SelectedValue =
                        product.CategoryID;

                    ComboManufacturer.SelectedValue =
                        product.ManufacturerID;

                    ComboSupplier.SelectedValue =
                        product.SupplierID;

                    ComboUnit.SelectedValue =
                        product.UnitID;

                    photoPath = product.Photo;

                    ShowPhoto(photoPath);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Ошибка загрузки товара: " + ex.Message);
            }
        }

        private void ShowPhoto(string path)
        {
            try
            {
                string imagePath;

                if (string.IsNullOrWhiteSpace(path))
                {
                    imagePath =
                        "pack://application:,,,/Icons/picture.png";
                }
                else if (Path.IsPathRooted(path) && File.Exists(path))
                {
                    imagePath = new Uri(path).AbsoluteUri;
                }
                else
                {
                    imagePath =
                        "pack://application:,,,/images/"
                        + Path.GetFileName(path);
                }

                BitmapImage image = new BitmapImage();

                image.BeginInit();
                image.CacheOption = BitmapCacheOption.OnLoad;
                image.UriSource = new Uri(imagePath);
                image.EndInit();

                ImgProduct.Source = image;
            }
            catch
            {
                ImgProduct.Source = new BitmapImage(
                    new Uri(
                        "pack://application:,,,/Icons/picture.png"));
            }
        }

        private void BtnPhoto_Click(
            object sender, RoutedEventArgs e)
        {
            OpenFileDialog dialog = new OpenFileDialog();

            dialog.Filter =
                "Изображения|*.jpg;*.jpeg;*.png;*.bmp";

            if (dialog.ShowDialog() == true)
            {
                try
                {
                    BitmapImage image = new BitmapImage();

                    image.BeginInit();
                    image.CacheOption = BitmapCacheOption.OnLoad;
                    image.UriSource = new Uri(dialog.FileName);
                    image.EndInit();

                    ImgProduct.Source = image;

                    newPhotoPath = dialog.FileName;
                }
                catch
                {
                    MessageBox.Show(
                        "Не удалось открыть изображение.");
                }
            }
        }

        private void BtnCancel_Click(
            object sender, RoutedEventArgs e)
        {
            ReturnToCatalog();
        }

        private void ReturnToCatalog()
        {
            if (NavigationService.CanGoBack)
            {
                NavigationService.GoBack();
            }
            else
            {
                NavigationService.Navigate(
                    new ProductsPage(currentRole));
            }
        }

        private void BtnSave_Click(
            object sender, RoutedEventArgs e)
        {
            bool isAdmin = currentRole == "Администратор";
            bool isManager = currentRole == "Менеджер";

            if (!isAdmin && !isManager)
                return;

            if (!productID.HasValue && !isAdmin)
                return;

            decimal price;
            decimal discount;
            int quantity;

            if (string.IsNullOrWhiteSpace(TxtArticle.Text) ||
                string.IsNullOrWhiteSpace(TxtProductName.Text))
            {
                MessageBox.Show(
                    "Заполните артикул и наименование.");

                return;
            }

            if (ComboCategory.SelectedValue == null ||
                ComboManufacturer.SelectedValue == null ||
                ComboSupplier.SelectedValue == null ||
                ComboUnit.SelectedValue == null)
            {
                MessageBox.Show(
                    "Заполните выпадающие списки.");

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
                MessageBox.Show(
                    "Введите корректное количество.");

                return;
            }

            if (!decimal.TryParse(TxtDiscount.Text, out discount) ||
                discount < 0 || discount > 100)
            {
                MessageBox.Show(
                    "Скидка должна быть от 0 до 100%.");

                return;
            }

            string copiedPhoto = null;

            try
            {
                using (var db = new ToyShopEntities())
                {
                    string article = TxtArticle.Text.Trim();

                    int existingID = productID.GetValueOrDefault();

                    bool exists = db.Products.Any(p =>
                        p.Article == article &&
                        p.ProductID != existingID);

                    if (exists)
                    {
                        MessageBox.Show(
                            "Товар с таким артикулом уже существует.");

                        return;
                    }

                    Products product;

                    if (productID.HasValue)
                    {
                        product = db.Products.Find(productID.Value);

                        if (product == null)
                        {
                            MessageBox.Show("Товар не найден.");
                            return;
                        }
                    }
                    else
                    {
                        product = new Products();

                        db.Products.Add(product);
                    }

                    if (!string.IsNullOrWhiteSpace(newPhotoPath))
                    {
                        string folder = Path.Combine(
                            Environment.GetFolderPath(
                                Environment.SpecialFolder.LocalApplicationData),
                            "ShopProject",
                            "Images");

                        Directory.CreateDirectory(folder);

                        string fileName =
                            Guid.NewGuid().ToString()
                            + Path.GetExtension(newPhotoPath);

                        copiedPhoto = Path.Combine(folder, fileName);

                        File.Copy(newPhotoPath, copiedPhoto);
                    }

                    product.Article = article;

                    product.ProductName =
                        TxtProductName.Text.Trim();

                    product.Description =
                        TxtDescription.Text.Trim();

                    product.Price = price;
                    product.StockQuantity = quantity;
                    product.Discount = discount;

                    product.CategoryID =
                        (int)ComboCategory.SelectedValue;

                    product.ManufacturerID =
                        (int)ComboManufacturer.SelectedValue;

                    product.SupplierID =
                        (int)ComboSupplier.SelectedValue;

                    product.UnitID =
                        (int)ComboUnit.SelectedValue;

                    product.Photo = copiedPhoto ?? photoPath;

                    db.SaveChanges();

                    photoPath = product.Photo;
                }
            }
            catch (Exception ex)
            {
                if (copiedPhoto != null)
                {
                    try
                    {
                        File.Delete(copiedPhoto);
                    }
                    catch
                    {
                        // Не удалось удалить временную копию.
                    }
                }

                MessageBox.Show(
                    "Ошибка сохранения товара: " + ex.Message);

                return;
            }

            MessageBox.Show(
                "Товар успешно сохранён.",
                "Сохранение",
                MessageBoxButton.OK,
                MessageBoxImage.Information);

            ReturnToCatalog();
        }
    }
}