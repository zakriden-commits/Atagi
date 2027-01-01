using System;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using Atagi.Launcher.Infrastructure;
using Atagi.Launcher.Models;
using Atagi.Launcher.Services;
using Atagi.Shared;

namespace Atagi.Launcher.ViewModels
{
    /// <summary>
    /// Логика лаунчера: список серверов, живая проверка ника «Имя_Фамилия»,
    /// сохранение настроек и передача ника клиенту.
    /// </summary>
    public sealed class MainViewModel : ObservableObject
    {
        private readonly SettingsStore _settingsStore;
        private readonly GameProcessLauncher _launcher;
        private readonly Func<string> _pickGamePath;
        private readonly SynchronizationContext _syncContext;
        private readonly LauncherSettings _settings;

        private string _nickname = string.Empty;
        private string _nicknameMessage = NicknameRule.FormatHint;
        private string _statusText = "Готов к запуску";
        private bool _hasNicknameError;
        private bool _isNicknameValid;
        private bool _isBusy;
        private bool _rememberNickname = true;
        private GameServer _selectedServer;

        public MainViewModel(SettingsStore settingsStore, Func<string> pickGamePath)
        {
            _settingsStore = settingsStore ?? throw new ArgumentNullException(nameof(settingsStore));
            _pickGamePath = pickGamePath;
            _launcher = new GameProcessLauncher();
            _syncContext = SynchronizationContext.Current ?? new SynchronizationContext();

            _settings = _settingsStore.Load();

            Servers = new ObservableCollection<GameServer>(ServerListProvider.Load(AppPaths.ServersFile));
            if (Servers.Count == 0)
                Servers.Add(new GameServer());

            _selectedServer = Servers[0];

            PlayCommand = new RelayCommand(Play, () => !IsBusy);
            ChooseGamePathCommand = new RelayCommand(ChooseGamePath);
            OpenDataFolderCommand = new RelayCommand(OpenDataFolder);

            _rememberNickname = _settings.RememberNickname;

            if (_settings.RememberNickname && !string.IsNullOrWhiteSpace(_settings.LastNickname))
                Nickname = _settings.LastNickname;

            GameServer savedServer = Servers.FirstOrDefault(server =>
                string.Equals(server.Name, _settings.ServerName, StringComparison.OrdinalIgnoreCase));
            if (savedServer != null)
                SelectedServer = savedServer;
        }

        // --- Данные -----------------------------------------------------------
        public ObservableCollection<GameServer> Servers { get; }

        public GameServer SelectedServer
        {
            get => _selectedServer;
            set => SetProperty(ref _selectedServer, value);
        }

        public string VersionText
        {
            get
            {
                Version version = Assembly.GetExecutingAssembly().GetName().Version;
                return version != null ? "v" + version.ToString(3) : "v0.1.0";
            }
        }

        // --- Ник --------------------------------------------------------------
        public string Nickname
        {
            get => _nickname;
            set
            {
                if (SetProperty(ref _nickname, value))
                    ValidateNickname();
            }
        }

        /// <summary>Подсказка/ошибка под полем ника.</summary>
        public string NicknameMessage
        {
            get => _nicknameMessage;
            private set => SetProperty(ref _nicknameMessage, value);
        }

        public bool HasNicknameError
        {
            get => _hasNicknameError;
            private set => SetProperty(ref _hasNicknameError, value);
        }

        public bool IsNicknameValid
        {
            get => _isNicknameValid;
            private set => SetProperty(ref _isNicknameValid, value);
        }

        public bool RememberNickname
        {
            get => _rememberNickname;
            set => SetProperty(ref _rememberNickname, value);
        }

        // --- Состояние --------------------------------------------------------
        public string StatusText
        {
            get => _statusText;
            private set => SetProperty(ref _statusText, value);
        }

        public bool IsBusy
        {
            get => _isBusy;
            private set
            {
                if (SetProperty(ref _isBusy, value))
                    PlayCommand.RaiseCanExecuteChanged();
            }
        }

        public RelayCommand PlayCommand { get; }
        public RelayCommand ChooseGamePathCommand { get; }
        public RelayCommand OpenDataFolderCommand { get; }

        /// <summary>Клиент стартовал — окно лаунчера можно свернуть.</summary>
        public event Action GameStarted;

        /// <summary>Клиент закрылся (код возврата).</summary>
        public event Action<int> GameExited;

        // --- Проверка ника ----------------------------------------------------
        private void ValidateNickname()
        {
            if (string.IsNullOrWhiteSpace(_nickname))
            {
                IsNicknameValid = false;
                HasNicknameError = false;
                NicknameMessage = NicknameRule.FormatHint;
                return;
            }

            NicknameCheck check = NicknameRule.Validate(_nickname);

            IsNicknameValid = check.IsValid;
            HasNicknameError = !check.IsValid;
            NicknameMessage = check.IsValid
                ? "Ник корректен: " + check.Nickname
                : check.Error;
        }

        // --- Запуск -----------------------------------------------------------
        private void Play()
        {
            if (IsBusy)
                return;

            NicknameCheck check = NicknameRule.Validate(_nickname);
            if (!check.IsValid)
            {
                IsNicknameValid = false;
                HasNicknameError = true;
                NicknameMessage = check.Error;
                StatusText = "Исправьте ник и попробуйте снова";
                FileLogger.Warn("Запуск отклонён: ник не прошёл проверку (" + check.Status + ")");
                return;
            }

            GameServer server = SelectedServer ?? Servers.FirstOrDefault();
            string serverName = server != null ? server.Name : "Chechnya";

            string gamePath = _launcher.ResolveGamePath(_settings.GamePath);
            if (string.IsNullOrEmpty(gamePath))
            {
                StatusText = "Клиент не найден";
                HasNicknameError = true;
                NicknameMessage = "Atagi.exe не найден. Нажмите «Найти игру» и укажите клиент вручную.";
                return;
            }

            try
            {
                IsBusy = true;
                StatusText = "Запуск клиента…";

                _settings.LastNickname = _rememberNickname ? check.Nickname : string.Empty;
                _settings.RememberNickname = _rememberNickname;
                _settings.ServerName = serverName;
                _settingsStore.Save(_settings);

                Process process = _launcher.Start(gamePath, check.Nickname, serverName);
                process.EnableRaisingEvents = true;
                process.Exited += (sender, args) => NotifyGameExited(process);

                StatusText = "Клиент запущен · " + check.Nickname;
                GameStarted?.Invoke();
            }
            catch (Exception exception)
            {
                FileLogger.Error("Ошибка запуска клиента.", exception);
                IsBusy = false;
                StatusText = "Ошибка запуска";
                HasNicknameError = true;
                NicknameMessage = "Не удалось запустить клиент: " + exception.Message;
            }
        }

        private void NotifyGameExited(Process process)
        {
            int exitCode;
            try
            {
                exitCode = process.ExitCode;
            }
            catch
            {
                exitCode = -1;
            }

            _syncContext.Post(_ =>
            {
                IsBusy = false;
                StatusText = exitCode == 0
                    ? "Клиент закрыт"
                    : "Клиент закрыт с кодом " + exitCode;

                GameExited?.Invoke(exitCode);
            }, null);
        }

        private void ChooseGamePath()
        {
            if (_pickGamePath == null)
                return;

            string path = _pickGamePath();
            if (string.IsNullOrWhiteSpace(path))
                return;

            _settings.GamePath = path;
            _settingsStore.Save(_settings);

            StatusText = "Клиент: " + Path.GetFileName(path);
            HasNicknameError = false;
            ValidateNickname();
        }

        private void OpenDataFolder()
        {
            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = AppPaths.EnsureDataDirectory(),
                    UseShellExecute = true
                });
            }
            catch (Exception exception)
            {
                FileLogger.Error("Не удалось открыть папку данных.", exception);
            }
        }
    }
}
