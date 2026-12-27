using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using SasTeam.Characters;
using SasTeam.Core;
using SasTeam.Data;
using SasTeam.Cutscene;

namespace SasTeam.Gym
{
    /// <summary>
    /// Менеджер тренировок: переводит тренера и ученика на станцию, запускает упражнение,
    /// переводит качество в прирост характеристик и сохраняет результат.
    /// </summary>
    public class TrainingManager : MonoBehaviour
    {
        public static TrainingManager Instance { get; private set; }

        /// <summary>Тренировка завершена (с итогом).</summary>
        public event Action<TrainingResult> Finished;

        /// <summary>Тренировка выполняется сейчас.</summary>
        public bool IsRunning { get; private set; }

        private TrainerController trainer;
        private CharacterRig studentRig;
        private CharacterMover studentMover;
        private PunchingBag bag;
        private Transform bagStand;
        private GameObject[] pads = new GameObject[3];
        private TrainingHud hud;
        private bool abortRequested;
        private TrainingContext currentCtx;

        /// <summary>Множитель прироста за одно качественное упражнение.</summary>
        private const float GainScale = 0.8f;

        private void Awake()
        {
            Instance = this;
            hud = new TrainingHud();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>Привязать оборудование сцены.</summary>
        public void Setup(TrainerController trainerController, GameObject[] padObjects, PunchingBag punchingBag, Transform bagStandPoint)
        {
            trainer = trainerController;
            pads = padObjects ?? new GameObject[3];
            bag = punchingBag;
            bagStand = bagStandPoint;
        }

        /// <summary>Привязать ученика, который выполняет упражнение.</summary>
        public void SetStudent(CharacterRig student, CharacterMover mover)
        {
            studentRig = student;
            studentMover = mover;
        }

        /// <summary>Запустить тренировку на станции.</summary>
        public void Begin(TrainingType type, Transform trainerSpot, Transform studentSpot)
        {
            if (IsRunning || studentRig == null || trainer == null) return;
            StartCoroutine(Session(type, trainerSpot, studentSpot));
        }

        private void Update()
        {
            if (IsRunning && Input.GetKeyDown(KeyCode.Escape))
            {
                abortRequested = true;
                if (currentCtx != null) currentCtx.Abort = true;
            }
        }

        private IEnumerator Session(TrainingType type, Transform trainerSpot, Transform studentSpot)
        {
            IsRunning = true;
            abortRequested = false;
            trainer.SetInputBlocked(true);
            TrainingData data = FindData(type);
            float duration = data != null && data.Duration > 0f ? data.Duration : 60f;

            yield return trainer.GlideTo(trainerSpot.position, trainerSpot.rotation, 0.8f);
            if (studentMover != null)
            {
                studentMover.MoveTo(studentSpot.position, 2.2f, 0.3f);
                yield return CutsceneDirector.WaitUntil(() => studentMover.HasArrived, 12f);
            }
            if (type == TrainingType.HeavyBag && bagStand != null && studentMover != null)
            {
                studentRig.LookAtImmediate(bagStand.position);
            }
            else
            {
                studentRig.LookAtImmediate(trainer.transform.position);
            }

            var ctx = new TrainingContext
            {
                Trainer = trainer.GetComponent<CharacterRig>(),
                Student = studentRig,
                StudentStats = GameManager.Instance.Student.Stats,
                StudentMover = studentMover,
                Bag = bag,
                BagStand = bagStand,
                Pads = pads,
                Hud = hud,
                Duration = duration,
                Rng = GameManager.Instance.Rng,
                Abort = false
            };

            currentCtx = ctx;
            hud.Show(TrainingNames.Get(type), TrainingNames.Description(type));
            hud.ShowStart(true);
            ApplyTutorialForTraining(type);
            float waited = 0f;
            while (!hud.StartRequested && waited < 40f && !abortRequested)
            {
                if (Input.GetKeyDown(KeyCode.Space)) break;
                waited += Time.deltaTime;
                yield return null;
            }
            hud.ShowStart(false);
            if (abortRequested) ctx.Abort = true;

            // Обратный отсчёт.
            for (int c = 3; c > 0 && !ctx.Abort; c--)
            {
                hud.SetFeedback(c.ToString(), FeedbackColor());
                yield return new WaitForSeconds(0.8f);
            }
            hud.SetFeedback("", FeedbackColor());

            var res = new TrainingRunResult();
            yield return RunRoutine(type, ctx, res);
            abortRequested = false;

            ApplyAndReport(type, data, res, duration);
            yield return CutsceneDirector.WaitUntil(() => Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Escape) || Input.GetMouseButtonDown(0), 8f);
            hud.HideResult();
            hud.SetVisible(false);
            currentCtx = null;
            foreach (GameObject pad in pads)
            {
                if (pad != null) pad.SetActive(false);
            }
            trainer.SetInputBlocked(false);
            IsRunning = false;
        }

        private IEnumerator RunRoutine(TrainingType type, TrainingContext ctx, TrainingRunResult res)
        {
            switch (type)
            {
                case TrainingType.Pads:
                    yield return TrainingRoutines.Pads(ctx, res);
                    break;
                case TrainingType.Sparring:
                    yield return TrainingRoutines.Sparring(ctx, res);
                    break;
                case TrainingType.HeavyBag:
                    yield return TrainingRoutines.HeavyBag(ctx, res);
                    break;
                case TrainingType.JumpRope:
                    yield return TrainingRoutines.Rhythm(ctx, res, "Скакалка: нажимайте ПРОБЕЛ в такт метроному", new[] { KeyCode.Space }, 110f);
                    break;
                case TrainingType.Defense:
                    yield return TrainingRoutines.Rhythm(ctx, res, "Защита: уклон Q или E — по стрелке в такт", new[] { KeyCode.Q, KeyCode.E }, 90f);
                    break;
                case TrainingType.Running:
                    yield return TrainingRoutines.Rhythm(ctx, res, "Бег: ПРОБЕЛ в такт — держите темп", new[] { KeyCode.Space }, 150f);
                    break;
                default:
                    yield return TrainingRoutines.Rhythm(ctx, res, "Силовая: ПРОБЕЛ на каждый толчок", new[] { KeyCode.Space }, 80f);
                    break;
            }
        }

        /// <summary>Пересчёт качества в прирост характеристик и сохранение.</summary>
        private void ApplyAndReport(TrainingType type, TrainingData data, TrainingRunResult res, float duration)
        {
            int[] weights = data != null && data.StatWeights != null && data.StatWeights.Length >= 6 ? data.StatWeights : DefaultWeights(type);
            var gains = new int[6];
            float quality = Mathf.Clamp01(res.Quality);
            for (int i = 0; i < 6; i++)
            {
                gains[i] = Mathf.RoundToInt(weights[i] * quality * GainScale);
            }

            int main = 0;
            for (int i = 1; i < 6; i++)
            {
                if (weights[i] > weights[main]) main = i;
            }

            var result = new TrainingResult
            {
                Type = type,
                Stat = (StatType)main,
                Amount = gains[main],
                Duration = duration,
                Quality = quality,
                Gains = gains
            };
            GameManager.Instance.ApplyTrainingResult(result);

            var lines = new List<string>();
            for (int i = 0; i < 6; i++)
            {
                if (gains[i] > 0) lines.Add(StatNames.Get((StatType)i) + " +" + gains[i]);
            }
            string gainText = lines.Count > 0 ? string.Join("   ", lines) : "прироста нет — попробуйте ещё раз";
            hud.ShowResult(
                "<size=44><color=#F2BF40>Итог: " + TrainingNames.Get(type) + "</color></size>\n" +
                "Качество выполнения: " + Mathf.RoundToInt(quality * 100f) + "%\n" +
                "Действий: " + res.Actions + "\n\n" +
                "<b>" + gainText + "</b>\n\n" +
                "Нажмите ПРОБЕЛ, чтобы продолжить");
            Finished?.Invoke(result);
        }

        private static TrainingData FindData(TrainingType type)
        {
            if (GameManager.Instance == null || GameManager.Instance.Config == null) return null;
            foreach (TrainingData t in GameManager.Instance.Config.Trainings)
            {
                if (t != null && t.Type == type) return t;
            }
            return null;
        }

        /// <summary>Веса характеристик по умолчанию (порядок StatType).</summary>
        public static int[] DefaultWeights(TrainingType type)
        {
            switch (type)
            {
                case TrainingType.Pads: return new[] { 3, 2, 0, 0, 2, 2 };
                case TrainingType.Sparring: return new[] { 0, 3, 0, 3, 2, 1 };
                case TrainingType.HeavyBag: return new[] { 3, 0, 2, 0, 0, 3 };
                case TrainingType.JumpRope: return new[] { 0, 2, 3, 0, 1, 0 };
                case TrainingType.Defense: return new[] { 0, 1, 0, 3, 3, 0 };
                case TrainingType.Running: return new[] { 0, 1, 3, 0, 0, 0 };
                default: return new[] { 3, 0, 2, 0, 0, 0 };
            }
        }

        private static Color FeedbackColor() => new Color(1f, 0.85f, 0.3f);

        private static void ApplyTutorialForTraining(TrainingType type)
        {
            SasTeam.Tutorial.TutorialManager.Instance?.Hint("train_" + type);
        }
    }
}
