using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using SasTeam.Characters;
using SasTeam.Data;

namespace SasTeam.Gym
{
    /// <summary>Общий контекст тренировки: персонажи, оборудование, интерфейс и время.</summary>
    public class TrainingContext
    {
        public CharacterRig Trainer;
        public CharacterRig Student;
        public FighterStats StudentStats;
        public CharacterMover StudentMover;
        public PunchingBag Bag;
        public Transform BagStand;
        public GameObject[] Pads;           // 0 — левая лапа, 1 — правая, 2 — апперкот
        public TrainingHud Hud;
        public float Duration;
        public System.Random Rng;
        public bool Abort;
    }

    /// <summary>Итог выполнения упражнения до пересчёта в прирост характеристик.</summary>
    public class TrainingRunResult
    {
        public float Quality;   // 0..1
        public int Actions;     // количество действий (ударов, слипов, прыжков)
    }

    /// <summary>
    /// Упражнения тренировок. Каждое — корутина, которая работает по вводу мышью и клавиатурой
    /// и заполняет TrainingRunResult. Прирост характеристик считает TrainingManager.
    /// </summary>
    public static class TrainingRoutines
    {
        // ------------------------- А) Лапы -------------------------

        /// <summary>Лапы: ЛКМ — левая, ПКМ — правая, ЛКМ+ПКМ вместе — апперкот. Позиции меняются не чаще раза в 0,5 с.</summary>
        public static IEnumerator Pads(TrainingContext ctx, TrainingRunResult res)
        {
            const float chordWindow = 0.12f;   // окно одновременного нажатия ЛКМ+ПКМ
            const float padDelay = 0.5f;       // задержка между позициями лап
            float t = 0f;
            float pendingLeft = -1f;
            float pendingRight = -1f;
            float lastCommit = -10f;
            int queued = -1;
            int hits = 0;
            float qualitySum = 0f;
            int activePad = -1;

            ctx.Hud.SetKeys("ЛКМ — левая лапа   •   ПКМ — правая лапа   •   ЛКМ+ПКМ — апперкот (лапа появляется раз в 0,5 с)");
            while (t < ctx.Duration && !ctx.Abort)
            {
                t += Time.deltaTime;
                if (Input.GetMouseButtonDown(0)) pendingLeft = t;
                if (Input.GetMouseButtonDown(1)) pendingRight = t;

                // Одновременное нажатие распознаём только внутри окна, одиночное — после него.
                if (pendingLeft >= 0f && pendingRight >= 0f && Mathf.Abs(pendingLeft - pendingRight) <= chordWindow)
                {
                    queued = 2;
                    pendingLeft = -1f;
                    pendingRight = -1f;
                }
                else
                {
                    if (pendingLeft >= 0f && t - pendingLeft >= chordWindow)
                    {
                        queued = 0;
                        pendingLeft = -1f;
                    }
                    if (pendingRight >= 0f && t - pendingRight >= chordWindow)
                    {
                        queued = 1;
                        pendingRight = -1f;
                    }
                }

                if (queued >= 0 && t - lastCommit >= padDelay)
                {
                    activePad = queued;
                    queued = -1;
                    lastCommit = t;
                    ShowPad(ctx, activePad);
                    float q = PadQuality(ctx.StudentStats, ctx.Rng, activePad);
                    qualitySum += q;
                    hits++;
                    string anim = activePad == 0 ? AnimNames.PunchLeft : (activePad == 1 ? AnimNames.PunchRight : AnimNames.Uppercut);
                    ctx.Student.Play(anim, 0.35f);
                    ctx.Hud.SetFeedback(q >= 0.7f ? "Чисто!" : (q >= 0.45f ? "Хорошо" : "Слабо"), q >= 0.7f ? FeedbackColors.Green : FeedbackColors.White);
                }
                else if (queued >= 0)
                {
                    ctx.Hud.SetFeedback("Ждём паузу между лапами...", FeedbackColors.Grey);
                }

                ctx.Hud.SetTimer(ctx.Duration - t);
                yield return null;
            }
            HideAllPads(ctx);
            res.Actions = hits;
            float average = hits > 0 ? qualitySum / hits : 0f;
            float participation = Mathf.Clamp01(hits / 35f);
            res.Quality = average * participation;
        }

        private static void ShowPad(TrainingContext ctx, int index)
        {
            for (int i = 0; i < ctx.Pads.Length; i++)
            {
                if (ctx.Pads[i] != null) ctx.Pads[i].SetActive(i == index);
            }
        }

        private static void HideAllPads(TrainingContext ctx)
        {
            foreach (GameObject pad in ctx.Pads)
            {
                if (pad != null) pad.SetActive(false);
            }
        }

        /// <summary>Качество удара по лапе: техника и скорость ученика плюс случайность.</summary>
        private static float PadQuality(FighterStats stats, System.Random rng, int pad)
        {
            float skill = (stats.Technique * 0.6f + stats.Speed * 0.4f) / 100f;
            float noise = ((float)rng.NextDouble() - 0.5f) * 0.3f;
            float difficulty = pad == 2 ? 0.12f : 0f;
            return Mathf.Clamp01(0.25f + skill * 0.7f + noise - difficulty);
        }

        // ------------------------- Б) Спарринг -------------------------

        /// <summary>Спарринг 1 минута: ЛКМ/ПКМ — ваши удары, Q/E — уклоны от ударов ученика.</summary>
        public static IEnumerator Sparring(TrainingContext ctx, TrainingRunResult res)
        {
            var incoming = new List<IncomingPunch>();
            float t = 0f;
            float nextAttack = 1.0f;
            int slipsOk = 0;
            int slipsTotal = 0;
            int coachThrown = 0;
            int coachLanded = 0;

            ctx.Hud.SetKeys("ЛКМ — левый удар   •   ПКМ — правый удар   •   Q — уклон влево (от правого)   •   E — уклон вправо (от левого)");
            while (t < ctx.Duration && !ctx.Abort)
            {
                t += Time.deltaTime;

                // Ученик атакует по таймеру.
                if (t >= nextAttack)
                {
                    var punch = new IncomingPunch { Impact = t + 0.9f, Spawn = t, FromRight = ctx.Rng.Next(2) == 0 };
                    incoming.Add(punch);
                    nextAttack = t + 1.1f + (float)ctx.Rng.NextDouble() * 0.5f;
                    ctx.Student.Play(punch.FromRight ? AnimNames.PunchRight : AnimNames.PunchLeft, 0.4f);
                    ctx.Hud.SetIncoming(punch.FromRight ? "Правый! уклон Q ←" : "→ Левый! уклон E");
                }

                // Уклон: нужная клавиша в окне от появления до попадания.
                bool slipLeft = Input.GetKeyDown(KeyCode.Q);
                bool slipRight = Input.GetKeyDown(KeyCode.E);
                if (slipLeft || slipRight)
                {
                    IncomingPunch target = null;
                    foreach (IncomingPunch p in incoming)
                    {
                        if (!p.Resolved && t >= p.Spawn && t <= p.Impact + 0.15f) { target = p; break; }
                    }
                    if (target != null)
                    {
                        target.Resolved = true;
                        slipsTotal++;
                        bool correct = (slipLeft && target.FromRight) || (slipRight && !target.FromRight);
                        if (correct)
                        {
                            slipsOk++;
                            ctx.Trainer.Play(slipLeft ? AnimNames.DodgeLeft : AnimNames.DodgeRight, 0.35f);
                            ctx.Hud.SetFeedback("Уклон!", FeedbackColors.Green);
                        }
                        else
                        {
                            ctx.Trainer.Play(AnimNames.Hit, 0.35f);
                            ctx.Hud.SetFeedback("Не тот уклон", FeedbackColors.Red);
                        }
                        ctx.Hud.SetIncoming("");
                    }
                }

                // Непарированные удары.
                foreach (IncomingPunch p in incoming)
                {
                    if (p.Resolved || t < p.Impact + 0.15f) continue;
                    p.Resolved = true;
                    slipsTotal++;
                    ctx.Trainer.Play(AnimNames.Hit, 0.35f);
                    ctx.Hud.SetFeedback("Пропущено", FeedbackColors.Red);
                    ctx.Hud.SetIncoming("");
                }
                incoming.RemoveAll(p => p.Resolved && t > p.Impact + 1f);

                // Ваши удары.
                bool leftPunch = Input.GetMouseButtonDown(0);
                bool rightPunch = Input.GetMouseButtonDown(1);
                if (leftPunch || rightPunch)
                {
                    coachThrown++;
                    ctx.Trainer.Play(leftPunch ? AnimNames.PunchLeft : AnimNames.PunchRight, 0.3f);
                    if (ctx.Rng.NextDouble() < 0.55)
                    {
                        coachLanded++;
                        ctx.Student.Play(AnimNames.Hit, 0.3f);
                    }
                    else
                    {
                        ctx.Student.Play(AnimNames.Block, 0.3f);
                    }
                }

                ctx.Hud.SetTimer(ctx.Duration - t);
                yield return null;
            }

            res.Actions = slipsTotal + coachThrown;
            float slipRate = slipsTotal > 0 ? slipsOk / (float)slipsTotal : 0f;
            float punchRate = coachThrown > 0 ? coachLanded / (float)coachThrown : 0f;
            float participation = Mathf.Clamp01(res.Actions / 30f);
            res.Quality = (0.6f * slipRate + 0.4f * punchRate) * participation;
            ctx.Hud.SetIncoming("");
        }

        private class IncomingPunch
        {
            public float Spawn;
            public float Impact;
            public bool FromRight;
            public bool Resolved;
        }

        // ------------------------- В) Боксёрская груша -------------------------

        /// <summary>Груша 1 минуту: ученик бьёт сам, тренер наблюдает. Выносливость снижает темп.</summary>
        public static IEnumerator HeavyBag(TrainingContext ctx, TrainingRunResult res)
        {
            string[] cycle = { AnimNames.PunchLeft, AnimNames.PunchRight, AnimNames.PunchLeft, AnimNames.HookLeft, AnimNames.PunchRight, AnimNames.Uppercut };
            float fatigue = 100f;
            float t = 0f;
            float sinceHit = 1f;
            int hits = 0;
            int cursor = 0;
            ctx.Hud.SetKeys("Старт выбран: ученик работает по груше сам. Наблюдайте. ESC — остановить досрочно.");

            while (t < ctx.Duration && !ctx.Abort)
            {
                t += Time.deltaTime;
                sinceHit += Time.deltaTime;
                float interval = 0.42f + (1f - fatigue / 100f) * 0.5f;
                if (sinceHit >= interval)
                {
                    sinceHit = 0f;
                    string anim = cycle[cursor % cycle.Length];
                    cursor++;
                    ctx.Student.Play(anim, 0.3f);
                    ctx.Bag.Hit(anim == AnimNames.HookLeft ? 14f : (anim == AnimNames.Uppercut ? -12f : 10f));
                    hits++;
                    fatigue = Mathf.Max(0f, fatigue - 0.45f);
                }
                ctx.Hud.SetTimer(ctx.Duration - t);
                yield return null;
            }
            res.Actions = hits;
            float volume = Mathf.Clamp01(hits / 100f);
            res.Quality = volume * (0.5f + 0.5f * fatigue / 100f) * (0.6f + ctx.StudentStats.Stamina / 250f);
        }

        // ------------------------- Г) Новые упражнения (ритм) -------------------------

        /// <summary>Упражнение в ритм: на каждый удар метронома нажмите нужную клавишу.</summary>
        public static IEnumerator Rhythm(TrainingContext ctx, TrainingRunResult res, string hint, KeyCode[] keys, float bpm)
        {
            float beatInterval = 60f / bpm;
            const float window = 0.18f;
            float t = 0f;
            float nextBeat = 1f;
            float beatTime = -1f;
            KeyCode required = keys[0];
            bool pending = false;
            int beats = 0;
            int hits = 0;
            float timingSum = 0f;

            ctx.Hud.SetKeys(hint);
            while (t < ctx.Duration && !ctx.Abort)
            {
                t += Time.deltaTime;
                if (t >= nextBeat)
                {
                    beats++;
                    beatTime = t;
                    nextBeat += beatInterval;
                    required = keys[ctx.Rng.Next(keys.Length)];
                    pending = true;
                    ctx.Hud.SetIncoming(KeyLabel(required));
                }

                if (pending)
                {
                    if (t - beatTime > window)
                    {
                        pending = false;
                        ctx.Hud.SetIncoming("");
                        ctx.Hud.SetFeedback("Пропуск", FeedbackColors.Grey);
                    }
                    else
                    {
                        foreach (KeyCode k in keys)
                        {
                            if (!Input.GetKeyDown(k)) continue;
                            if (k == required)
                            {
                                float offset = Mathf.Abs(t - beatTime);
                                hits++;
                                timingSum += 1f - offset / window;
                                ctx.Hud.SetFeedback("Точно!", FeedbackColors.Green);
                                ctx.Trainer.Play(AnimNames.Hit, 0.2f);
                            }
                            else
                            {
                                ctx.Hud.SetFeedback("Не та клавиша", FeedbackColors.Red);
                            }
                            pending = false;
                            ctx.Hud.SetIncoming("");
                            break;
                        }
                    }
                }

                ctx.Hud.SetTimer(ctx.Duration - t);
                yield return null;
            }
            res.Actions = hits;
            float accuracy = beats > 0 ? hits / (float)beats : 0f;
            float timing = hits > 0 ? timingSum / hits : 0f;
            res.Quality = accuracy * (0.6f + 0.4f * timing);
        }

        private static string KeyLabel(KeyCode k)
        {
            switch (k)
            {
                case KeyCode.Space: return "ПРОБЕЛ";
                case KeyCode.Q: return "Q — влево";
                case KeyCode.E: return "E — вправо";
                default: return k.ToString();
            }
        }
    }

    /// <summary>Цвета обратной связи тренировок.</summary>
    internal static class FeedbackColors
    {
        public static readonly Color Green = new Color(0.25f, 0.9f, 0.4f);
        public static readonly Color Red = new Color(1f, 0.35f, 0.35f);
        public static readonly Color White = Color.white;
        public static readonly Color Grey = new Color(0.7f, 0.7f, 0.72f);
    }
}
