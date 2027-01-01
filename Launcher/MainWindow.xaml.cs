using System;
using System.Windows;
using System.Windows.Input;
using Atagi.Launcher.Services;
using Atagi.Launcher.ViewModels;

namespace Atagi.Launcher
{
    /// <summary>Окно лаунчера: связывает ViewModel, обрабатывает перетаскивание и фокус.</summary>
    public partial class MainWindow : Window
    {
        private readonly MainViewModel _viewModel;

        public MainWindow()
        {
            InitializeComponent();

            _viewModel = new MainViewModel(new SettingsStore(AppPaths.SettingsFile), PickGameExecutable);
            _viewModel.GameStarted += OnGameStarted;
            _viewModel.GameExited += OnGameExited;

            DataContext = _viewModel;
            Loaded += OnLoaded;
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrEmpty(_viewModel.Nickname))
                NicknameBox.Focus();
            else
                NicknameBox.CaretIndex = NicknameBox.Text.Length;
        }

        /// <summary>Диалог выбора клиента (вызывается из ViewModel через делегат).</summary>
        private string PickGameExecutable()
        {
            var dialog = new Microsoft.Win32.OpenFileDialog
            {
                Title = "Где находится клиент Atagi?",
                Filter = "Клиент Atagi (Atagi.exe)|Atagi.exe|Исполняемые файлы (*.exe)|*.exe",
                CheckFileExists = true,
                Multiselect = false
            };

            return dialog.ShowDialog(this) == true ? dialog.FileName : null;
        }

        private void OnGameStarted()
        {
            // Сворачиваемся, чтобы не мешать клиенту; вернёмся после выхода из игры.
            WindowState = WindowState.Minimized;
        }

        private void OnGameExited(int exitCode)
        {
            if (WindowState == WindowState.Minimized)
                WindowState = WindowState.Normal;

            Activate();
        }

        private void Nickname_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key != Key.Enter)
                return;

            if (_viewModel.PlayCommand.CanExecute(null))
                _viewModel.PlayCommand.Execute(null);
        }

        private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ButtonState != MouseButtonState.Pressed)
                return;

            try
            {
                DragMove();
            }
            catch (InvalidOperationException)
            {
                // DragMove бросает, если окно развернуть/закрыть в момент перетаскивания — игнорируем.
            }
        }

        private void Minimize_Click(object sender, RoutedEventArgs e)
        {
            WindowState = WindowState.Minimized;
        }

        private void Close_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
