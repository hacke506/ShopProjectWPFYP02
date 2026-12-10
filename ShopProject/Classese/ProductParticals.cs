using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media;

namespace ShopProject
{
    public partial class Products
    {
        public decimal FinalPrice => Price * (100 - Discount) / 100m;

        public Visibility OldPriceVisibility => Discount > 0 ? Visibility.Visible : Visibility.Collapsed;

        public string DisplayPhoto
        {
            get
            {
                if (!string.IsNullOrWhiteSpace(PhotoPath))
                {
                    // 1. Если это полный путь к новому фото, сохраненному через окно редактирования
                    if (File.Exists(PhotoPath))
                        return Path.GetFullPath(PhotoPath);

                    // 2. Если в БД записано просто имя файла (например, "1.jpg" или "B112T5.jpg") из папки Images
                    string fileName = Path.GetFileName(PhotoPath);
                    return $"pack://application:,,,/Images/{fileName}";
                }

                // 3. Заглушка, если фото в БД не указано (NULL или пусто)
                return "pack://application:,,,/Images/picture.png";
            }
        }

        public Brush RowBackground
        {
            get
            {
                if (StockQuantity == 0) return Brushes.LightGray;
                if (Discount > 15) return (Brush)new BrushConverter().ConvertFromString("#483D8B");
                return Brushes.White;
            }
        }

        public Brush TextForeground => (StockQuantity > 0 && Discount > 15) ? Brushes.White : Brushes.Black;
    }

    public partial class Orders
    {
        public string ArticlesText => OrderItems != null
            ? string.Join(", ", OrderItems.Select(i => $"{i.ProductArticle} ({i.ProductCount} шт.)"))
            : "";
    }
}
