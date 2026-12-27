using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using SasTeam.Characters;
using SasTeam.Computer;
using SasTeam.Core;
using SasTeam.Cutscene;
using SasTeam.Data;
using SasTeam.Fight;
using SasTeam.Tutorial;
using SasTeam.UI;

namespace SasTeam.Gym
{
    /// <summary>
    /// Контроллер зала SasTeam: появление тренера и учеников, станции тренировок, компьютер, стена памяти,
    /// журнал тренировок, вызов на бой и приход новичков.
    /// Якоря (пустые объекты) расставляет сборщик сцены, имена фиксированы в <see cref="Names"/>.
    /// </summary>
    public class GymSceneController : MonoBehaviour
    {
        public static GymSceneController Instance { get; private set; }

        /// <summary>Имена якорей и интерактивных объектов сцены зала.</summary>
        public static class Names
        {
            public const string SpawnTrainer = "Spawn_Trainer";
            public const string SpawnStudent = "Spawn_Student";
            public const string SpawnNewcomer = "Spawn_Newcomer";
            public const string Door = "Spawn_Door";
            public const string Exit = "Exit_Gym";
            public const string Station = "Station_";
            public const string BagStation = "Station_HeavyBag";
            public const string PadLeft = "Pad_Left";
            public const string PadRight = "Pad_Right";
            public const string PadUppercut = "Pad_Uppercut";
            public const string InteractPc = "Interact_PC";
            public const string InteractBoard = "Interact_Board";
            public const string InteractWall = "Interact_Wall";
            public const string WallFrame = "Wall_Frame_";
            public const int WallFrames = 8;
        }

        private bool ready;
        private bool busy;
        private bool panelOpen;
        private CharacterRig trainerRig;
        private CharacterRig studentRig;
        private CharacterMover studentMover;
        private CharacterRig newcomerRig;
        private CharacterMover newcomerMover;
        private Transform spawnTrainer;
        private Transform spawnStudent;
        private Transform spawnNewcomer;
        private Transform door;
        private Transform exit;
        private Transform bagStation;
        private PunchingBag bag;
        private GameObject[] pads = new GameObject[3];
        private Canvas panelCanvas;
        private RectTransform panel;

        private void Awake()
        {
            Instance = this;
            if (ComputerController.Instance == null) new GameObject("[Computer]").AddComponent<ComputerController>();
            if (TrainingManager.Instance == null) new GameObject("[Training]").AddComponent<TrainingManager>();
            if (PauseMenu.Instance == null) PauseMenu.Ensure();
            panelCanvas = UiKit.CreateCanvas("GymPanelCanvas", 150);
            panel = UiKit.Place(panelCanvas.transform, "Panel", UiKit.Panel, new Vector2(0.5f, 0.5f), new Vector2(1080f, 760f), Vector2.zero);
            panelCanvas.gameObject.SetActive(false);
        }

        private void Start()
        {
            if (!ready) OnSceneReady();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>Вызывается после загрузки сцены зала. Повторные вызовы игнорируются.</summary>
        public void OnSceneReady()
        {
            if (ready) return;
            GameManager g = GameManager.Instance;
            if (g.Save == null) g.NewGame();
            ready = true;
            GameSave save = g.Save;

            ResolveAnchors();
            bool arrival = save.Progress.NewcomerArrivalPending && save.Student == null;
            SpawnTrainer();
            SpawnPeople(save, arrival);
            ConnectInteractables();
            ConnectComputer();
            FillWall();

            TrainingManager.Instance.Setup(trainerRig.GetComponent<TrainerController>(), pads, bag, bagStation);
            if (studentRig != null) TrainingManager.Instance.SetStudent(studentRig, studentMover);
            AudioManager.Instance?.PlayMusic(AudioManager.Slots.MusicGym);
            TutorialManager.Instance?.Hint("move");
            TutorialManager.Instance?.Hint("interact");

            if (arrival)
            {
                save.Progress.NewcomerArrivalPending = false;
                g.SaveGame();
                busy = true;
                CutsceneDirector.Get().Run(StoryScripts.NewcomerArrival(newcomerRig, newcomerMover, spawnNewcomer.position), () => busy = false, true);
            }
            else if (save.Progress.FightCallPending && g.ActiveContract != null && save.Student != null)
            {
                StartFightCall();
            }
        }

        // ------------------------- Сборка сцены -------------------------

        private void ResolveAnchors()
        {
            spawnTrainer = FindAnchor(Names.SpawnTrainer);
            spawnStudent = FindAnchor(Names.SpawnStudent);
            spawnNewcomer = FindAnchor(Names.SpawnNewcomer);
            door = FindAnchor(Names.Door);
            exit = FindAnchor(Names.Exit);
            bagStation = FindAnchor(Names.BagStation);
            bag = FindObjectOfType<PunchingBag>();
            pads[0] = GameObject.Find(Names.PadLeft);
            pads[1] = GameObject.Find(Names.PadRight);
            pads[2] = GameObject.Find(Names.PadUppercut);
        }

        private static Transform FindAnchor(string name)
        {
            GameObject go = GameObject.Find(name);
            if (go == null)
            {
                Debug.LogError("[Зал] Не найден якорь сцены: " + name + ". Пересоберите сцену через меню SasTeam → Собрать проект.");
                return null;
            }
            return go.transform;
        }

        private void SpawnTrainer()
        {
            GameConfig config = GameManager.Instance.Config;
            trainerRig = CharacterFactory.Spawn(config.TrainerPrefab, "Trainer", spawnTrainer.position, spawnTrainer.eulerAngles.y, NameGenerator.TrainerAppearance());
            if (trainerRig != null && trainerRig.GetComponent<TrainerController>() == null)
            {
                Debug.LogError("[Зал] На префабе тренера нет TrainerController.");
            }
        }

        private void SpawnPeople(GameSave save, bool arrival)
        {
            GameConfig config = GameManager.Instance.Config;
            if (save.Student != null)
            {
                studentRig = CharacterFactory.Spawn(config.StudentPrefab, "Student", spawnStudent.position, spawnStudent.eulerAngles.y, save.Student.Appearance);
                studentMover = studentRig != null ? studentRig.GetComponent<CharacterMover>() : null;
            }
            else if (GameManager.Instance.WaitingNewcomer != null)
            {
                Transform from = arrival ? door : spawnNewcomer;
                newcomerRig = CharacterFactory.Spawn(config.StudentPrefab, "Newcomer", from.position, from.eulerAngles.y, GameManager.Instance.WaitingNewcomer.Appearance);
                newcomerMover = newcomerRig != null ? newcomerRig.GetComponent<CharacterMover>() : null;
                if (!arrival) newcomerRig.LookAtImmediate(spawnTrainer.position);
                studentRig = null;
            }
        }

        private void ConnectInteractables()
        {
            Bind(Names.InteractPc, () =>
            {
                if (!busy && !panelOpen) ComputerController.Instance.Open();
            });
            Bind(Names.InteractBoard, OpenTrainingBoard);
            Bind(Names.InteractWall, OpenWall);
        }

        private static void Bind(string id, Action action)
        {
            Interactable i = Interactable.Find(id);
            if (i == null)
            {
                Debug.LogError("[Зал] Не найден интерактивный объект: " + id);
                return;
            }
            i.Used += () => action();
        }

        private void ConnectComputer()
        {
            ComputerController.Instance.TakeRequested += OnTakeRequested;
            ComputerController.Instance.ContractAccepted += OnContractAccepted;
        }

        /// <summary>Заполнить стену памяти фото выпускников-чемпионов.</summary>
        private void FillWall()
        {
            List<FighterProfile> graduated = GameManager.Instance.Save.Graduated;
            for (int i = 0; i < Names.WallFrames; i++)
            {
                GameObject frame = GameObject.Find(Names.WallFrame + i);
                if (frame == null) continue;
                Renderer r = frame.GetComponent<Renderer>();
                if (r == null || i >= graduated.Count) continue;
                Sprite sp = PhotoCapture.SpriteFromPath(graduated[i].PhotoPath);
                if (sp != null) r.material.mainTexture = sp.texture;
            }
        }

        // ------------------------- Тренировки -------------------------

        /// <summary>Открыть журнал тренировок с открытыми упражнениями.</summary>
        private void OpenTrainingBoard()
        {
            if (busy || panelOpen || TrainingManager.Instance.IsRunning) return;
            TutorialManager.Instance?.Hint("training_board");
            OpenPanel();
            GameSave save = GameManager.Instance.Save;
            UiKit.LabelAt(panel, "Title", "Журнал тренировок", 40f, UiKit.Gold, TMPro.TextAlignmentOptions.Center, new Vector2(0.5f, 1f), new Vector2(1000f, 60f), new Vector2(0f, -40f)).fontStyle = FontStyles.Bold;

            if (save.Student == null)
            {
                UiKit.Paragraph(panel, "Info", "Сначала возьмите ученика. Тренировки проводятся только с учеником.", 26f, UiKit.Grey, new Vector2(0.5f, 1f), new Vector2(960f, 60f), new Vector2(0f, -110f));
            }

            List<TrainingType> open = GetUnlockedTypes(save);
            int wins = save.Progress.Wins;
            for (int i = 0; i < open.Count; i++)
            {
                TrainingType type = open[i];
                float y = -180f - i * 92f;
                UiKit.ButtonAt(panel, "T_" + type, TrainingNames.Get(type), () => StartTraining(type), new Vector2(0.5f, 1f), new Vector2(300f, 74f), new Vector2(-300f, y), UiKit.Red, 26);
                UiKit.Paragraph(panel, "D_" + type, TrainingNames.Description(type), 21f, UiKit.White, new Vector2(0.5f, 1f), new Vector2(560f, 74f), new Vector2(200f, y));
            }

            int nextAt = NextUnlockWins(wins);
            string nextText = nextAt < 0 ? "Все упражнения открыты." : "Следующее упражнение откроется через " + (nextAt - wins) + " побед (всего побед: " + wins + ").";
            UiKit.Paragraph(panel, "Next", nextText, 22f, UiKit.Gold, new Vector2(0.5f, 0f), new Vector2(960f, 50f), new Vector2(0f, 90f));
            UiKit.ButtonAt(panel, "Close", "Закрыть", ClosePanel, new Vector2(0.5f, 0f), new Vector2(280f, 60f), new Vector2(0f, 20f), UiKit.PanelLight, 26);
        }

        private static List<TrainingType> GetUnlockedTypes(GameSave save)
        {
            var list = new List<TrainingType>();
            foreach (string id in save.Progress.UnlockedTrainings)
            {
                if (Enum.TryParse(id, out TrainingType type) && !list.Contains(type)) list.Add(type);
            }
            list.Sort();
            return list;
        }

        private static int NextUnlockWins(int wins)
        {
            int best = -1;
            foreach (TrainingData t in GameManager.Instance.Config.Trainings)
            {
                if (t == null || t.UnlockWins <= wins) continue;
                if (best < 0 || t.UnlockWins < best) best = t.UnlockWins;
            }
            return best;
        }

        /// <summary>Запустить упражнение на станции. Тренер и ученик переходят на свои места сами.</summary>
        private void StartTraining(TrainingType type)
        {
            ClosePanel();
            if (GameManager.Instance.Save.Student == null)
            {
                SubtitleManager.Instance?.Show("Сначала возьмите ученика.", 3f);
                return;
            }
            GameObject station = GameObject.Find(Names.Station + type);
            if (station == null)
            {
                Debug.LogError("[Зал] Нет станции для тренировки: " + type);
                return;
            }
            Transform trainerSpot = station.transform.Find("Trainer") ?? station.transform;
            Transform studentSpot = station.transform.Find("Student") ?? station.transform;
            TrainingManager.Instance.Begin(type, trainerSpot, studentSpot);
        }

        // ------------------------- Панели -------------------------

        private void OpenPanel()
        {
            panelOpen = true;
            for (int i = panel.childCount - 1; i >= 0; i--) Destroy(panel.GetChild(i).gameObject);
            panelCanvas.gameObject.SetActive(true);
            TrainerController.Instance?.SetInputBlocked(true);
            TrainerController.Instance?.SetCursorLocked(false);
        }

        private void ClosePanel()
        {
            if (!panelOpen) return;
            panelOpen = false;
            panelCanvas.gameObject.SetActive(false);
            TrainerController.Instance?.SetInputBlocked(false);
            TrainerController.Instance?.SetCursorLocked(true);
        }

        /// <summary>Стена памяти: фото выпускников с именами.</summary>
        private void OpenWall()
        {
            if (busy || panelOpen) return;
            TutorialManager.Instance?.Hint("wall_memory");
            OpenPanel();
            UiKit.LabelAt(panel, "Title", "Стена памяти", 40f, UiKit.Gold, TMPro.TextAlignmentOptions.Center, new Vector2(0.5f, 1f), new Vector2(1000f, 60f), new Vector2(0f, -40f)).fontStyle = FontStyles.Bold;
            List<FighterProfile> graduated = GameManager.Instance.Save.Graduated;
            if (graduated.Count == 0)
            {
                UiKit.Paragraph(panel, "Empty", "Стена пока пуста. Здесь появятся фото чемпионов, которых вы вывели на вершину.", 28f, UiKit.Grey, new Vector2(0.5f, 0.5f), new Vector2(900f, 120f), new Vector2(0f, 0f));
            }
            for (int i = 0; i < graduated.Count && i < 6; i++)
            {
                float x = -360f + (i % 3) * 360f;
                float y = 130f - (i / 3) * 330f;
                Sprite sp = PhotoCapture.SpriteFromPath(graduated[i].PhotoPath);
                UiKit.ImageAt(panel, "Photo" + i, sp != null ? sp : UiKit.PlaceholderSprite(), new Vector2(0.5f, 0.5f), new Vector2(300f, 240f), new Vector2(x, y), Color.white);
                UiKit.LabelAt(panel, "Name" + i, graduated[i].FullName, 24f, UiKit.White, TMPro.TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), new Vector2(320f, 40f), new Vector2(x, y - 150f));
            }
            UiKit.ButtonAt(panel, "Close", "Закрыть", ClosePanel, new Vector2(0.5f, 0f), new Vector2(280f, 60f), new Vector2(0f, 20f), UiKit.PanelLight, 26);
        }

        // ------------------------- Сюжетные ветки -------------------------

        private StoryCast MakeCast()
        {
            return new StoryCast
            {
                Trainer = trainerRig,
                Student = studentRig,
                StudentMover = studentMover,
                StudentName = GameManager.Instance.Save.Student != null ? GameManager.Instance.Save.Student.ShortName : "Ученик"
            };
        }

        /// <summary>Игрок взял новичка: знакомство и переход его в ученики.</summary>
        private void OnTakeRequested(FighterProfile newcomer)
        {
            if (busy || GameManager.Instance.Save.Student != null || newcomerRig == null) return;
            GameManager.Instance.TakeNewcomer();
            busy = true;
            studentRig = newcomerRig;
            studentMover = newcomerMover;
            newcomerRig = null;
            newcomerMover = null;
            studentRig.name = "Student";
            TrainingManager.Instance.SetStudent(studentRig, studentMover);
            Vector3 meet = spawnTrainer.position + spawnTrainer.forward * 1.5f;
            CutsceneDirector.Get().Run(StoryScripts.Recruitment(MakeCast(), meet), () => busy = false, true);
        }

        /// <summary>Игрок принял контракт: вызов на бой и отъезд в самолёт.</summary>
        private void OnContractAccepted(ContractData contract)
        {
            GameSave save = GameManager.Instance.Save;
            save.Progress.FightCallPending = true;
            GameManager.Instance.SaveGame();
            StartFightCall();
        }

        /// <summary>Запустить вызов на бой по активному контракту.</summary>
        private void StartFightCall()
        {
            GameManager g = GameManager.Instance;
            ContractData contract = g.ActiveContract;
            if (busy || contract == null || g.Save.Student == null || contract.Opponents.Count == 0) return;
            busy = true;
            g.Save.Progress.FightCallPending = false;
            g.SaveGame();

            int index = Mathf.Clamp(g.Save.Progress.ContractIndex, 0, contract.Opponents.Count - 1);
            FightSession.Reset();
            FightSession.Active = true;
            FightSession.Contract = contract;
            FightSession.FightIndex = index;
            FightSession.Opponent = contract.Opponents[index];
            FightSession.IsTitle = contract.IsTitleFight && index == contract.FightsCount - 1;
            FightSession.LeagueId = contract.LeagueId;
            FightSession.LeagueName = contract.LeagueName;
            FightSession.LeagueTier = WorldSimulation.FindLeague(g.Config, contract.LeagueId)?.Tier ?? 5;

            StoryCast cast = MakeCast();
            Vector3 bagPoint = bagStation != null ? bagStation.position : spawnStudent.position;
            Vector3 bagFacing = bagStation != null ? bagStation.position + bagStation.forward : spawnTrainer.position;
            CutsceneDirector.Get().Run(FightCallRoutine(cast, bagPoint, bagFacing), LoadAirplaneToFight, true);
        }

        private System.Collections.IEnumerator FightCallRoutine(StoryCast cast, Vector3 bagPoint, Vector3 bagFacing)
        {
            yield return StoryScripts.FightCall(cast, bagPoint, bagFacing);
            yield return StoryScripts.LeaveGym(cast, exit != null ? exit.position : spawnTrainer.position);
        }

        private void LoadAirplaneToFight()
        {
            GameManager g = GameManager.Instance;
            SceneFlow.Destination = g.Config.ArenaScene;
            SceneFlow.Reason = "fight";
            g.LoadScene(g.Config.AirplaneScene);
        }

        // ------------------------- Ввод -------------------------

        private void Update()
        {
            if (!ready || busy || panelOpen) return;
            if (PauseMenu.Instance != null && (PauseMenu.Instance.IsOpen || PauseMenu.Instance.JustClosed)) return;
            if (Input.GetKeyDown(KeyCode.Escape) && !ComputerController.Instance.IsOpen && !ComputerController.Instance.JustClosed && !TrainingManager.Instance.IsRunning)
            {
                PauseMenu.Instance?.Open();
            }
        }

        /// <summary>Очистить статические подписки (вызывается при уходе со сцены).</summary>
        private void OnDisable()
        {
            if (ComputerController.Instance != null)
            {
                ComputerController.Instance.TakeRequested -= OnTakeRequested;
                ComputerController.Instance.ContractAccepted -= OnContractAccepted;
            }
        }
    }
}
