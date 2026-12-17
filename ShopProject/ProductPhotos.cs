using System;
using System.IO;
using System.Windows;
using System.Windows.Media.Imaging;

namespace ShopProject
{
    internal static class ProductPhotos
    {
        private static string Folder
        {
            get
            {
                return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "StroyMarket", "Images");
            }
        }

        public static BitmapImage Load(string photo)
        {
            if (string.IsNullOrWhiteSpace(photo))
                return null;

            try
            {
                string name = Path.GetFileName(photo);
                string root = AppDomain.CurrentDomain.BaseDirectory;
                string[] paths = { Path.Combine(Folder, name), Path.Combine(root, "Images", name),
                    Path.Combine(root, "Image", name) };

                if (Path.IsPathRooted(photo) && File.Exists(photo))
                    return ReadFile(photo);

                foreach (string path in paths)
                    if (File.Exists(path))
                        return ReadFile(path);

                foreach (string directory in new[] { "Images", "Image" })
                {
                    try
                    {
                        var resource = Application.GetResourceStream(new Uri(
                            "pack://application:,,,/" + directory + "/" + Uri.EscapeDataString(name)));
                        if (resource != null)
                            using (var stream = resource.Stream)
                                return ReadImage(stream);
                    }
                    catch (IOException) { }
                }
            }
            catch (Exception)
            {
                // Missing or damaged files must not prevent the catalog from opening.
            }

            return null;
        }

        private static BitmapImage ReadFile(string path)
        {
            using (var stream = File.OpenRead(path))
                return ReadImage(stream);
        }

        private static BitmapImage ReadImage(Stream stream)
        {
            var image = new BitmapImage();
            image.BeginInit();
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.DecodePixelWidth = 640;
            image.StreamSource = stream;
            image.EndInit();
            image.Freeze();
            return image;
        }

        public static string Save(string source)
        {
            if (Load(source) == null)
                throw new InvalidDataException("Выбранный файл не является изображением.");

            Directory.CreateDirectory(Folder);
            string name = Guid.NewGuid().ToString("N") + Path.GetExtension(source);
            File.Copy(source, Path.Combine(Folder, name));
            return name;
        }

        public static void RemoveNewFile(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return;
            try { File.Delete(Path.Combine(Folder, Path.GetFileName(name))); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }
}
