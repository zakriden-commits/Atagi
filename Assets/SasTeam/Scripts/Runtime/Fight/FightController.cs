using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using SasTeam.Characters;
using SasTeam.Core;
using SasTeam.Cutscene;
using SasTeam.Data;
using SasTeam.Tutorial;
using SasTeam.UI;
using SasTeam.World;

namespace SasTeam.Fight
{
    /// <summary>
    /// Контроллер боя на арене: выход бойцов, три раунда по минуте, советы угла, визуализация событий,
    /// фото ключевых моментов, итог боя, объятия или поражение, контракт, новости, пояс и возврат домой.
    /// </summary>
    public class FightController : MonoBehaviour
    {
        public static FightController Instance { get; private set; }

        /// <summary>Имена якорей арены.</summary>
        public static class Names
        {
            public const string RingCenter = "Ring_Center";
            public const string CornerStudent = "Corner_Student";
            public const string CornerOpponent = "Corner_Opponent";
            public const string CornerTrainer = "Corner_Trainer";
            public const string RingEntry = "Ring_Entry";
            public const string Stands = "Crowd_Rows";
            public const string Spots = "Arena_Spots";
            public const string Screen = "Arena_Screen";
        }

        private const float RoundRest = 3f;

        private FightEngine engine;
        private FightHud hud;
        private StoryCast cast;
        private CharacterRig student;
        private CharacterRig opponent;
        private CharacterRig trainer;
        private Vector3 ringCenter;
        private Vector3 ringEntry;
        private ContractData contract;
        private LeagueData league;
        private FighterProfile studentProfile;
        private FighterProfile opponentProfile;
        private readonly Dictionary<string, int> shotCounts = new Dictionary<string, int>();
        private int dodgeSide;
        private bool started;

        private void Awake()
        {
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Start()
        {
            StartCoroutine(FightRoutine());
        }

        private void Update()
        {
            if (engine == null || hud == null) return;
            if (engine.RoundActive && !engine.Finished)
            {
                for (int i = 0; i < FightHud.AdviceKeys.Length; i++)
                {
                    if (Input.GetKeyDown(KeyCode.Alpha1 + i) || Input.GetKeyDown(KeyCode.Keypad1 + i))
                    {
                        OnAdviceChosen(FightHud.AdviceKeys[i]);
                    }
                }
            }
            if (Input.GetKeyDown(KeyCode.Escape) && PauseMenu.Instance != null) PauseMenu.Instance.Open();
            hud.Refresh(engine, FightEngine.RoundSeconds - engine.RoundTime, "Раунд " + Mathf.Min(engine.Round, FightEngine.RoundCount), engine.AdviceCooldownLeft);
        }

        // ------------------------- Ход боя -------------------------

        private IEnumerator FightRoutine()
        {
            GameManager g = GameManager.Instance;
            while (g == null || g.Config == null) yield return null;
            GameConfig config = g.Config;
            EnsureSession(config);

            contract = FightSession.Contract;
            league = WorldSimulation.FindLeague(config, FightSession.LeagueId);
            studentProfile = g.Save.Student;
            opponentProfile = FightSession.Opponent;
            ringCenter = AnchorPos(Names.RingCenter, Vector3.zero);
            ringEntry = AnchorPos(Names.RingEntry, ringCenter + Vector3.back * 6f);

            int viewers = ArenaSetup.Apply(config, league, AnchorTransform(Names.Stands), AnchorTransform(Names.Spots), AnchorGo(Names.Screen));
            SpawnFighters(config);
            if (Camera.main != null && Camera.main.GetComponent<CameraShake>() == null) Camera.main.gameObject.AddComponent<CameraShake>();

            hud = new FightHud(OnAdviceChosen);
            hud.SetNames(studentProfile.ShortName, opponentProfile.ShortName);
            engine = new FightEngine(studentProfile, opponentProfile, g.Rng);
            started = true;

            AudioManager.Instance?.PlayMusic(AudioManager.Slots.MusicArena);
            AudioManager.Instance?.PlaySfx(AudioManager.Slots.CrowdCheer, 0.8f);
            CameraDirector.Show("CamRing");
            string leagueName = league != null ? league.Name : FightSession.LeagueName;
            hud.Announce(leagueName + " · зрителей: " + viewers, 3f);
            yield return Wait(3f);
            hud.Announce(studentProfile.ShortName + " против " + opponentProfile.ShortName, 3f);
            TutorialManager.Instance?.Hint("fight_round");
            yield return Wait(3f);
            CameraDirector.Show("CamCorner");
            TutorialManager.Instance?.Hint("fight_advice");

            for (int round = 1; round <= FightEngine.RoundCount; round++)
            {
                engine.StartRound();
                AudioManager.Instance?.PlaySfx(AudioManager.Slots.Bell);
                hud.Announce("Раунд " + round, 2f);
                yield return Wait(2f);
                while (engine.RoundActive && !engine.Finished)
                {
                    List<FightEvent> events = engine.Tick();
                    Visualize(events);
                    if (engine.Finished) break;
                    yield return Wait(FightEngine.TickSeconds);
                }
                if (engine.Finished) break;
                if (round < FightEngine.RoundCount) yield return Wait(RoundRest);
            }

            FightResult result = engine.Result ?? new FightResult { WinnerIndex = 1, Method = "РЕШ", Round = FightEngine.RoundCount };
            FightSession.Result = result;
            hud.Announce(result.PlayerWon ? "Победа!" : "Поражение", 4f);
            yield return Wait(2.5f);
            hud.SetVisible(false);
            yield return PostFight(result, config);
        }

        /// <summary>Подготовить сессию боя при прямом запуске сцены (без контракта).</summary>
        private void EnsureSession(GameConfig config)
        {
            GameManager g = GameManager.Instance;
            if (g.Save.Student == null) g.Save.Student = NameGenerator.GenerateNewcomer(g.Rng);
            if (FightSession.Opponent != null) return;
            FightSession.Active = true;
            FightSession.LeagueId = config.Leagues.Count > 0 ? config.Leagues[config.Leagues.Count - 1].Id : "regional";
            FightSession.LeagueName = "Тренировочный бой";
            FightSession.LeagueTier = 5;
            FightSession.Opponent = NameGenerator.GenerateOpponent(g.Rng, FightSession.LeagueId, 60, false);
        }

        private IEnumerator Wait(float seconds)
        {
            float t = 0f;
            while (t < seconds)
            {
                if (!GameManager.Instance.IsPaused) t += Time.deltaTime;
                yield return null;
            }
        }

        private void OnAdviceChosen(AdviceEffect effect)
        {
            if (engine == null || !engine.RoundActive || engine.Finished) return;
            var events = new List<FightEvent>();
            float cooldown = engine.GiveAdvice(effect, events);
            if (cooldown <= 0f)
            {
                hud.Feedback("Совет сейчас недоступен: подождите перезарядку", UiKit.Grey);
                return;
            }
            Visualize(events);
            hud.Log("Совет: " + AdviceEffectNames.Get(effect));
        }

        // ------------------------- Визуализация -------------------------

        private void Visualize(List<FightEvent> events)
        {
            foreach (FightEvent e in events)
            {
                if (!string.IsNullOrEmpty(e.Text)) hud.Log(e.Text);
                CharacterRig attacker = RigFor(e.Attacker);
                CharacterRig defender = RigFor(e.Defender);
                switch (e.Type)
                {
                    case FightEventType.Punch:
                        attacker?.Play(PunchAnim(e.Punch), 0.45f);
                        defender?.Play(AnimNames.Hit, 0.4f);
                        AudioManager.Instance?.PlaySfx(e.Damage >= 6f ? AudioManager.Slots.PunchHeavy : AudioManager.Slots.PunchLight);
                        if (e.Damage >= 6f) CameraShake.Play(0.06f, 0.25f);
                        if (e.KeyMoment) StartCoroutine(SnapshotRoutine("Удар"));
                        break;
                    case FightEventType.Block:
                        attacker?.Play(PunchAnim(e.Punch), 0.35f);
                        defender?.Play(AnimNames.Block, 0.4f);
                        AudioManager.Instance?.PlaySfx(AudioManager.Slots.PunchMiss, 0.6f);
                        break;
                    case FightEventType.Dodge:
                        attacker?.Play(PunchAnim(e.Punch), 0.35f);
                        dodgeSide = 1 - dodgeSide;
                        defender?.Play(dodgeSide == 0 ? AnimNames.DodgeLeft : AnimNames.DodgeRight, 0.4f);
                        break;
                    case FightEventType.Miss:
                        attacker?.Play(PunchAnim(e.Punch), 0.35f);
                        AudioManager.Instance?.PlaySfx(AudioManager.Slots.PunchMiss, 0.6f);
                        break;
                    case FightEventType.Knockdown:
                        defender?.Play(AnimNames.Knockdown, 2.6f);
                        AudioManager.Instance?.PlaySfx(AudioManager.Slots.Knockdown);
                        AudioManager.Instance?.PlaySfx(AudioManager.Slots.CrowdGasp, 0.7f);
                        CameraShake.Play(0.12f, 0.4f);
                        hud.Announce("Нокдаун!", 2f);
                        StartCoroutine(SnapshotRoutine("Нокдаун"));
                        break;
                    case FightEventType.GetUp:
                        defender?.Play(AnimNames.GetUp, 1.6f);
                        break;
                    case FightEventType.KnockOut:
                        defender?.Play(AnimNames.Knockdown, 4f);
                        AudioManager.Instance?.PlaySfx(AudioManager.Slots.Bell);
                        hud.Announce("НОКАУТ!", 4f);
                        CameraShake.Play(0.18f, 0.6f);
                        StartCoroutine(SnapshotRoutine("Нокаут"));
                        break;
                    case FightEventType.RefStop:
                        hud.Announce("Рефери останавливает бой", 3f);
                        break;
                    case FightEventType.RoundEnd:
                        AudioManager.Instance?.PlaySfx(AudioManager.Slots.Bell);
                        hud.Announce(e.Text, 2f);
                        break;
                    case FightEventType.AdviceApplied:
                        hud.Feedback("Ученик принял совет", UiKit.Green);
                        break;
                    case FightEventType.AdviceWrong:
                        hud.Feedback("Ученик растерялся от совета", UiKit.Red);
                        break;
                    case FightEventType.Count:
                        break;
                }
            }
        }

        private CharacterRig RigFor(int index)
        {
            if (index == 0) return student;
            if (index == 1) return opponent;
            return null;
        }

        private static string PunchAnim(PunchKind kind)
        {
            switch (kind)
            {
                case PunchKind.Right: return AnimNames.PunchRight;
                case PunchKind.Hook: return AnimNames.HookLeft;
                case PunchKind.Body: return AnimNames.PunchLeft;
                case PunchKind.Uppercut: return AnimNames.Uppercut;
                default: return AnimNames.PunchLeft;
            }
        }

        /// <summary>Ключевой кадр из игры: снимок камеры сохраняется в файл и попадает в новости.</summary>
        private IEnumerator SnapshotRoutine(string kind)
        {
            int limit = kind == "Удар" ? 3 : 1;
            shotCounts.TryGetValue(kind, out int count);
            if (count >= limit) yield break;
            shotCounts[kind] = count + 1;
            string path = null;
            yield return CutsceneDirector.Snapshot(kind, p => path = p);
            if (!string.IsNullOrEmpty(path)) FightSession.AddShot(kind, path);
        }

        // ------------------------- После боя -------------------------

        private IEnumerator PostFight(FightResult result, GameConfig config)
        {
            GameManager g = GameManager.Instance;
            GameSave save = g.Save;
            bool won = result.PlayerWon;
            bool isTitle = FightSession.IsTitle;
            string method = result.Method;
            int day = save.Progress.Day;
            string leagueId = FightSession.LeagueId;
            bool knockout = method == "НО" || method == "ТКО";

            cast = new StoryCast
            {
                Trainer = trainer,
                Student = student,
                StudentMover = student != null ? student.GetComponent<CharacterMover>() : null,
                StudentName = studentProfile.ShortName
            };

            CameraDirector.Show("CamRing");
            hud.SetVisible(false);
            if (won)
            {
                yield return StoryScripts.WinHug(cast, ringEntry, () => StartCoroutine(SnapshotRoutine("Объятия")));
            }
            else
            {
                yield return StoryScripts.LossScene(cast, method, () => StartCoroutine(SnapshotRoutine("Поражение")));
            }

            int views = NewsGenerator.FightViews(config, save, leagueId, knockout, isTitle);
            studentProfile.History.Add(new FightHistoryEntry
            {
                OpponentName = opponentProfile.FullName,
                OpponentId = opponentProfile.Id,
                Result = won ? "Победа" : "Поражение",
                Method = method,
                Round = result.Round,
                LeagueId = leagueId,
                Day = day,
                IsTitle = isTitle,
                Views = views
            });
            g.RegisterFightResult(won, method, result.Round, views, isTitle);
            WorldSimulation.ApplyPlayerRank(save, won);

            if (contract != null)
            {
                save.Progress.ContractIndex++;
                bool ended = !won || save.Progress.ContractIndex >= contract.FightsCount;
                if (ended)
                {
                    g.SetActiveContract(null);
                    save.Progress.FightCallPending = false;
                }
                else
                {
                    save.Progress.FightCallPending = true;
                }
                g.SaveGame();
            }

            List<NewsArticle> articles = NewsGenerator.AfterFight(config, save, studentProfile, opponentProfile, result, views, isTitle);
            NewsGenerator.Push(save, articles);
            if (WorldSimulation.TryPromote(config, save, out LeagueData newLeague))
            {
                save.Progress.CurrentLeagueId = newLeague.Id;
                NewsGenerator.Push(save, new List<NewsArticle> { NewsGenerator.WorldArticle(config, save, g.Rng) });
            }
            g.SaveGame();

            if (won && isTitle)
            {
                yield return StoryScripts.Championship(cast, path =>
                {
                    if (!string.IsNullOrEmpty(path)) studentProfile.PhotoPath = path;
                });
                g.GraduateStudent();
                save.Progress.NewcomerArrivalPending = true;
                g.SaveGame();
            }

            FightSession.Active = false;
            SceneFlow.Destination = config.GymScene;
            SceneFlow.Reason = "home";
            g.LoadScene(config.AirplaneScene);
        }

        // ------------------------- Бойцы и якоря -------------------------

        private void SpawnFighters(GameConfig config)
        {
            Vector3 cornerStudent = AnchorPos(Names.CornerStudent, ringCenter + new Vector3(-3f, 0f, -3f));
            Vector3 cornerOpponent = AnchorPos(Names.CornerOpponent, ringCenter + new Vector3(3f, 0f, 3f));
            Vector3 cornerTrainer = AnchorPos(Names.CornerTrainer, cornerStudent + Vector3.back * 1.5f);

            student = CharacterFactory.Spawn(config.StudentPrefab, "Student", cornerStudent, FaceYaw(cornerStudent, ringCenter), studentProfile.Appearance);
            opponent = CharacterFactory.Spawn(config.OpponentPrefab, "Opponent", cornerOpponent, FaceYaw(cornerOpponent, ringCenter), opponentProfile.Appearance);
            trainer = CharacterFactory.Spawn(config.TrainerPrefab, "Trainer", cornerTrainer, FaceYaw(cornerTrainer, ringCenter), NameGenerator.TrainerAppearance());
            if (trainer != null)
            {
                // Тренер в бою не управляется игроком: отключаем его контроллер ввода и физику персонажа.
                TrainerController tc = trainer.GetComponent<TrainerController>();
                if (tc != null) tc.enabled = false;
                CharacterController cc = trainer.GetComponent<CharacterController>();
                if (cc != null) cc.enabled = false;
            }
        }

        private static float FaceYaw(Vector3 from, Vector3 to)
        {
            Vector3 d = to - from;
            d.y = 0f;
            return d.sqrMagnitude < 0.0001f ? 0f : Quaternion.LookRotation(d.normalized, Vector3.up).eulerAngles.y;
        }

        private static GameObject AnchorGo(string name) => GameObject.Find(name);

        private static Transform AnchorTransform(string name)
        {
            GameObject go = GameObject.Find(name);
            return go != null ? go.transform : null;
        }

        private static Vector3 AnchorPos(string name, Vector3 fallback)
        {
            GameObject go = GameObject.Find(name);
            return go != null ? go.transform.position : fallback;
        }
    }
}
