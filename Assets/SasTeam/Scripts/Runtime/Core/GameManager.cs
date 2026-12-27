using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using SasTeam.Data;
using SasTeam.Gym;
using SasTeam.UI;

namespace SasTeam.Core
{
    /// <summary>Состояние игры.</summary>
    public enum GameState
    {
        Boot = 0,
        Menu = 1,
        Gym = 2,
        Arena = 3,
        Airplane = 4,
        Cutscene = 5,
        Loading = 6
    }

    /// <summary>
    /// Главный менеджер игры: сцена, сохранения, настройки, ученик, состояние.
    /// Живёт между сценами (DontDestroyOnLoad).
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Конфигурация")]
        [SerializeField] private GameConfig config;

        [Header("Состояние")]
        [SerializeField] private GameState state = GameState.Boot;

        public GameConfig Config => config;
        public GameState State => state;
        public GameSave Save { get; private set; }
        public FighterProfile WaitingNewcomer { get; private set; }
        public FighterProfile Student => Save != null ? Save.Student : null;
        public ContractData ActiveContract { get; private set; }
        public bool ControlLocked { get; private set; }
        public bool IsComputerOpen { get; private set; }
        public bool IsPaused { get; private set; }
        public System.Random Rng { get; private set; }

        // Интерфейс загрузки
        private Canvas loadingCanvas;
        private UnityEngine.UI.Slider loadingSlider;
        private TextMeshProUGUI loadingText;

        public bool HasSave => config != null && SaveSystem.Exists(config.SaveFileName);

        /// <summary>Имя файла настроек. Настройки хранятся отдельно от сохранения, чтобы работали в главном меню.</summary>
        private const string SettingsFile = "sasteam_settings.json";
        private GameSettings settings = new GameSettings();

        /// <summary>Общие настройки игры (звук, графика, подсказки). Одни и те же для всех сохранений.</summary>
        public GameSettings Settings => settings;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            Rng = new System.Random(DateTime.Now.Millisecond ^ (int)Time.time);
            LoadConfig();
            settings = SaveSystem.Load<GameSettings>(SettingsFile) ?? new GameSettings();
            BuildLoadingUi();
            Application.targetFrameRate = 60;
        }

        private void Start()
        {
            ApplySettings();
            if (config == null)
            {
                Debug.LogError("[GameManager] Не найден GameConfig в Resources. Запустите меню SasTeam → Собрать проект.");
                return;
            }
            if (Save != null)
            {
                GameEvents.RaiseGameLoaded();
            }
        }

        /// <summary>Загрузить конфигурацию из Resources.</summary>
        private void LoadConfig()
        {
            if (config != null) return;
            config = Resources.Load<GameConfig>("GameConfig");
            if (config == null)
            {
                config = ScriptableObject.CreateInstance<GameConfig>();
                config.name = "GameConfig (временный)";
                Debug.LogWarning("[GameManager] GameConfig не найден — используются значения по умолчанию.");
            }
        }

        // ========================= СОХРАНЕНИЯ =========================

        /// <summary>Начать новую игру.</summary>
        public void NewGame()
        {
            Save = new GameSave();
            Save.Settings = settings;
            Save.Student = null;
            Save.WaitingNewcomer = null;
            Save.Graduated = new List<FighterProfile>();
            Save.News = new List<NewsArticle>();
            Save.Contracts = new List<ContractData>();
            Save.Leagues = new List<LeagueState>();
            ActiveContract = null;
            Save.IntroShown = false;
            Save.Progress.UnlockedTrainings = new List<string> { "Pads", "Sparring", "HeavyBag" };
            SaveGame();
            GameEvents.RaiseNewGameStarted();
            LoadScene(config.GymScene, OnGymLoaded);
        }

        /// <summary>Продолжить игру.</summary>
        public void ContinueGame()
        {
            if (!LoadGame())
            {
                NewGame();
                return;
            }
            LoadScene(config.GymScene, OnGymLoaded);
        }

        /// <summary>Загрузить сохранение.</summary>
        public bool LoadGame()
        {
            GameSave loaded = SaveSystem.Load<GameSave>(config.SaveFileName);
            if (loaded == null)
            {
                Debug.LogWarning("[GameManager] Сохранение не найдено.");
                return false;
            }
            Save = loaded;
            Save.Settings = settings;
            if (Save.Progress == null) Save.Progress = new PlayerProgress();
            if (Save.Progress.UnlockedTrainings == null || Save.Progress.UnlockedTrainings.Count == 0)
                Save.Progress.UnlockedTrainings = new List<string> { "Pads", "Sparring", "HeavyBag" };
            if (Save.News == null) Save.News = new List<NewsArticle>();
            if (Save.Leagues == null) Save.Leagues = new List<LeagueState>();
            if (Save.Graduated == null) Save.Graduated = new List<FighterProfile>();
            WaitingNewcomer = Save.WaitingNewcomer;
            // Активный контракт не хранится отдельно: восстанавливаем его по идентификатору.
            ActiveContract = null;
            if (!string.IsNullOrEmpty(Save.Progress.ActiveContractId))
            {
                ActiveContract = Save.Contracts.Find(c => c.Id == Save.Progress.ActiveContractId);
            }
            GameEvents.RaiseGameLoaded();
            return true;
        }

        /// <summary>Сохранить игру.</summary>
        public void SaveGame()
        {
            if (Save == null) return;
            Save.WaitingNewcomer = WaitingNewcomer;
            Save.Version = "1.0";
            if (SaveSystem.Save(Save, config.SaveFileName))
                GameEvents.RaiseGameSaved();
        }

        /// <summary>Удалить сохранение.</summary>
        public void DeleteSave()
        {
            SaveSystem.Delete(config.SaveFileName);
            Save = null;
        }

        // ========================= СЦЕНЫ =========================

        private void OnGymLoaded()
        {
            state = GameState.Gym;
            if (Student == null) EnsureWaitingNewcomer();
            GymSceneController gym = FindObjectOfType<GymSceneController>();
            if (gym != null) gym.OnSceneReady();
        }

        /// <summary>Создать новичка, который ждёт в зале.</summary>
        public void EnsureWaitingNewcomer()
        {
            if (WaitingNewcomer != null) return;
            WaitingNewcomer = NameGenerator.GenerateNewcomer(Rng);
            SaveGame();
        }

        /// <summary>Назначить активный контракт (или снять его, передав null).</summary>
        public void SetActiveContract(ContractData contract)
        {
            ActiveContract = contract;
            Save.Progress.ActiveContractId = contract != null ? contract.Id : "";
            Save.Progress.ContractIndex = 0;
            SaveGame();
        }

        /// <summary>Взять новичка в ученики.</summary>
        public void TakeNewcomer()
        {
            if (WaitingNewcomer == null) EnsureWaitingNewcomer();
            Save.Student = WaitingNewcomer;
            WaitingNewcomer = null;
            SaveGame();
            GameEvents.RaiseStudentChanged();
        }

        /// <summary>Сменить состояние игры.</summary>
        public void SetState(GameState newState)
        {
            state = newState;
        }

        /// <summary>Заблокировать/разблокировать управление тренером.</summary>
        public void SetControlLocked(bool locked)
        {
            ControlLocked = locked;
        }

        /// <summary>Открыть/закрыть компьютер.</summary>
        public void SetComputerOpen(bool open)
        {
            IsComputerOpen = open;
            if (open) GameEvents.RaiseComputerOpened();
            else GameEvents.RaiseComputerClosed();
        }

        /// <summary>Пауза.</summary>
        public void SetPaused(bool paused)
        {
            IsPaused = paused;
            Time.timeScale = paused ? 0f : 1f;
            GameEvents.RaisePauseChanged();
        }

        /// <summary>Загрузить сцену с экраном загрузки.</summary>
        public void LoadScene(string sceneName, Action onLoaded = null)
        {
            StartCoroutine(LoadSceneRoutine(sceneName, onLoaded));
        }

        private IEnumerator LoadSceneRoutine(string sceneName, Action onLoaded)
        {
            state = GameState.Loading;
            ShowLoading(true, "Загрузка...");
            yield return null;
            AsyncOperation op = SceneManager.LoadSceneAsync(sceneName);
            if (op == null)
            {
                Debug.LogError("[GameManager] Сцена не найдена: " + sceneName);
                ShowLoading(false);
                yield break;
            }
            op.allowSceneActivation = false;
            while (op.progress < 0.9f)
            {
                if (loadingSlider != null) loadingSlider.value = Mathf.Clamp01(op.progress / 0.9f);
                yield return null;
            }
            op.allowSceneActivation = true;
            while (!op.isDone) yield return null;
            yield return new WaitForEndOfFrame();
            ShowLoading(false);
            onLoaded?.Invoke();
        }

        // ========================= ИНТЕРФЕЙС ЗАГРУЗКИ =========================

        private void BuildLoadingUi()
        {
            if (loadingCanvas != null) return;
            GameObject canvasGo = new GameObject("LoadingCanvas");
            canvasGo.transform.SetParent(transform);
            loadingCanvas = canvasGo.AddComponent<Canvas>();
            loadingCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            loadingCanvas.sortingOrder = 2000;
            canvasGo.AddComponent<UnityEngine.UI.GraphicRaycaster>();

            UnityEngine.UI.Image bg = new GameObject("Background").AddComponent<UnityEngine.UI.Image>();
            bg.transform.SetParent(canvasGo.transform, false);
            bg.color = new Color(0.02f, 0.02f, 0.03f, 1f);
            RectTransform bgRect = bg.rectTransform;
            bgRect.anchorMin = Vector2.zero;
            bgRect.anchorMax = Vector2.one;
            bgRect.offsetMin = Vector2.zero;
            bgRect.offsetMax = Vector2.zero;

            loadingText = new GameObject("LoadingText").AddComponent<TextMeshProUGUI>();
            loadingText.transform.SetParent(canvasGo.transform, false);
            loadingText.font = UiKit.DefaultFont;
            loadingText.fontSize = 32;
            loadingText.alignment = TextAlignmentOptions.Center;
            loadingText.text = "Загрузка...";
            RectTransform textRect = loadingText.rectTransform;
            textRect.anchorMin = new Vector2(0.5f, 0.35f);
            textRect.anchorMax = new Vector2(0.5f, 0.35f);
            textRect.sizeDelta = new Vector2(600f, 60f);
            textRect.anchoredPosition = Vector2.zero;

            GameObject sliderGo = new GameObject("Slider");
            sliderGo.transform.SetParent(canvasGo.transform, false);
            loadingSlider = sliderGo.AddComponent<UnityEngine.UI.Slider>();
            RectTransform sliderRect = sliderGo.GetComponent<RectTransform>();
            sliderRect.anchorMin = new Vector2(0.2f, 0.28f);
            sliderRect.anchorMax = new Vector2(0.8f, 0.28f);
            sliderRect.sizeDelta = new Vector2(0f, 24f);

            GameObject fillGo = new GameObject("Fill");
            fillGo.transform.SetParent(sliderGo.transform, false);
            UnityEngine.UI.Image fillImage = fillGo.AddComponent<UnityEngine.UI.Image>();
            fillImage.color = new Color(0.85f, 0.1f, 0.1f);
            RectTransform fillRect = fillGo.GetComponent<RectTransform>();
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.offsetMin = Vector2.zero;
            fillRect.offsetMax = Vector2.zero;
            loadingSlider.fillRect = fillRect;
            loadingSlider.value = 0f;

            loadingCanvas.gameObject.SetActive(false);
        }

        private void ShowLoading(bool show, string text = "Загрузка...")
        {
            if (loadingCanvas == null) return;
            loadingCanvas.gameObject.SetActive(show);
            if (loadingText != null) loadingText.text = text;
            if (loadingSlider != null) loadingSlider.value = 0f;
        }

        // ========================= НАСТРОЙКИ =========================

        /// <summary>Применить настройки графики и звука.</summary>
        public void ApplySettings()
        {
            GameSettings s = settings;
            AudioManager.Instance?.SetMusicVolume(s.MusicVolume);
            AudioManager.Instance?.SetSfxVolume(s.SfxVolume);
            AudioManager.Instance?.SetDialogueVolume(s.DialogueVolume);
            ApplyQuality(s.QualityIndex);
            Screen.fullScreen = s.Fullscreen;
        }

        /// <summary>Установить уровень качества.</summary>
        public void ApplyQuality(int index)
        {
            int count = QualitySettings.names.Length;
            int clamped = Mathf.Clamp(index, 0, Mathf.Max(0, count - 1));
            QualitySettings.SetQualityLevel(clamped, true);
        }

        /// <summary>Сохранить настройки.</summary>
        public void SetSettings(GameSettings newSettings)
        {
            settings = newSettings ?? new GameSettings();
            if (Save != null) Save.Settings = settings;
            ApplySettings();
            SaveSystem.Save(settings, SettingsFile);
            if (Save != null) SaveGame();
        }

        // ========================= ПРОГРЕСС =========================

        /// <summary>Добавить деньги.</summary>
        public void AddMoney(int amount)
        {
            if (Save == null) return;
            Save.Progress.Money = Mathf.Max(0, Save.Progress.Money + amount);
            GameEvents.RaiseMoneyChanged();
        }

        /// <summary>Добавить популярность.</summary>
        public void AddPopularity(int amount)
        {
            if (Save == null) return;
            Save.Progress.Popularity = Mathf.Clamp(Save.Progress.Popularity + amount, 0, 100);
            GameEvents.RaisePopularityChanged();
        }

        /// <summary>Следующий день.</summary>
        public void AdvanceDay()
        {
            if (Save == null) return;
            Save.Progress.Day++;
            GameEvents.RaiseDayAdvanced();
            SaveGame();
        }

        /// <summary>Открыть новую тренировку, если набрано достаточно побед.</summary>
        public void UnlockTrainingsByWins()
        {
            if (Save == null || config == null) return;
            int wins = Save.Progress.Wins;
            foreach (TrainingData t in config.Trainings)
            {
                if (wins >= t.UnlockWins && !Save.Progress.UnlockedTrainings.Contains(t.Id))
                {
                    Save.Progress.UnlockedTrainings.Add(t.Id);
                    Debug.Log("[GameManager] Открыта тренировка: " + TrainingNames.Get(t.Type));
                }
            }
        }

        /// <summary>Проверить, открыта ли тренировка.</summary>
        public bool IsTrainingUnlocked(string id)
        {
            return Save != null && Save.Progress.UnlockedTrainings.Contains(id);
        }

        /// <summary>Обучить ученика: применить результат тренировки.</summary>
        public void ApplyTrainingResult(TrainingResult result)
        {
            if (Student == null || result == null) return;
            for (int i = 0; i < result.Gains.Length && i < 6; i++)
            {
                if (result.Gains[i] != 0) Student.Stats.Add((StatType)i, result.Gains[i]);
            }
            Save.TotalTrainings++;
            GameEvents.RaiseStatsChanged();
            GameEvents.RaiseTrainingCompleted();
            SaveGame();
        }

        /// <summary>Завершить бой: обновить рекорды, деньги, популярность.</summary>
        public void RegisterFightResult(bool playerWon, string method, int round, int views, bool isTitle)
        {
            if (Student == null) return;
            Save.TotalFights++;
            if (playerWon)
            {
                Student.Wins++;
                Save.Progress.Wins++;
                if (method == "НО") { Student.Knockouts++; Save.Progress.KnockoutWins++; }
                else if (method == "ТКО") Save.Progress.TechnicalWins++;
                else Save.Progress.DecisionWins++;
                AddPopularity(isTitle ? 25 : 10);
                AddMoney(isTitle ? 20000 : 2000 + Save.Progress.Wins * 200);
            }
            else
            {
                Student.Losses++;
                Save.Progress.Losses++;
                AddPopularity(2);
                AddMoney(400);
            }
            UnlockTrainingsByWins();
            AdvanceDay();
            GameEvents.RaiseStudentChanged();
            GameEvents.RaiseMoneyChanged();
            GameEvents.RaisePopularityChanged();
        }

        /// <summary>Закончить чемпионат: ученик уходит, появляется новый цикл.</summary>
        public void GraduateStudent()
        {
            if (Student == null) return;
            Student.IsGraduated = true;
            Student.IsChampion = true;
            Save.Graduated.Add(Student);
            Save.HallOfFame.Add(Student.FullName);
            Save.Progress.GraduatedCount++;
            Save.Progress.TitleFightsWon++;
            Save.Student = null;
            WaitingNewcomer = null;
            Save.ChampionCycleActive = false;
            SaveGame();
            GameEvents.RaiseStudentChanged();
        }

        /// <summary>Выйти из игры.</summary>
        public void QuitGame()
        {
            SaveGame();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
