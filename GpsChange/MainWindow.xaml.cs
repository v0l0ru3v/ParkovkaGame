using System;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;
using Microsoft.Web.WebView2.Core;
using Microsoft.Win32;
using ExifLibrary;            // ImageFile, ExifTag, Exif* классы
// !!! НЕ НУЖНО: using ExifLibrary.MathEx;

namespace GpsChange
{
    public partial class MainWindow : Window
    {
        private string? _photoPath;
        private double? _lat, _lon;

        public MainWindow()
        {
            InitializeComponent();
            Loaded += async (_, __) => await InitWebViewAsync();
        }

        private async Task InitWebViewAsync()
        {
            await MapView.EnsureCoreWebView2Async();
            MapView.CoreWebView2.Settings.AreDefaultContextMenusEnabled = true;
            MapView.CoreWebView2.WebMessageReceived += CoreWebView2_WebMessageReceived;

            var htmlPath = Path.GetFullPath("root/index.html");
            MapView.Source = new Uri(htmlPath);
            // MapView.CoreWebView2.OpenDevToolsWindow();
        }

        private void MapView_NavigationCompleted(object? sender, CoreWebView2NavigationCompletedEventArgs e) { }

        private void CoreWebView2_WebMessageReceived(object? sender, CoreWebView2WebMessageReceivedEventArgs e)
        {
            try
            {
                var msg = JsonSerializer.Deserialize<LonLat>(e.TryGetWebMessageAsString());
                if (msg is { })
                {
                    _lat = msg.lat; _lon = msg.lon;
                    CoordText.Text = $"Координаты: {_lat:F6}, {_lon:F6}";
                    TryWriteExif();
                }
            }
            catch (Exception ex)
            {
                WriteStatus.Text = $"Ошибка сообщения карты: {ex.Message}";
            }
        }

        private void OpenBtn_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog
            {
                Filter = "JPEG (*.jpg;*.jpeg)|*.jpg;*.jpeg|Все файлы|*.*",
                Multiselect = false
            };
            if (dlg.ShowDialog() == true)
            {
                _photoPath = dlg.FileName;
                PhotoPathText.Text = $"Фото: {_photoPath}";
                TryWriteExif();
            }
        }

        private void TryWriteExif()
        {
            WriteStatus.Text = "";
            if (_photoPath == null || _lat == null || _lon == null) return;

            try
            {
                var file = ImageFile.FromFile(_photoPath);

                double lat = _lat.Value, lon = _lon.Value;

                // десятичные градусы → DMS (секунды *100 для точности 1/100)
                var latDms = ToDms(Math.Abs(lat));
                var lonDms = ToDms(Math.Abs(lon));

                // N/S, E/W — обязательно с Encoding
                Upsert(file.Properties, new ExifAscii(ExifTag.GPSLatitudeRef,  lat >= 0 ? "N" : "S", Encoding.ASCII));
                Upsert(file.Properties, new ExifAscii(ExifTag.GPSLongitudeRef, lon >= 0 ? "E" : "W", Encoding.ASCII));

                // GPSLatitude: [deg/1, min/1, (sec*100)/100]
                var latArray = new ExifURationalArray(
                    ExifTag.GPSLatitude,
                    new ExifLibrary.MathEx.UFraction32[]   // <-- важное изменение
                    {
                        new ExifLibrary.MathEx.UFraction32((uint)latDms.deg, 1),
                        new ExifLibrary.MathEx.UFraction32((uint)latDms.min, 1),
                        new ExifLibrary.MathEx.UFraction32((uint)latDms.secTimes100, 100)
                    });

                // GPSLongitude: [deg/1, min/1, (sec*100)/100]
                var lonArray = new ExifURationalArray(
                    ExifTag.GPSLongitude,
                    new ExifLibrary.MathEx.UFraction32[]
                    {
                        new ExifLibrary.MathEx.UFraction32((uint)lonDms.deg, 1),
                        new ExifLibrary.MathEx.UFraction32((uint)lonDms.min, 1),
                        new ExifLibrary.MathEx.UFraction32((uint)lonDms.secTimes100, 100)
                    });

                Upsert(file.Properties, latArray);
                Upsert(file.Properties, lonArray);

                // версия GPS-тегов (необязательно)
                Upsert(file.Properties, new ExifByteArray(ExifTag.GPSVersionID, new byte[] { 2, 3, 0, 0 }));

                // сохраняем копию рядом
                var dir = Path.GetDirectoryName(_photoPath)!;
                var name = Path.GetFileNameWithoutExtension(_photoPath);
                var ext = Path.GetExtension(_photoPath);
                var outPath = Path.Combine(dir, $"{name}_geo{ext}");

                file.Save(outPath);

                WriteStatus.Text = $"Сохранено: {outPath}";
            }
            catch (Exception ex)
            {
                WriteStatus.Text = $"Ошибка EXIF: {ex.Message}";
            }
        }

        // upsert для ExifLibrary 1.0.x: удалить существующий объект свойства (если есть) и добавить новый
        private static void Upsert(ExifPropertyCollection props, ExifProperty prop)
        {
            ExifProperty? existing = null;
            foreach (var p in props)
            {
                if (p.Tag == prop.Tag) { existing = p; break; }
            }
            if (existing != null) props.Remove(existing); // удаляем по объекту, не по тегу
            props.Add(prop);
        }

        // десятичные градусы -> градусы/минуты/секунды*100
        private static (int deg, int min, int secTimes100) ToDms(double dec)
        {
            int degrees = (int)Math.Floor(dec);
            double m = (dec - degrees) * 60.0;
            int minutes = (int)Math.Floor(m);
            double s = (m - minutes) * 60.0;
            int secTimes100 = (int)Math.Round(s * 100);
            return (degrees, minutes, secTimes100);
        }

        private record LonLat(double lat, double lon);
    }
}
