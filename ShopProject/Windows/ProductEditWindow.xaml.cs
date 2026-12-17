using System;
using System.Drawing;
using System.Globalization;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

namespace ShopProject.Windows
{
    public partial class ProductEditWindow : Window
    {
        private readonly Products _editingProduct;
        private string _newPhotoSourcePath;

        public ProductEditWindow(Products product)
        {
            InitializeComponent();
            _editingProduct = product;
            LoadLists();

            if (_editingProduct == null)
            {
                this.Title = "Добавление товара";
                ProductImage.Source = new BitmapImage(new Uri("pack://application:,,,/Images/picture.png"));
            }
            else
            {
                this.Title = "Редактирование товара";
                ArticleBox.IsReadOnly = true; // ID при редактировании только для чтения
                ArticleBox.Background = System.Windows.Media.Brushes.WhiteSmoke;
                FillFields();
            }
        }

        private void LoadLists()
        {
            using (var db = new BicycleShopDBEntities1())
            {
                CategoryBox.ItemsSource = db.Categories.ToList();
                ManufacturerBox.ItemsSource = db.Manufacturers.ToList();
                SupplierBox.ItemsSource = db.Suppliers.ToList();
                UnitBox.ItemsSource = db.Units.ToList();
            }
        }

        private void FillFields()
        {
            ArticleBox.Text = _editingProduct.ProductArticle;
            NameBox.Text = _editingProduct.ProductName;
            CategoryBox.SelectedValue = _editingProduct.CategoryID;
            ManufacturerBox.SelectedValue = _editingProduct.ManufacturerID;
            SupplierBox.SelectedValue = _editingProduct.SupplierID;
            UnitBox.SelectedValue = _editingProduct.UnitID;
            PriceBox.Text = _editingProduct.Price.ToString("0.##");
            StockBox.Text = _editingProduct.StockQuantity.ToString();
            DiscountBox.Text = _editingProduct.Discount.ToString();
            DescriptionBox.Text = _editingProduct.Description;

            if (!string.IsNullOrEmpty(_editingProduct.PhotoPath) && File.Exists(_editingProduct.PhotoPath))
                ProductImage.Source = new BitmapImage(new Uri(Path.GetFullPath(_editingProduct.PhotoPath)));
            else
                ProductImage.Source = new BitmapImage(new Uri("pack://application:,,,/Images/picture.png"));
        }

        // Выбор и предпросмотр фото
        private void SelectPhotoBtn_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog dlg = new OpenFileDialog { Filter = "Изображения (*.png;*.jpg;*.jpeg)|*.png;*.jpg;*.jpeg" };
            if (dlg.ShowDialog() == true)
            {
                _newPhotoSourcePath = dlg.FileName;
                ProductImage.Source = new BitmapImage(new Uri(_newPhotoSourcePath));
            }
        }

        // Сохранение с валидацией и изменением размера фото до 300x200
        private void SaveBtn_Click(object sender, RoutedEventArgs e)
        {
            if (MainWindow.CurrentUser?.RoleID != 1)
            {
                MessageBox.Show("Редактирование доступно администратору.");
                return;
            }

            if (string.IsNullOrWhiteSpace(ArticleBox.Text) || string.IsNullOrWhiteSpace(NameBox.Text) ||
                CategoryBox.SelectedValue == null || ManufacturerBox.SelectedValue == null ||
                SupplierBox.SelectedValue == null || UnitBox.SelectedValue == null)
            {
                MessageBox.Show("Заполните все обязательные поля и выпадающие списки!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!decimal.TryParse(PriceBox.Text.Trim().Replace(',', '.'),
                NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign,
                CultureInfo.InvariantCulture, out decimal price) || price < 0)
            {
                MessageBox.Show("Цена должна быть числом не меньше 0!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!int.TryParse(StockBox.Text, out int stock) || stock < 0)
            {
                MessageBox.Show("Количество на складе должно быть целым числом не меньше 0!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!int.TryParse(DiscountBox.Text, out int discount) || discount < 0 || discount > 100)
            {
                MessageBox.Show("Скидка должна быть от 0 до 100%!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                using (var db = new BicycleShopDBEntities1())
                {
                    Products item;
                    if (_editingProduct == null)
                    {
                        string art = ArticleBox.Text.Trim();
                        if (db.Products.Any(p => p.ProductArticle == art))
                        {
                            MessageBox.Show("Товар с таким артикулом уже существует!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                            return;
                        }
                        item = new Products { ProductArticle = art };
                        db.Products.Add(item);
                    }
                    else
                    {
                        item = db.Products.Find(_editingProduct.ProductArticle);
                        if (item == null)
                        {
                            MessageBox.Show("Товар больше не существует.");
                            return;
                        }
                    }

                    item.ProductName = NameBox.Text.Trim();
                    item.CategoryID = (int)CategoryBox.SelectedValue;
                    item.ManufacturerID = (int)ManufacturerBox.SelectedValue;
                    item.SupplierID = (int)SupplierBox.SelectedValue;
                    item.UnitID = (int)UnitBox.SelectedValue;
                    item.Price = price;
                    item.StockQuantity = stock;
                    item.Discount = discount;
                    item.Description = DescriptionBox.Text.Trim();

                    // Если выбрано новое фото — сжимаем до 300x200 и удаляем старое
                    if (!string.IsNullOrEmpty(_newPhotoSourcePath))
                    {
                        string folder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ProductPhotos");
                        Directory.CreateDirectory(folder);

                        if (!string.IsNullOrEmpty(item.PhotoPath) && File.Exists(item.PhotoPath))
                        {
                            File.Delete(item.PhotoPath);
                        }

                        string destPath = Path.Combine(folder, $"{item.ProductArticle}_{Guid.NewGuid().ToString().Substring(0, 6)}.jpg");
                        SaveResizedImage(_newPhotoSourcePath, destPath, 300, 200);
                        item.PhotoPath = destPath;
                    }

                    db.SaveChanges();
                }

                this.DialogResult = true;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка сохранения:\n{ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // Изменение размера картинки до 300x200 пикселей (требуется ссылка на System.Drawing)
        private void SaveResizedImage(string sourcePath, string destPath, int width, int height)
        {
            using (var src = Image.FromFile(sourcePath))
            using (var bmp = new Bitmap(width, height))
            using (var g = Graphics.FromImage(bmp))
            {
                g.DrawImage(src, 0, 0, width, height);
                bmp.Save(destPath, ImageFormat.Jpeg);
            }
        }

        private void CancelBtn_Click(object sender, RoutedEventArgs e) => this.DialogResult = false;
    }
}
