using System;
using Atagi.Game.Auth;
using Atagi.Game.Core;
using Atagi.Shared;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Atagi.Game.UI
{
    /// <summary>
    /// Экран авторизации.
    ///  · Первый заход ника на сервере  → «создайте постоянный пароль» (два поля).
    ///  · Последующие заходы            → «введите пароль».
    /// Экран полностью собирается кодом (UiKit), поэтому не зависит от префабов и TMP-ассетов.
    /// </summary>
    public sealed class AuthFlowController : MonoBehaviour
    {
        private AuthService _auth;
        private Action<Account> _onAuthenticated;

        private string _nickname = string.Empty;
        private AuthMode _mode = AuthMode.Login;

        private Canvas _canvas;
        private Text _modeBadge;
        private Text _nicknameLabel;
        private Text _errorLabel;
        private Text _hintLabel;
        private Text _primaryLabel;
        private Button _primaryButton;
        private Button _secondaryButton;
        private Button _revealButton;
        private InputField _passwordField;
        private InputField _confirmField;
        private RectTransform _confirmRow;

        private bool _busy;
        private bool _submitted;
        private bool _passwordVisible;

        public event Action<Account> Authenticated;

        /// <summary>Создаёт и показывает экран авторизации.</summary>
        public static AuthFlowController Create(AuthService auth, string nickname, Action<Account> onAuthenticated)
        {
            var go = new GameObject("AuthFlow");
            DontDestroyOnLoad(go);

            var controller = go.AddComponent<AuthFlowController>();
            controller.Initialize(auth, nickname, onAuthenticated);
            return controller;
        }

        private void Initialize(AuthService auth, string nickname, Action<Account> onAuthenticated)
        {
            _auth = auth;
            _onAuthenticated = onAuthenticated;

            NicknameCheck check = NicknameRule.Validate(nickname);
            _nickname = check.Nickname;
            _mode = check.IsValid ? _auth.GetMode(_nickname) : AuthMode.Login;

            UiKit.EnsureEventSystem();
            BuildUi();
            ApplyMode();
            UnlockCursor();
        }

        // --- Построение интерфейса -------------------------------------------
        private void BuildUi()
        {
            _canvas = UiKit.CreateCanvas("AuthCanvas", 100);
            _canvas.transform.SetParent(transform, false);

            // Затемнение поверх игры.
            Image dim = UiKit.CreateImage("Dim", _canvas.transform, UiKit.WhiteSprite, new Color(0.02f, 0.05f, 0.09f, 0.82f));
            UiKit.Stretch(dim.rectTransform);
            dim.raycastTarget = true;

            // Карточка.
            Image card = UiKit.CreateRoundedPanel("AuthCard", _canvas.transform, new Color32(0x11, 0x1E, 0x2C, 0xF2), 26);
            RectTransform cardRect = card.rectTransform;
            cardRect.anchorMin = new Vector2(0.5f, 0.5f);
            cardRect.anchorMax = new Vector2(0.5f, 0.5f);
            cardRect.pivot = new Vector2(0.5f, 0.5f);
            cardRect.sizeDelta = new Vector2(660f, 720f);
            cardRect.anchoredPosition = Vector2.zero;

            Image accent = UiKit.CreateImage("Accent", cardRect, UiKit.RoundedSprite(8), UiKit.Gold);
            UiKit.Place(accent.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -18f), new Vector2(120f, 5f));

            Text title = UiKit.CreateText("Title", cardRect, "ATAGI  ·  Chechnya", 40, UiKit.TextLight, TextAnchor.MiddleCenter, FontStyle.Bold);
            UiKit.Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -46f), new Vector2(600f, 52f));

            Text subtitle = UiKit.CreateText("Subtitle", cardRect, "Станция «Амбулаторная» · зимний сезон", 20, UiKit.TextMuted);
            UiKit.Place(subtitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -96f), new Vector2(600f, 30f));

            _modeBadge = UiKit.CreateText("ModeBadge", cardRect, string.Empty, 19, UiKit.Accent, TextAnchor.MiddleCenter, FontStyle.Bold);
            UiKit.Place(_modeBadge.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -140f), new Vector2(600f, 28f));

            // Ник (только чтение — его передал лаунчер).
            Text nickCaption = UiKit.CreateText("NickCaption", cardRect, "ВАШ НИК", 16, UiKit.TextMuted, TextAnchor.MiddleLeft);
            UiKit.Place(nickCaption.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -186f), new Vector2(500f, 22f));

            Image nickPlate = UiKit.CreateRoundedPanel("NickPlate", cardRect, new Color32(0x0A, 0x12, 0x1B, 0xE6), 12);
            UiKit.Place(nickPlate.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -212f), new Vector2(500f, 58f));

            _nicknameLabel = UiKit.CreateText("Nickname", nickPlate.rectTransform,
                string.IsNullOrEmpty(_nickname) ? "ник не передан" : _nickname,
                26, string.IsNullOrEmpty(_nickname) ? UiKit.Bad : UiKit.TextLight, TextAnchor.MiddleCenter, FontStyle.Bold);
            UiKit.Stretch(_nicknameLabel.rectTransform, 12f, 4f, 12f, 4f);

            // Пароль.
            Text passwordCaption = UiKit.CreateText("PasswordCaption", cardRect, "ПАРОЛЬ", 16, UiKit.TextMuted, TextAnchor.MiddleLeft);
            UiKit.Place(passwordCaption.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -286f), new Vector2(500f, 22f));

            _passwordField = UiKit.CreateInputField("Password", cardRect, "••••••", true, 26);
            UiKit.Place(_passwordField.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -312f), new Vector2(500f, 60f));

            _revealButton = UiKit.CreateButton("Reveal", cardRect, "показать", new Color32(0x1C, 0x2C, 0x3E, 0xFF), UiKit.TextMuted, 16);
            UiKit.Place(_revealButton.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(186f, -330f), new Vector2(108f, 34f));
            _revealButton.onClick.AddListener(TogglePasswordVisibility);

            // Подтверждение пароля (только при создании).
            _confirmRow = UiKit.CreateRect("ConfirmRow", cardRect);
            UiKit.Place(_confirmRow, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -386f), new Vector2(500f, 90f));

            Text confirmCaption = UiKit.CreateText("ConfirmCaption", _confirmRow, "ПОВТОРИТЕ ПАРОЛЬ", 16, UiKit.TextMuted, TextAnchor.MiddleLeft);
            UiKit.Place(confirmCaption.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, 0f), new Vector2(500f, 22f));

            _confirmField = UiKit.CreateInputField("ConfirmPassword", _confirmRow, "••••••", true, 26);
            UiKit.Place(_confirmField.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -26f), new Vector2(500f, 60f));

            // Ошибка/подсказка.
            _errorLabel = UiKit.CreateText("Error", cardRect, string.Empty, 19, UiKit.Bad, TextAnchor.MiddleCenter);
            UiKit.Place(_errorLabel.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -500f), new Vector2(560f, 48f));

            _hintLabel = UiKit.CreateText("Hint", cardRect, PasswordPolicy.Hint, 16, UiKit.TextMuted);
            UiKit.Place(_hintLabel.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -552f), new Vector2(560f, 44f));

            // Кнопки.
            _primaryButton = UiKit.CreateButton("Primary", cardRect, "Войти", UiKit.Gold, new Color32(0x1A, 0x14, 0x08, 0xFF), 26);
            UiKit.Place(_primaryButton.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -596f), new Vector2(400f, 62f));
            _primaryLabel = _primaryButton.GetComponentInChildren<Text>();
            _primaryButton.onClick.AddListener(Submit);

            _secondaryButton = UiKit.CreateButton("Secondary", cardRect, "Выйти из игры", new Color32(0x1C, 0x2C, 0x3E, 0xFF), UiKit.TextMuted, 20);
            UiKit.Place(_secondaryButton.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -668f), new Vector2(240f, 44f));
            _secondaryButton.onClick.AddListener(QuitGame);
        }

        private void ApplyMode()
        {
            bool createMode = _mode == AuthMode.CreateAccount;

            _modeBadge.text = createMode ? "ПЕРВЫЙ ЗАХОД · СОЗДАНИЕ ПАРОЛЯ" : "ВХОД В АККАУНТ";
            _modeBadge.color = createMode ? UiKit.Gold : UiKit.Accent;

            _primaryLabel.text = createMode ? "Создать пароль и играть" : "Войти в игру";
            _confirmRow.gameObject.SetActive(createMode);

            _hintLabel.text = createMode
                ? "Пароль постоянный: по нему вы будете входить при следующих запусках."
                : PasswordPolicy.Hint;

            _passwordField.text = string.Empty;
            _confirmField.text = string.Empty;
            SetError(string.Empty);

            if (_passwordField != null)
                _passwordField.ActivateInputField();
        }

        private void TogglePasswordVisibility()
        {
            _passwordVisible = !_passwordVisible;
            InputField.ContentType type = _passwordVisible ? InputField.ContentType.Standard : InputField.ContentType.Password;

            _passwordField.contentType = type;
            _confirmField.contentType = type;

            Text label = _revealButton.GetComponentInChildren<Text>();
            if (label != null)
                label.text = _passwordVisible ? "скрыть" : "показать";

            // Пересоздаём текст, иначе символы маски не обновятся.
            _passwordField.ForceLabelUpdate();
            _confirmField.ForceLabelUpdate();
        }

        // --- Логика -----------------------------------------------------------
        private void Submit()
        {
            if (_busy || _submitted)
                return;

            string password = _passwordField.text;
            string confirm = _confirmField.text;

            if (string.IsNullOrEmpty(_nickname))
            {
                SetError("Ник не передан лаунчером. Закройте игру и запустите её через Atagi Launcher.");
                return;
            }

            if (_auth.GetLockoutSecondsLeft(_nickname) > 0)
            {
                int wait = _auth.GetLockoutSecondsLeft(_nickname);
                SetError("Вход заблокирован. Повторите через " + wait + " c.");
                return;
            }

            _busy = true;
            SetBusyState(true);

            try
            {
                AuthResult result = _mode == AuthMode.CreateAccount
                    ? _auth.CreateAccount(_nickname, password, confirm)
                    : _auth.Login(_nickname, password);

                if (!result.Success)
                {
                    // Аккаунт уже есть → переключаемся в режим входа и просим пароль.
                    if (result.Status == AuthStatus.AccountExists)
                    {
                        _mode = AuthMode.Login;
                        ApplyMode();
                        SetError(result.Message);
                        return;
                    }

                    SetError(result.Message);
                    _passwordField.text = string.Empty;
                    _confirmField.text = string.Empty;
                    _passwordField.ActivateInputField();
                    return;
                }

                _submitted = true;
                SetError(string.Empty);
                _primaryLabel.text = "Загрузка мира…";

                SessionContext.MarkAuthenticated(result.Account != null ? result.Account.skinId : null);

                Action<Account> handler = Authenticated;
                if (handler != null)
                    handler(result.Account);

                if (_onAuthenticated != null)
                    _onAuthenticated(result.Account);

                Destroy(gameObject, 0.05f);
            }
            finally
            {
                _busy = false;
                if (!_submitted)
                    SetBusyState(false);
            }
        }

        private void Update()
        {
            if (_busy || _submitted || _canvas == null)
                return;

            if (WasSubmitPressed())
                Submit();
        }

        private static bool WasSubmitPressed()
        {
#if ENABLE_INPUT_SYSTEM
            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            if (keyboard != null && (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame))
                return true;
#elif ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
                return true;
#endif
            return false;
        }

        private void SetBusyState(bool busy)
        {
            if (_primaryButton != null)
                _primaryButton.interactable = !busy;

            if (_secondaryButton != null)
                _secondaryButton.interactable = !busy;

            if (busy)
                _primaryLabel.text = "Проверяем…";
            else
                _primaryLabel.text = _mode == AuthMode.CreateAccount ? "Создать пароль и играть" : "Войти в игру";
        }

        private void SetError(string message)
        {
            if (_errorLabel == null)
                return;

            _errorLabel.text = message ?? string.Empty;
            _errorLabel.color = string.IsNullOrEmpty(message) ? UiKit.TextMuted : UiKit.Bad;
        }

        private void QuitGame()
        {
            AtagiLog.Info("Игрок вышел с экрана авторизации.");
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        public void Hide()
        {
            if (_canvas != null)
                _canvas.gameObject.SetActive(false);
        }

        // --- Служебное --------------------------------------------------------
        private static void UnlockCursor()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

    }
}
