using Atagi.Game.Auth;
using Atagi.Game.Character;
using Atagi.Game.Core;
using Atagi.Game.UI;
using Atagi.Game.World;
using Atagi.Shared;
using UnityEngine;

namespace Atagi.Game.Boot
{
    /// <summary>
    /// Точка входа клиента. Порядок:
    ///   1. читает аргументы лаунчера (-nick, -server, -launcherPid);
    ///   2. валидирует ник по правилу «Имя_Фамилия»;
    ///   3. показывает экран авторизации (создание пароля / вход);
    ///   4. после успеха — спавнит «Рыжика» на станции «Амбулаторная»,
    ///      привязывает камеру, включает HUD и миникарту.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public sealed class GameBootstrap : MonoBehaviour
    {
        [Header("Ссылки сцены (находятся автоматически, если пусто)")]
        [SerializeField] private PlayerSpawner playerSpawner;
        [SerializeField] private PlayerCameraRig cameraRig;
        [SerializeField] private AtagiHud hud;
        [SerializeField] private SpawnPointMarker spawnPoint;

        [Header("Отладка")]
        [Tooltip("Ник, который используется в редакторе или при прямом запуске exe без лаунчера.")]
        [SerializeField] private string editorFallbackNickname = "Дени_Закри";

        [Tooltip("Хранить аккаунты в памяти (для тестов, ничего не пишется на диск).")]
        [SerializeField] private bool useInMemoryAccounts;

        private AuthService _authService;
        private AuthFlowController _authFlow;
        private LaunchArguments _launch;
        private bool _authenticated;
        private ScreenFader _fader;
        private string _nickname;
        private string _chosenSkin = "Ryzhik";

        private void Awake()
        {
            AtagiLog.Init();

            _launch = LaunchArguments.FromEnvironment();
            AtagiLog.Info("Запуск клиента: " + _launch);

            ResolveSceneReferences();

            string nickname = ResolveNickname();
            SessionContext.Begin(nickname, _launch.ServerName);

            if (hud != null)
            {
                hud.Hide();
                hud.SetNickname(string.IsNullOrEmpty(nickname) ? "—" : nickname);
                hud.SetServer(SessionContext.ServerName);
                hud.SetLocation(spawnPoint != null ? spawnPoint.StationName : "Амбулаторная");
                hud.Hide(); // до авторизации интерфейс не показываем
            }

            if (cameraRig != null)
                cameraRig.SetCursorLocked(false);

            IAccountRepository repository = useInMemoryAccounts
                ? (IAccountRepository)new InMemoryAccountRepository()
                : new JsonAccountRepository(AtagiPaths.AccountsFile);

            _authService = new AuthService(repository);
            _nickname = nickname;

            // Стартовая заставка: сначала чёрный экран, затем — выбор персонажа.
            _fader = ScreenFader.Create();
            _fader.SetAlpha(1f);
            ShowCharacterSelect();
        }

        private void ShowCharacterSelect()
        {
            CharacterSelectScreen.Create(_nickname, OnCharacterChosen);
            _fader.FadeIn(0.6f);
        }

        private void OnCharacterChosen(string skinId)
        {
            if (!string.IsNullOrEmpty(skinId))
                _chosenSkin = skinId;

            SessionContext.MarkAuthenticated(_chosenSkin);

            // «Потухание»: экран гаснет, затем вступит окно пароля.
            _fader.FadeOut(0.45f, () =>
            {
                _authFlow = AuthFlowController.Create(_authService, _nickname, OnAuthenticated);
                _fader.FadeIn(0.4f);
            });
        }

        private void ResolveSceneReferences()
        {
            if (playerSpawner == null)
                playerSpawner = FindAnyObjectByType<PlayerSpawner>();

            if (cameraRig == null)
                cameraRig = FindAnyObjectByType<PlayerCameraRig>();

            if (hud == null)
                hud = FindAnyObjectByType<AtagiHud>();

            if (spawnPoint == null)
                spawnPoint = FindAnyObjectByType<SpawnPointMarker>();

            if (hud == null)
            {
                var hudObject = new GameObject("HUD");
                hud = hudObject.AddComponent<AtagiHud>();
            }

            if (cameraRig == null && Camera.main != null)
                cameraRig = Camera.main.GetComponent<PlayerCameraRig>();

            if (playerSpawner == null)
                AtagiLog.Error("[Atagi] В сцене нет PlayerSpawner — запустите «Atagi → 1. Создать сцену Bootstrap».");
        }

        private string ResolveNickname()
        {
            NicknameCheck check = NicknameRule.Validate(_launch.Nickname);

            if (check.IsValid)
            {
                if (check.Nickname != _launch.Nickname)
                    AtagiLog.Warn("Ник нормализован: «" + _launch.Nickname + "» → «" + check.Nickname + "»");

                return check.Nickname;
            }

            if (!string.IsNullOrEmpty(_launch.Nickname))
                AtagiLog.Warn("Ник из лаунчера не прошёл проверку: " + check.Error);

            // В редакторе и при запуске exe без лаунчера — дев-ник, чтобы можно было отлаживать.
            if (Application.isEditor || !_launch.StartedByLauncher)
            {
                NicknameCheck fallback = NicknameRule.Validate(editorFallbackNickname);
                string devNickname = fallback.IsValid ? fallback.Nickname : "Дени_Закри";
                AtagiLog.Info("Используется отладочный ник: " + devNickname);
                return devNickname;
            }

            // Из лаунчера пришёл мусор — оставляем пусто, экран авторизации объяснит проблему.
            return string.Empty;
        }

        private void OnAuthenticated(Account account)
        {
            if (_authenticated)
                return;

            _authenticated = true;

            string nickname = account != null && !string.IsNullOrEmpty(account.nickname)
                ? account.nickname
                : SessionContext.Nickname;

            SessionContext.Begin(nickname, SessionContext.ServerName);
            SessionContext.MarkAuthenticated(_chosenSkin);

            GameObject player = playerSpawner != null ? playerSpawner.Spawn(nickname) : null;

            if (player == null)
            {
                AtagiLog.Error("Не удалось заспавнить персонажа.");
                if (hud != null)
                    hud.Toast("Не удалось создать персонажа: не задан префаб игрока.", 8f);

                return;
            }

            if (cameraRig != null)
                cameraRig.Bind(player.transform);

            var motor = player.GetComponent<PlayerMotor>();
            if (motor != null && cameraRig != null)
                motor.CameraTransform = cameraRig.transform;

            var input = player.GetComponent<PlayerInputReader>();
            if (input != null)
                input.IsEnabled = true;

            string stationName = spawnPoint != null ? spawnPoint.StationName : "Амбулаторная";

            if (hud != null)
            {
                hud.Show();
                hud.BindPlayer(player.transform);
                hud.SetNickname(nickname);
                hud.SetSkin("Рыжик");
                hud.SetLocation(stationName);
                hud.Toast("Добро пожаловать на станцию «" + stationName + "», " + nickname + "!", 4.5f);
            }

            if (_fader != null)
                _fader.FadeIn(0.9f);

            AtagiLog.Info("Игрок в мире: " + nickname + " · скин «" + _chosenSkin + "» · станция «" + stationName + "»");
        }

        private void OnDestroy()
        {
            if (_authFlow != null)
                Destroy(_authFlow.gameObject);
        }
    }
}
