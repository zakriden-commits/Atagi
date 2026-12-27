using System.Collections.Generic;
using TMPro;
using UnityEngine;
using SasTeam.Core;
using SasTeam.Data;
using SasTeam.UI;

namespace SasTeam.Tutorial
{
    /// <summary>
    /// Подсказки первого запуска. Каждая подсказка показывается один раз для каждого элемента интерфейса или механики.
    /// Подсказку можно закрыть, отключить все сразу или включить снова в настройках.
    /// </summary>
    public class TutorialManager : MonoBehaviour
    {
        public static TutorialManager Instance { get; private set; }

        /// <summary>Каталог подсказок: идентификатор → (заголовок, текст).</summary>
        private static readonly Dictionary<string, (string title, string text)> Catalog = new Dictionary<string, (string, string)>
        {
            { "move", ("Перемещение", "WASD — ходить по залу, мышь — осмотреться. Shift — идти быстрее.") },
            { "interact", ("Взаимодействие", "Подойдите к предмету, над которым появилась подсказка, и нажмите E.") },
            { "pc_desktop", ("Компьютер тренера", "На рабочем столе три ярлыка. Esc закрывает окно, а из рабочего стола компьютер выключается.") },
            { "pc_newcomers", ("Новички", "Здесь анкета пришедшего. Чтобы взять его в ученики, нажмите «Взять в ученики». Пока у вас есть ученик, набор закрыт.") },
            { "newcomer_take", ("Набор", "После нажатия начнётся короткая сцена знакомства. Ученик станет вашим, и вы сможете тренировать его.") },
            { "pc_fighter", ("Мой боец", "Здесь профиль ученика: характеристики, рекорды и история боёв. Тренировки повышают характеристики.") },
            { "pc_world", ("Мир бокса", "Вкладки: новости с реальными кадрами, лиги и рейтинги, эфиры и уведомления с контрактами.") },
            { "world_broadcasts", ("Эфиры", "Счётчики просмотров обновляются в реальном времени. Чем громче бой, тем выше популярность.") },
            { "world_offers", ("Контракты", "Контракт на 1, 2 или 3 боя. Слабые лиги иногда предлагают соперника из другой весовой категории и намного сильнее вашего бойца. Внимательно смотрите рейтинг.") },
            { "training_board", ("Журнал тренировок", "Выберите упражнение из открытых. Новые открываются за каждые две победы.") },
            { "train_Pads", ("Лапы", "LMB — левая лапа, RMB — правая, LMB и RMB вместе — апперкот. Между позициями 0,5 секунды. Тренер держит лапы.") },
            { "train_Sparring", ("Спарринг", "В течение минуты бейте LMB и RMB. Q и E — уклоны влево и вправо. Качество зависит от вашей защиты и скорости.") },
            { "train_HeavyBag", ("Тяжёлый мешок", "Нажмите «Старт» или Space — ученик сам бьёт мешок одну минуту. Силу задаёт сила удара и выносливость.") },
            { "train_JumpRope", ("Скакалка", "Нажимайте Space в такт ритму. Ошибки сбивают ритм. Скакалка развивает выносливость и скорость.") },
            { "train_Defense", ("Защита", "Q и E — уклоны, Space — блок. Жмите в такт подсказке. Тренирует защиту и технику.") },
            { "train_Running", ("Бег", "Зажмите Shift и бегите по дорожке в такт. Бег развивает выносливость.") },
            { "train_Strength", ("Силовая", "Жмите LMB в такт полосе нагрузки. Силовая повышает силу удара.") },
            { "train_Default", ("Тренировка", "Следуйте подсказкам на экране. Esc прерывает упражнение.") },
            { "fight_advice", ("Советы угла", "Вы в углу. Клавиши 1–7 — советы. Совет помогает, если подходит к ситуации: усталость соперника, его частые удары, открытый корпус. Ждите перезарядки.") },
            { "fight_round", ("Раунд", "Три раунда по минуте. Счёт судей решает бой, если нокаута нет.") },
            { "news_photo", ("Кадры", "Фото в новостях сделаны прямо во время боя: удар, нокдаун, объятия.") },
            { "wall_memory", ("Стена памяти", "Здесь висят фото ваших выпускников-чемпионов. Фото появляется навсегда после победы в титульном бою.") },
            { "pause", ("Пауза", "Esc открывает меню паузы: настройки, подсказки и выход в главное меню.") }
        };

        private readonly Queue<string> queue = new Queue<string>();
        private Canvas canvas;
        private RectTransform card;
        private TextMeshProUGUI titleText;
        private TextMeshProUGUI bodyText;
        private string currentId = "";
        private float autoHideLeft;

        private void Awake()
        {
            Instance = this;
            BuildUi();
            card.gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            if (currentId == "") return;
            if (autoHideLeft > 0f)
            {
                autoHideLeft -= Time.unscaledDeltaTime;
                if (autoHideLeft <= 0f) CloseCurrent();
            }
        }

        /// <summary>Показать подсказку, если она ещё не показывалась и подсказки включены.</summary>
        public void Hint(string id)
        {
            if (string.IsNullOrEmpty(id) || !Catalog.ContainsKey(id)) return;
            if (GameManager.Instance == null || GameManager.Instance.Save == null) return;
            GameSave save = GameManager.Instance.Save;
            if (!save.Settings.ShowHints) return;
            if (save.Progress.SeenTutorials.Contains(id) || queue.Contains(id) || currentId == id) return;
            queue.Enqueue(id);
            if (currentId == "") ShowNext();
        }

        /// <summary>Подсказка, которая ещё не показана, поставлена в очередь.</summary>
        public bool IsPending(string id) => queue.Contains(id) || currentId == id;

        /// <summary>Закрыть текущую подсказку и показать следующую из очереди.</summary>
        public void CloseCurrent()
        {
            if (currentId != "" && GameManager.Instance != null && GameManager.Instance.Save != null)
            {
                List<string> seen = GameManager.Instance.Save.Progress.SeenTutorials;
                if (!seen.Contains(currentId)) seen.Add(currentId);
                GameManager.Instance.SaveGame();
            }
            currentId = "";
            card.gameObject.SetActive(false);
            ShowNext();
        }

        /// <summary>Отключить все подсказки до включения в настройках.</summary>
        public void DisableAll()
        {
            queue.Clear();
            CloseCurrent();
            if (GameManager.Instance != null)
            {
                GameSettings settings = GameManager.Instance.Settings;
                settings.ShowHints = false;
                GameManager.Instance.SetSettings(settings);
            }
        }

        /// <summary>Включить подсказки снова: все они будут показаны заново.</summary>
        public void EnableAll()
        {
            if (GameManager.Instance == null) return;
            GameSettings settings = GameManager.Instance.Settings;
            settings.ShowHints = true;
            GameManager.Instance.SetSettings(settings);
            if (GameManager.Instance.Save != null) GameManager.Instance.Save.Progress.SeenTutorials.Clear();
            if (GameManager.Instance.Save != null) GameManager.Instance.SaveGame();
        }

        /// <summary>Полный список подсказок (для отображения в настройках).</summary>
        public static int CatalogSize => Catalog.Count;

        private void ShowNext()
        {
            while (queue.Count > 0)
            {
                string id = queue.Dequeue();
                if (GameManager.Instance == null || GameManager.Instance.Save == null) return;
                if (!GameManager.Instance.Save.Settings.ShowHints) return;
                if (GameManager.Instance.Save.Progress.SeenTutorials.Contains(id)) continue;
                currentId = id;
                titleText.text = Catalog[id].title;
                bodyText.text = Catalog[id].text;
                card.gameObject.SetActive(true);
                autoHideLeft = 14f;
                GameEvents.RaiseHintsChanged();
                return;
            }
        }

        private void BuildUi()
        {
            canvas = UiKit.CreateCanvas("TutorialCanvas", 500);
            card = UiKit.Place(canvas.transform, "HintCard", UiKit.Panel, new Vector2(1f, 0f), new Vector2(640f, 210f), new Vector2(-340f, 160f));
            UiKit.Place(card, "Accent", UiKit.Red, new Vector2(0f, 0f), new Vector2(8f, 210f), new Vector2(4f, 105f));
            titleText = UiKit.LabelAt(card, "Title", "", 30f, UiKit.Gold, TextAlignmentOptions.TopLeft, new Vector2(0.5f, 1f), new Vector2(600f, 44f), new Vector2(0f, -22f));
            titleText.fontStyle = FontStyles.Bold;
            bodyText = UiKit.Paragraph(card, "Body", "", 22f, UiKit.White, new Vector2(0.5f, 1f), new Vector2(600f, 110f), new Vector2(0f, -70f));
            bodyText.alignment = TextAlignmentOptions.TopLeft;
            UiKit.ButtonAt(card, "Ok", "Понятно", CloseCurrent, new Vector2(1f, 0f), new Vector2(170f, 46f), new Vector2(-16f, 14f), UiKit.Red, 22);
            UiKit.ButtonAt(card, "SkipAll", "Не показывать", DisableAll, new Vector2(0f, 0f), new Vector2(220f, 46f), new Vector2(16f, 14f), UiKit.PanelLight, 20);
        }
    }
}
