using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives; // UniformGrid
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using ParkovkaGame.Logic;

namespace ParkovkaGame;

public partial class MainWindow : Window
{
    private GameEngine? _engine;
    private Board? _board;
    private Question? _question;

    private readonly DispatcherTimer _timer = new();
    private int _secondsLeft;
    private int _timePerQuestion;

    public MainWindow()
    {
        InitializeComponent();
        _timer.Interval = TimeSpan.FromSeconds(1);
        _timer.Tick += Timer_Tick;
        UpdateStatsLabel(StatsStorage.Load());
    }

    private void StartNextBtn_Click(object sender, RoutedEventArgs e)
    {
        _engine = new GameEngine(GetDifficultyFromUI());
        _timePerQuestion = _engine.TimePerQuestion;
        StartRound();
    }

    private void StartRound()
    {
        try
        {
            if (_engine is null) return;

            _board = _engine.CreateBoard();
            _question = _engine.CreateQuestion(_board);

            LocationText.Text = $"Локация: {_board.Location.Name}";
            QuestionText.Text = $"Вопрос: {_question.Text}";

            // фон
            if (!string.IsNullOrWhiteSpace(_board.Location.BackgroundUri) &&
                FindName("BgBrush") is ImageBrush ib)
            {
                ib.ImageSource = LoadBgSafe(_board.Location.BackgroundUri);
            }

            BuildBoardItems(_board);

            AnswerBox.Text = "";
            AnswerBox.Focus();

            _secondsLeft = _timePerQuestion;
            TimerBar.Value = 100;
            TimerText.Text = $"{_secondsLeft} сек.";
            _timer.Start();
        }
        catch (Exception ex)
        {
            _timer.Stop();
            MessageBox.Show("Ошибка при старте раунда:\n" + ex.Message, "Ошибка",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void BuildBoardItems(Board board)
    {
        // Колонки можно оставить «умными», Viewbox потом уменьшит всё, если не влезет
        int capacity = board.TotalSpots;
        int columns = Math.Min(8, Math.Max(4, (int)Math.Ceiling(Math.Sqrt(capacity))));

        BoardItems.ApplyTemplate();
        if (VisualTreeHelper.GetChildrenCount(BoardItems) > 0)
        {
            var panel = VisualTreeHelper.GetChild(BoardItems, 0);
            var ug = FindChild<UniformGrid>(panel) ?? FindChild<UniformGrid>(BoardItems);
            if (ug != null) ug.Columns = columns;
        }

        var vms = new List<SlotVM>(capacity);
        for (int i = 0; i < capacity; i++)
        {
            var car = board.Slots[i];
            var rel = car is null ? "Assets/cars/empty.png" : CarImagePath(car.Color);
            vms.Add(new SlotVM { Image = LoadImageSafe(rel) });
        }
        BoardItems.ItemsSource = vms;
    }

    private static T? FindChild<T>(DependencyObject parent) where T : DependencyObject
    {
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);
            if (child is T t) return t;
            var result = FindChild<T>(child);
            if (result != null) return result;
        }
        return null;
    }

    private void SubmitBtn_Click(object sender, RoutedEventArgs e)
    {
        if (_engine is null || _question is null) return;
        _timer.Stop();

        if (!int.TryParse(AnswerBox.Text.Trim(), out int user))
        {
            MessageBox.Show("Введите целое число.", "Ошибка ввода",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            _timer.Start();
            return;
        }

        bool correct = (user == _question.CorrectAnswer);
        _engine.CommitAnswer(correct, elapsedSeconds: _timePerQuestion - _secondsLeft);
        UpdateStatsLabel(_engine.Stats);

        MessageBox.Show(correct ? "✅ Верно!" : $"❌ Неверно. Правильный ответ: {_question.CorrectAnswer}",
            correct ? "Успех" : "Ошибка",
            MessageBoxButton.OK,
            correct ? MessageBoxImage.Information : MessageBoxImage.Exclamation);

        StartRound();
    }

    private void ResetStatsBtn_Click(object sender, RoutedEventArgs e)
    {
        StatsStorage.Save(new GameStats());
        UpdateStatsLabel(new GameStats());
        MessageBox.Show("Статистика сброшена.", "OK");
    }

    private void Timer_Tick(object? sender, EventArgs e)
    {
        if (_secondsLeft <= 0)
        {
            _timer.Stop();
            if (_engine is not null && _question is not null)
            {
                _engine.CommitAnswer(correct: false, elapsedSeconds: _timePerQuestion);
                UpdateStatsLabel(_engine.Stats);
            }
            MessageBox.Show($"⏰ Время вышло! Правильный ответ: {_question?.CorrectAnswer}", "Таймер",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            StartRound();
            return;
        }

        _secondsLeft--;
        TimerText.Text = $"{_secondsLeft} сек.";
        TimerBar.Value = 100.0 * _secondsLeft / _timePerQuestion;
    }

    private Difficulty GetDifficultyFromUI()
    {
        var item = (ComboBoxItem)DifficultyBox.SelectedItem;
        var tag = (string)item.Tag;
        return tag switch
        {
            "Easy" => Difficulty.Easy,
            "Medium" => Difficulty.Medium,
            "Hard" => Difficulty.Hard,
            _ => Difficulty.Medium
        };
    }

    private void AnswerBox_PreviewTextInput(object sender, TextCompositionEventArgs e)
    {
        if (sender is not TextBox tb) return;
        char ch = e.Text.FirstOrDefault();
        bool ok = char.IsDigit(ch) || (ch == '-' && tb.CaretIndex == 0 && !tb.Text.StartsWith("-"));
        e.Handled = !ok;
    }

    private void UpdateStatsLabel(GameStats s)
    {
        StatsText.Text =
            $"Раундов: {s.TotalRounds} | Верных: {s.CorrectAnswers} | Точность: {(s.Accuracy * 100):F1}% | " +
            $"Лучшая серия: {s.BestStreak} | Время: {s.TotalSecondsPlayed:F1} сек.";
    }

    // ===== VM слота =====
    private sealed class SlotVM
    {
        public ImageSource? Image { get; set; }
    }

    // ===== пути к машинкам =====
    private static string CarImagePath(CarColor c) => c switch
    {
        CarColor.Green  => "Assets/cars/green.png",
        CarColor.Red    => "Assets/cars/red.png",
        CarColor.Yellow => "Assets/cars/yellow.png",
        CarColor.White  => "Assets/cars/white.png",
        _               => "Assets/cars/empty.png"
    };

    // ===== безопасные загрузчики =====
    private static string ResolvePathOrFallback(string relativePath, string fallbackRelative)
    {
        try
        {
            if (File.Exists(relativePath)) return Path.GetFullPath(relativePath);
            var baseDir = AppContext.BaseDirectory;
            var abs = Path.Combine(baseDir, relativePath.Replace('/', Path.DirectorySeparatorChar));
            if (File.Exists(abs)) return abs;

            if (File.Exists(fallbackRelative)) return Path.GetFullPath(fallbackRelative);
            var absFb = Path.Combine(baseDir, fallbackRelative.Replace('/', Path.DirectorySeparatorChar));
            if (File.Exists(absFb)) return absFb;
        }
        catch { }
        return relativePath;
    }

    private static ImageSource LoadImageSafe(string rel)
    {
        try
        {
            var path = ResolvePathOrFallback(rel, "Assets/cars/empty.png");
            var bi = new BitmapImage();
            bi.BeginInit();
            bi.UriSource = new Uri(path, UriKind.RelativeOrAbsolute);
            bi.CacheOption = BitmapCacheOption.OnLoad;
            bi.CreateOptions = BitmapCreateOptions.IgnoreImageCache;
            bi.EndInit();
            bi.Freeze();
            return bi;
        }
        catch
        {
            var wb = new WriteableBitmap(1, 1, 96, 96, PixelFormats.Bgra32, null);
            wb.Freeze();
            return wb;
        }
    }

    private static ImageSource LoadBgSafe(string rel)
    {
        try
        {
            var path = ResolvePathOrFallback(rel, "Assets/backgrounds/grass.png");
            var bi = new BitmapImage();
            bi.BeginInit();
            bi.UriSource = new Uri(path, UriKind.RelativeOrAbsolute);
            bi.DecodePixelWidth = 1920; // экономия памяти
            bi.CacheOption = BitmapCacheOption.OnLoad;
            bi.CreateOptions = BitmapCreateOptions.IgnoreImageCache;
            bi.EndInit();
            bi.Freeze();
            return bi;
        }
        catch
        {
            var wb = new WriteableBitmap(1, 1, 96, 96, PixelFormats.Bgra32, null);
            wb.Freeze();
            return wb;
        }
    }
}
