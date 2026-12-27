using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using SasTeam.Core;
using SasTeam.Data;
using SasTeam.Gym;
using SasTeam.Tutorial;
using SasTeam.UI;

namespace SasTeam.Computer
{
    /// <summary>
    /// Компьютер тренера: рабочий стол с тремя ярлыками и окна приложений.
    /// «Новички» — анкета пришедшего, «Мой боец» — профиль ученика, «Мир бокса» — новости, лиги, эфиры и контракты.
    /// </summary>
    public class ComputerController : MonoBehaviour
    {
        public static ComputerController Instance { get; private set; }

        /// <summary>Игрок нажал «Взять в ученики» в анкете.</summary>
        public event Action<FighterProfile> TakeRequested;

        /// <summary>Игрок принял контракт в «Мир бокса».</summary>
        public event Action<ContractData> ContractAccepted;

        private Canvas canvas;
        private RectTransform windowLayer;
        private RectTransform windowFrame;
        private TextMeshProUGUI windowTitle;
        private RectTransform windowContent;
        private RectTransform badge;
        private TextMeshProUGUI badgeText;
        private WorldApp world;
        private string openedApp = "";
        private bool isOpen;

        private void Awake()
        {
            Instance = this;
            BuildUi();
            canvas.gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>Открыт ли компьютер сейчас.</summary>
        public bool IsOpen => isOpen;

        private int closedFrame = -1;

        /// <summary>Компьютер закрыт в этом кадре (Esc не должен открыть меню паузы).</summary>
        public bool JustClosed => closedFrame == Time.frameCount;

        /// <summary>Открыть компьютер (рабочий стол).</summary>
        public void Open()
        {
            if (isOpen) return;
            isOpen = true;
            canvas.gameObject.SetActive(true);
            GameManager.Instance.SetComputerOpen(true);
            TrainerController.Instance?.SetCursorLocked(false);
            CloseWindow();
            RefreshBadge();
            TutorialManager.Instance?.Hint("pc_desktop");
        }

        /// <summary>Закрыть компьютер и вернуть управление тренеру.</summary>
        public void Close()
        {
            if (!isOpen) return;
            isOpen = false;
            closedFrame = Time.frameCount;
            canvas.gameObject.SetActive(false);
            GameManager.Instance.SetComputerOpen(false);
            TrainerController.Instance?.SetCursorLocked(true);
        }

        private void Update()
        {
            if (!isOpen) return;
            world?.Tick(Time.deltaTime);
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (openedApp != "") CloseWindow();
                else Close();
            }
        }

        /// <summary>Обновить значок непрочитанных предложений.</summary>
        public void RefreshBadge()
        {
            int offers = 0;
            if (GameManager.Instance.Save != null)
            {
                foreach (ContractData c in GameManager.Instance.Save.Contracts)
                {
                    if (!c.Accepted && !c.Declined) offers++;
                }
            }
            badge.gameObject.SetActive(offers > 0);
            badgeText.text = offers.ToString();
        }

        // ------------------------- Построение интерфейса -------------------------

        private void BuildUi()
        {
            canvas = UiKit.CreateCanvas("ComputerCanvas", 300);
            Transform root = canvas.transform;

            // Рабочий стол: чёрный фон с красной полосой и логотипом.
            RectTransform desktop = UiKit.Box(root, "Desktop", new Color(0.02f, 0.02f, 0.03f, 0.97f));
            desktop.gameObject.GetComponent<Image>().raycastTarget = true;
            UiKit.Place(desktop, "Stripe", UiKit.Red, new Vector2(0.5f, 0.5f), new Vector2(1920f, 6f), new Vector2(0f, -300f));
            UiKit.LabelAt(desktop, "Logo", "SasTeam", 110, UiKit.White, TextAlignmentOptions.Center, new Vector2(0.5f, 1f), new Vector2(900f, 150f), new Vector2(0f, -150f)).fontStyle = FontStyles.Bold;
            UiKit.LabelAt(desktop, "Subtitle", "Рабочий стол тренера", 30, UiKit.Grey, TextAlignmentOptions.Center, new Vector2(0.5f, 1f), new Vector2(900f, 40f), new Vector2(0f, -240f));

            CreateIcon(desktop, "Новички", "Анкеты пришедших новичков", 0, () => OpenApp("newcomers"));
            CreateIcon(desktop, "Мой боец", "Профиль и история ученика", 1, () => OpenApp("fighter"));
            CreateIcon(desktop, "Мир бокса", "Новости, лиги, эфиры, контракты", 2, () => OpenApp("world"));

            badge = UiKit.Place(desktop, "Badge", UiKit.Red, new Vector2(0.5f, 0.5f), new Vector2(46f, 46f), new Vector2(330f, 110f));
            badgeText = UiKit.LabelAt(badge, "Count", "0", 26, UiKit.White, TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), new Vector2(46f, 46f), Vector2.zero);

            UiKit.ButtonAt(desktop, "CloseDesktop", "Выключить", Close, new Vector2(1f, 0f), new Vector2(240f, 60f), new Vector2(-150f, 50f), UiKit.PanelLight, 26);

            // Окна приложений.
            windowLayer = UiKit.Box(root, "WindowLayer", new Color(0, 0, 0, 0.55f));
            windowLayer.gameObject.GetComponent<Image>().raycastTarget = true;
            windowFrame = UiKit.Place(windowLayer, "Window", UiKit.Panel, new Vector2(0.5f, 0.5f), new Vector2(1440f, 880f), Vector2.zero);
            UiKit.Place(windowFrame, "TitleBar", UiKit.RedDark, new Vector2(0.5f, 1f), new Vector2(1440f, 64f), new Vector2(0f, -32f));
            windowTitle = UiKit.LabelAt(windowFrame, "Title", "", 32, UiKit.White, TextAlignmentOptions.Left, new Vector2(0.5f, 1f), new Vector2(1000f, 64f), new Vector2(-190f, -32f));
            windowTitle.fontStyle = FontStyles.Bold;
            UiKit.ButtonAt(windowFrame, "Back", "Назад", CloseWindow, new Vector2(1f, 1f), new Vector2(140f, 48f), new Vector2(-180f, -32f), UiKit.PanelLight, 24);
            UiKit.ButtonAt(windowFrame, "CloseWindow", "✕ Закрыть", CloseWindow, new Vector2(1f, 1f), new Vector2(160f, 48f), new Vector2(-30f, -32f), UiKit.Red, 24);
            windowContent = UiKit.Box(windowFrame, "Content", new Color(0, 0, 0, 0)).GetComponent<RectTransform>();
            windowContent.offsetMin = new Vector2(20f, 20f);
            windowContent.offsetMax = new Vector2(-20f, -80f);
            windowLayer.gameObject.SetActive(false);

            world = null;
        }

        private void CreateIcon(RectTransform parent, string title, string subtitle, int index, Action onClick)
        {
            float x = -560f + index * 560f;
            RectTransform tile = UiKit.Place(parent, "Icon_" + title, UiKit.PanelLight, new Vector2(0.5f, 0.5f), new Vector2(300f, 260f), new Vector2(x, -20f));
            UiKit.Place(tile, "Accent", index == 2 ? UiKit.Red : UiKit.Gold, new Vector2(0.5f, 1f), new Vector2(300f, 8f), new Vector2(0f, -4f));
            UiKit.LabelAt(tile, "Name", title, 40, UiKit.White, TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), new Vector2(280f, 60f), new Vector2(0f, 40f)).fontStyle = FontStyles.Bold;
            UiKit.Paragraph(tile, "Desc", subtitle, 22, UiKit.Grey, new Vector2(0.5f, 0.5f), new Vector2(260f, 80f), new Vector2(0f, -40f));
            Button btn = tile.gameObject.AddComponent<Button>();
            btn.targetGraphic = tile.GetComponent<Image>();
            ColorBlock cb = btn.colors;
            cb.highlightedColor = new Color(1.3f, 1.3f, 1.3f, 1f);
            btn.colors = cb;
            btn.onClick.AddListener(() => onClick());
        }

        /// <summary>Открыть окно приложения.</summary>
        private void OpenApp(string app)
        {
            openedApp = app;
            windowLayer.gameObject.SetActive(true);
            UiKit.Clear(windowContent);
            RefreshBadge();
            var s = GameManager.Instance.Save;
            if (s == null) return;

            switch (app)
            {
                case "newcomers":
                    windowTitle.text = "Новички";
                    NewcomerApp.Build(windowContent, s, GameManager.Instance.WaitingNewcomer, OnTake);
                    TutorialManager.Instance?.Hint("pc_newcomers");
                    break;
                case "fighter":
                    windowTitle.text = "Мой боец";
                    FighterApp.Build(windowContent, s);
                    TutorialManager.Instance?.Hint("pc_fighter");
                    break;
                default:
                    windowTitle.text = "Мир бокса";
                    world = new WorldApp(windowContent, s, OnAccept, OnDecline);
                    TutorialManager.Instance?.Hint("pc_world");
                    break;
            }
        }

        private void CloseWindow()
        {
            openedApp = "";
            world = null;
            if (windowLayer != null) windowLayer.gameObject.SetActive(false);
            if (windowContent != null) UiKit.Clear(windowContent);
            RefreshBadge();
        }

        private void OnTake(FighterProfile newcomer)
        {
            Close();
            TakeRequested?.Invoke(newcomer);
        }

        private void OnAccept(ContractData contract)
        {
            Close();
            ContractAccepted?.Invoke(contract);
        }

        private void OnDecline(ContractData contract)
        {
            contract.Declined = true;
            GameManager.Instance.SaveGame();
            RefreshBadge();
            if (openedApp == "world")
            {
                UiKit.Clear(windowContent);
                world = new WorldApp(windowContent, GameManager.Instance.Save, OnAccept, OnDecline);
            }
        }
    }
}
