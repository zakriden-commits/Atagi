using System;
using System.Threading;
using System.Windows;
using System.Windows.Threading;
using Atagi.Launcher.Services;

namespace Atagi.Launcher
{
    /// <summary>
    /// Точка входа лаунчера: одна копия на систему, лог в %LOCALAPPDATA%\Atagi,
    /// перехват необработанных исключений (чтобы игрок увидел внятное сообщение).
    /// </summary>
    public partial class App : Application
    {
        private Mutex _singleInstanceMutex;

        protected override void OnStartup(StartupEventArgs e)
        {
            _singleInstanceMutex = new Mutex(true, @"Local\Atagi.Launcher.SingleInstance", out bool isNewInstance);

            if (!isNewInstance)
            {
                MessageBox.Show("Лаунчер Atagi уже запущен.", "Atagi", MessageBoxButton.OK, MessageBoxImage.Information);
                Shutdown();
                return;
            }

            FileLogger.Init();
            DispatcherUnhandledException += OnDispatcherUnhandledException;
            AppDomain.CurrentDomain.UnhandledException += OnDomainUnhandledException;

            base.OnStartup(e);
        }

        private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
        {
            FileLogger.Error("Необработанная ошибка интерфейса.", e.Exception);

            MessageBox.Show(
                "Произошла ошибка:\n" + e.Exception.Message +
                "\n\nПодробности в логе:\n" + AppPaths.LogFile,
                "Atagi · ошибка",
                MessageBoxButton.OK,
                MessageBoxImage.Error);

            e.Handled = true;
        }

        private void OnDomainUnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            FileLogger.Error("Необработанная ошибка: " + e.ExceptionObject);
        }

        protected override void OnExit(ExitEventArgs e)
        {
            try
            {
                _singleInstanceMutex?.ReleaseMutex();
            }
            catch (ApplicationException)
            {
                // мьютекс уже освобождён — не критично
            }

            _singleInstanceMutex?.Dispose();
            base.OnExit(e);
        }
    }
}
