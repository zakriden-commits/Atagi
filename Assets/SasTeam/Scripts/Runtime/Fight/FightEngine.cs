using System.Collections.Generic;
using UnityEngine;
using SasTeam.Data;

namespace SasTeam.Fight
{
    /// <summary>Виды ударов.</summary>
    public enum PunchKind
    {
        Left = 0,     // левый прямой (джеб)
        Right = 1,    // правый прямой
        Hook = 2,     // хук
        Body = 3,     // удар по корпусу
        Uppercut = 4  // апперкот
    }

    /// <summary>Типы событий боя, которые получает визуализация.</summary>
    public enum FightEventType
    {
        Punch,
        Block,
        Dodge,
        Miss,
        Knockdown,
        GetUp,
        Count,
        KnockOut,
        RefStop,
        RoundEnd,
        AdviceApplied,
        AdviceWrong
    }

    /// <summary>Одно событие боя. Attacker/Defender: 0 — ученик, 1 — соперник.</summary>
    public class FightEvent
    {
        public FightEventType Type;
        public int Attacker = -1;
        public int Defender = -1;
        public PunchKind Punch;
        public float Damage;
        public bool KeyMoment;
        public string Text = "";
    }

    /// <summary>Итог боя.</summary>
    public class FightResult
    {
        public int WinnerIndex = 0;             // 0 — ученик выиграл, 1 — соперник
        public string Method = "РЕШ";           // НО, ТКО, РЕШ
        public int Round = 3;                   // раунд окончания
        public string Scorecards = "";          // счёт судей для решения
        public int[] KnockdownsByFighter = new int[2];
        public int[] PunchesThrown = new int[2];
        public int[] PunchesLanded = new int[2];
        public bool PlayerWon => WinnerIndex == 0;
    }

    /// <summary>Состояние одного бойца внутри боя.</summary>
    public class FighterSim
    {
        public FighterProfile Profile;
        public FighterStats Stats;
        public FightStyle Style;
        public float Stamina = 100f;      // текущая выносливость 0..100
        public float Hurt;                // накопленные повреждения 0..100
        public int KnockdownsInRound;
        public int KnockdownsTotal;
        public bool Down;
        public float CountLeft;           // оставшееся время отсчёта, сек
        public int MissStreak;            // промахи подряд (признак открытого корпуса)
        public float RoundDamage;         // урон, нанесённый в текущем раунде (для судей)
        public float TotalDamage;

        // Эффекты советов угла
        public AdviceEffect ActiveAdvice = AdviceEffect.None;
        public float AdviceTimer;
        public float AdviceScore;         // качество совета -1..1
        public float ConfusedTimer;       // растерянность после неверного совета
        public int[] Thrown = new int[5];
        public int[] Landed = new int[5];
        public int ThrownTotal;
        public int LandedTotal;

        public FighterSim(FighterProfile profile)
        {
            Profile = profile;
            Stats = profile.Stats != null ? profile.Stats.Clone() : new FighterStats();
            Style = profile.Style;
        }

        /// <summary>Доля ударов определённого вида.</summary>
        public float Share(PunchKind kind)
        {
            int total = 0;
            foreach (int v in Thrown) total += v;
            return total > 0 ? Thrown[(int)kind] / (float)total : 0f;
        }

        /// <summary>Множитель атаки с учётом советов и выносливости.</summary>
        public float AttackMultiplier()
        {
            float m = 0.55f + 0.45f * (Stamina / 100f);
            if (ConfusedTimer > 0f) m *= 0.2f;
            if (ActiveAdvice == AdviceEffect.PressAttack || ActiveAdvice == AdviceEffect.Combo) m *= 1f + 0.3f * AdviceScore;
            if (ActiveAdvice == AdviceEffect.Rest) m *= 0.7f;
            if (Hurt > 60f) m *= 0.8f;
            return Mathf.Max(0.05f, m);
        }
    }

    /// <summary>
    /// Пошаговая симуляция боя: 3 раунда по 60 секунд, тик 0.5 с.
    /// Чистая логика без Unity-объектов: визуализация (FightController) получает события и проигрывает их.
    /// Исход зависит от характеристик, выносливости и правильности советов угла.
    /// </summary>
    public class FightEngine
    {
        public const float TickSeconds = 0.5f;
        public const float RoundSeconds = 60f;
        public const int RoundCount = 3;
        public const float AdviceDuration = 14f;
        public const float AdviceCooldown = 8f;

        public readonly FighterSim[] Fighters = new FighterSim[2];
        public int Round = 1;
        public float RoundTime;
        public bool RoundActive;
        public bool Finished;
        public FightResult Result;

        private readonly System.Random rng;
        private readonly List<int[]> roundScores = new List<int[]>();
        private readonly float[] judgePoints = new float[2];
        private float adviceCooldownLeft;

        public FightEngine(FighterProfile student, FighterProfile opponent, System.Random random)
        {
            rng = random;
            Fighters[0] = new FighterSim(student);
            Fighters[1] = new FighterSim(opponent);
        }

        /// <summary>Можно ли сейчас дать совет (кулдаун и активный бой).</summary>
        public bool CanGiveAdvice => RoundActive && !Finished && adviceCooldownLeft <= 0f;

        /// <summary>Оставшийся кулдаун советов.</summary>
        public float AdviceCooldownLeft => Mathf.Max(0f, adviceCooldownLeft);

        /// <summary>Начать раунд.</summary>
        public void StartRound()
        {
            RoundActive = true;
            RoundTime = 0f;
            adviceCooldownLeft = 0f;
            foreach (FighterSim f in Fighters)
            {
                f.KnockdownsInRound = 0;
                f.RoundDamage = 0f;
                f.ActiveAdvice = AdviceEffect.None;
                f.AdviceTimer = 0f;
                // Между раундами восстанавливается часть выносливости.
                f.Stamina = Mathf.Min(100f, f.Stamina + 18f + f.Stats.Stamina * 0.1f);
            }
        }

        /// <summary>Один шаг симуляции (0.5 с). Возвращает события этого шага.</summary>
        public List<FightEvent> Tick()
        {
            var events = new List<FightEvent>();
            if (!RoundActive || Finished) return events;

            RoundTime += TickSeconds;
            adviceCooldownLeft -= TickSeconds;
            UpdateAdviceTimers();

            // Отсчёт при нокдауне.
            for (int i = 0; i < 2; i++)
            {
                FighterSim f = Fighters[i];
                if (!f.Down) continue;
                f.CountLeft -= TickSeconds;
                if (f.CountLeft > 0f) continue;
                ResolveCount(i, events);
                if (Finished) return events;
            }

            // Атаки в случайном порядке.
            int first = rng.Next(2);
            for (int k = 0; k < 2; k++)
            {
                int a = (first + k) % 2;
                int d = 1 - a;
                FighterSim attacker = Fighters[a];
                if (attacker.Down || Fighters[d].Down) continue;

                if (attacker.ConfusedTimer > 0f) continue;
                if (rng.NextDouble() >= AttackChance(a)) continue;

                int combo = ComboLength(a);
                for (int c = 0; c < combo; c++)
                {
                    if (Fighters[d].Down || Finished) break;
                    PunchKind punch = ChoosePunch(a);
                    ResolvePunch(a, d, punch, c, events);
                    if (Finished) return events;
                }
            }

            // Выносливость и восстановление.
            for (int i = 0; i < 2; i++)
            {
                FighterSim f = Fighters[i];
                if (!f.Down)
                {
                    float drain = 0.12f - f.Stats.Stamina / 1000f;
                    f.Stamina -= Mathf.Max(0.02f, drain);
                    if (f.ActiveAdvice == AdviceEffect.Rest && f.AdviceScore > 0f) f.Stamina += 1.2f * f.AdviceScore;
                }
                f.Hurt = Mathf.Max(0f, f.Hurt - 0.5f);
                f.Stamina = Mathf.Clamp(f.Stamina, 0f, 100f);
                f.ConfusedTimer = Mathf.Max(0f, f.ConfusedTimer - TickSeconds);
            }

            // Остановка рефери при критическом состоянии.
            for (int i = 0; i < 2; i++)
            {
                FighterSim f = Fighters[i];
                if (!f.Down && f.Hurt >= 100f && rng.NextDouble() < 0.6)
                {
                    events.Add(new FightEvent { Type = FightEventType.RefStop, Defender = i, KeyMoment = true, Text = "Рефери останавливает бой" });
                    FinishFight(1 - i, "ТКО", events);
                    return events;
                }
            }

            if (RoundTime >= RoundSeconds - 0.001f)
            {
                EndRound(events);
            }
            return events;
        }

        /// <summary>Дать совет угла. Возвращает оценку: >0 верный, <0 неверный.</summary>
        public float GiveAdvice(AdviceEffect effect, List<FightEvent> events)
        {
            if (!CanGiveAdvice) return 0f;
            FighterSim me = Fighters[0];
            float score = EvaluateAdvice(effect);
            me.ActiveAdvice = effect;
            me.AdviceScore = Mathf.Clamp(score, -1f, 1f);
            me.AdviceTimer = AdviceDuration;
            adviceCooldownLeft = AdviceCooldown;
            if (score < -0.3f)
            {
                me.ConfusedTimer = 2.5f;
                events.Add(new FightEvent { Type = FightEventType.AdviceWrong, Attacker = 0, Text = "Ученик растерялся от совета" });
            }
            else
            {
                events.Add(new FightEvent { Type = FightEventType.AdviceApplied, Attacker = 0, Text = "Ученик принял совет" });
            }
            return score;
        }

        /// <summary>Оценка совета по текущей ситуации в бою (-1..1). Учитывает статистику и поведение соперника.</summary>
        public float EvaluateAdvice(AdviceEffect effect)
        {
            FighterSim me = Fighters[0];
            FighterSim op = Fighters[1];
            switch (effect)
            {
                case AdviceEffect.PressAttack:
                    if (op.Stamina < 45f || op.Hurt > 60f) return 1f;
                    if (me.Stamina < 35f) return -1f;
                    return me.Stats.Power + me.Stats.PunchCount > op.Stats.Defense + 20 ? 0.4f : -0.2f;

                case AdviceEffect.Counter:
                    float counter = op.Style == FightStyle.Brawler || op.Style == FightStyle.Swarmer ? 0.7f : 0.3f;
                    if (me.Stats.Speed < op.Stats.Speed - 15) counter -= 0.5f;
                    if (op.MissStreak >= 2) counter += 0.4f;
                    return Mathf.Clamp(counter, -1f, 1f);

                case AdviceEffect.BodyPunch:
                    if (op.MissStreak >= 2) return 1f;
                    float body = op.Stats.Defense < 55 ? 0.6f : 0.1f;
                    if (op.Style == FightStyle.OutBoxer) body -= 0.2f;
                    if (me.Stats.Power < 40) body -= 0.4f;
                    return Mathf.Clamp(body, -1f, 1f);

                case AdviceEffect.KeepDistance:
                    if (me.Hurt > 55f) return 1f;
                    float dist = op.Style == FightStyle.Swarmer || op.Style == FightStyle.Brawler ? 0.5f : 0f;
                    if (me.Stats.Speed >= op.Stats.Speed + 10) dist += 0.5f;
                    if (me.Hurt < 20f && op.Stamina > 55f) dist -= 0.3f;
                    return Mathf.Clamp(dist, -1f, 1f);

                case AdviceEffect.Rest:
                    if (me.Stamina < 35f) return 1f;
                    if (me.Stamina < 55f) return 0.2f;
                    return -0.6f;

                case AdviceEffect.Dodge:
                    float dodge = HookShare(op) > 0.4f ? 1f : (op.Style == FightStyle.Brawler ? 0.5f : (op.Style == FightStyle.Swarmer ? 0.4f : -0.2f));
                    if (me.Stats.Defense >= op.Stats.Power) dodge += 0.2f;
                    return Mathf.Clamp(dodge, -1f, 1f);

                case AdviceEffect.Combo:
                    float combo = op.Style == FightStyle.CounterPuncher || op.Stamina < 50f ? 0.7f : (me.Stats.PunchCount >= op.Stats.PunchCount ? 0.3f : -0.3f);
                    if (me.Stamina < 35f) combo -= 0.6f;
                    return Mathf.Clamp(combo, -1f, 1f);

                default:
                    return 0f;
            }
        }

        /// <summary>Доля хуков у соперника.</summary>
        private static float HookShare(FighterSim f)
        {
            return f.Share(PunchKind.Hook);
        }

        /// <summary>Подсказки о ситуации для интерфейса (что видит тренер).</summary>
        public List<string> Clues()
        {
            var list = new List<string>();
            FighterSim me = Fighters[0];
            FighterSim op = Fighters[1];
            if (op.Stamina < 45f) list.Add("Соперник выдыхается: выносливость " + Mathf.RoundToInt(op.Stamina) + "%");
            if (me.Stamina < 35f) list.Add("Ваш боец устал: руки опускаются");
            if (HookShare(op) > 0.4f) list.Add("Соперник чаще бьёт хуками");
            if (op.MissStreak >= 2) list.Add("Соперник раскрылся после промахов: корпус открыт");
            if (me.Hurt > 60f) list.Add("Ваш боец поплыл: нужна дистанция");
            if (op.Hurt > 60f) list.Add("Соперник в тяжёлом состоянии");
            if (op.Style == FightStyle.CounterPuncher) list.Add("Соперник ждёт ошибки и контратакует");
            if (op.Style == FightStyle.Swarmer) list.Add("Соперник работает сериями");
            if (list.Count == 0) list.Add("Бой идёт ровно: ищите момент");
            return list;
        }

        // ------------------------- Внутренняя логика -------------------------

        private float AttackChance(int a)
        {
            FighterSim f = Fighters[a];
            float c = 0.12f + f.Stats.PunchCount / 500f + f.Stats.Speed / 800f;
            c *= f.AttackMultiplier();
            switch (f.Style)
            {
                case FightStyle.Brawler: c += 0.04f; break;
                case FightStyle.OutBoxer: c += 0.02f; break;
                case FightStyle.CounterPuncher: c *= 0.85f; break;
                case FightStyle.Swarmer: c += 0.08f; break;
            }
            return Mathf.Clamp(c, 0.04f, 0.9f);
        }

        private int ComboLength(int a)
        {
            FighterSim f = Fighters[a];
            int len = 1;
            if (f.Style == FightStyle.Swarmer && rng.NextDouble() < 0.35 + f.Stats.PunchCount / 200f) len++;
            if (f.Style == FightStyle.Swarmer && f.Stats.PunchCount > 70 && rng.NextDouble() < 0.3) len++;
            if (f.ActiveAdvice == AdviceEffect.Combo && f.AdviceScore > 0f && rng.NextDouble() < 0.5f * f.AdviceScore) len++;
            return len;
        }

        private PunchKind ChoosePunch(int a)
        {
            FighterSim f = Fighters[a];
            // Веса: левый, правый, хук, корпус, апперкот.
            float[] w;
            switch (f.Style)
            {
                case FightStyle.Brawler: w = new float[] { 10, 35, 35, 10, 10 }; break;
                case FightStyle.OutBoxer: w = new float[] { 50, 30, 5, 10, 5 }; break;
                case FightStyle.CounterPuncher: w = new float[] { 20, 30, 20, 10, 20 }; break;
                default: w = new float[] { 35, 25, 20, 15, 5 }; break;
            }
            if (f.ActiveAdvice == AdviceEffect.BodyPunch && f.AdviceScore > 0f) w[(int)PunchKind.Body] *= 1f + 2f * f.AdviceScore;
            float total = 0f;
            foreach (float v in w) total += v;
            float roll = (float)rng.NextDouble() * total;
            for (int i = 0; i < w.Length; i++)
            {
                roll -= w[i];
                if (roll <= 0f) return (PunchKind)i;
            }
            return PunchKind.Left;
        }

        private static float PunchFactor(PunchKind p)
        {
            switch (p)
            {
                case PunchKind.Left: return 0.7f;
                case PunchKind.Right: return 1f;
                case PunchKind.Hook: return 1.1f;
                case PunchKind.Body: return 0.9f;
                default: return 1.15f;
            }
        }

        private void ResolvePunch(int a, int d, PunchKind punch, int comboIndex, List<FightEvent> events)
        {
            FighterSim A = Fighters[a];
            FighterSim D = Fighters[d];
            A.Thrown[(int)punch]++;
            A.ThrownTotal++;
            A.Stamina -= 0.2f;

            // Шанс попасть.
            float att = (A.Stats.Technique * 0.35f + A.Stats.Speed * 0.3f + A.Stats.PunchCount * 0.2f + A.Stats.Power * 0.15f) / 100f;
            float def = (D.Stats.Defense * 0.45f + D.Stats.Speed * 0.25f + D.Stats.Technique * 0.15f + D.Stamina * 0.15f) / 100f;
            if (D.ActiveAdvice == AdviceEffect.Dodge && D.AdviceScore > 0f) def += 0.15f * D.AdviceScore;
            if (D.ActiveAdvice == AdviceEffect.KeepDistance && D.AdviceScore > 0f) def += 0.08f * D.AdviceScore;
            if (D.Stamina < 30f) def -= 0.08f;

            float land = 0.22f + (att - def) * 0.9f;
            land *= A.Stamina / 100f * 0.25f + 0.75f;
            if (punch == PunchKind.Body) land *= 1.05f;
            if (comboIndex > 0) land *= 0.95f;
            if (A.ActiveAdvice == AdviceEffect.KeepDistance && A.AdviceScore < 0f) land *= 0.9f;
            land = Mathf.Clamp(land, 0.05f, 0.9f);

            var ev = new FightEvent { Attacker = a, Defender = d, Punch = punch };
            if (rng.NextDouble() < land)
            {
                A.Landed[(int)punch]++;
                A.LandedTotal++;
                A.MissStreak = 0;

                float blockChance = 0.06f + D.Stats.Defense / 260f;
                bool blocked = rng.NextDouble() < blockChance;
                float dmg = (3f + A.Stats.Power / 25f) * PunchFactor(punch) * (blocked ? 0.3f : 1f);
                if (A.ActiveAdvice == AdviceEffect.BodyPunch && A.AdviceScore > 0f && punch == PunchKind.Body) dmg *= 1f + 0.3f * A.AdviceScore;
                dmg = Mathf.Max(0.5f, dmg);

                if (blocked)
                {
                    ev.Type = FightEventType.Block;
                    ev.Damage = dmg;
                    D.Hurt += dmg;
                    D.Stamina -= dmg * 0.2f;
                    events.Add(ev);
                    ev.Text = "Блок";
                }
                else
                {
                    ev.Type = FightEventType.Punch;
                    ev.Damage = dmg;
                    ev.KeyMoment = dmg >= 6.5f;
                    D.Hurt += dmg;
                    D.Stamina -= dmg * 0.35f;
                    D.TotalDamage += dmg;
                    A.RoundDamage += dmg;
                    ev.Text = PunchName(punch);
                    events.Add(ev);
                    TryKnockdown(d, dmg, events, ev);
                }
            }
            else
            {
                D.MissStreak = 0;
                A.MissStreak++;
                bool dodged = rng.NextDouble() < 0.5 + def * 0.4;
                ev.Type = dodged ? FightEventType.Dodge : FightEventType.Miss;
                ev.Text = dodged ? "Уклон" : "Промах";
                events.Add(ev);
            }
        }

        private void TryKnockdown(int d, float dmg, List<FightEvent> events, FightEvent source)
        {
            FighterSim D = Fighters[d];
            float chin = 45f + D.Stats.Defense * 0.3f + D.Stats.Stamina * 0.2f;
            float chance = (dmg * 2.2f + D.Hurt * 0.25f - chin * 0.2f) / 100f * 0.15f;
            if (chance <= 0f || rng.NextDouble() >= Mathf.Min(chance, 0.4f)) return;
            D.Down = true;
            D.CountLeft = 8f;
            D.KnockdownsInRound++;
            D.KnockdownsTotal++;
            source.KeyMoment = true;
            events.Add(new FightEvent { Type = FightEventType.Knockdown, Defender = d, KeyMoment = true, Text = "Нокдаун" });
            if (D.KnockdownsInRound >= 3)
            {
                FinishFight(1 - d, "ТКО", events);
            }
        }

        private void ResolveCount(int i, List<FightEvent> events)
        {
            FighterSim f = Fighters[i];
            float getUp = 0.35f + f.Stats.Stamina / 200f - (f.KnockdownsInRound - 1) * 0.15f;
            if (rng.NextDouble() < getUp)
            {
                f.Down = false;
                f.Stamina = Mathf.Max(5f, f.Stamina - 15f);
                events.Add(new FightEvent { Type = FightEventType.GetUp, Defender = i, KeyMoment = true, Text = "Поднялся" });
                events.Add(new FightEvent { Type = FightEventType.Count, Defender = i, Text = "Отсчёт завершён" });
            }
            else
            {
                events.Add(new FightEvent { Type = FightEventType.KnockOut, Defender = i, KeyMoment = true, Text = "Нокаут" });
                FinishFight(1 - i, "НО", events);
            }
        }

        private void FinishFight(int winner, string method, List<FightEvent> events)
        {
            Finished = true;
            RoundActive = false;
            Result = new FightResult
            {
                WinnerIndex = winner,
                Method = method,
                Round = Round
            };
            for (int i = 0; i < 2; i++)
            {
                Result.KnockdownsByFighter[i] = Fighters[i].KnockdownsTotal;
                Result.PunchesThrown[i] = Fighters[i].ThrownTotal;
                Result.PunchesLanded[i] = Fighters[i].LandedTotal;
            }
            Result.Scorecards = method == "РЕШ" ? Result.Scorecards : "";
        }

        private void EndRound(List<FightEvent> events)
        {
            RoundActive = false;
            int[] scores = ScoreRound();
            roundScores.Add(scores);
            events.Add(new FightEvent { Type = FightEventType.RoundEnd, Text = "Раунд " + Round + " окончен" });

            if (Round >= RoundCount)
            {
                DecideOnPoints();
                return;
            }
            Round++;
        }

        /// <summary>Оценка раунда: 10 очков победителю, 9 или 8 проигравшему (при нокдауне).</summary>
        private int[] ScoreRound()
        {
            int[] s = new int[2];
            FighterSim A = Fighters[0];
            FighterSim B = Fighters[1];
            float diff = A.RoundDamage - B.RoundDamage;
            int winner = diff > 0.5f ? 0 : (diff < -0.5f ? 1 : (rng.Next(2)));
            int loser = 1 - winner;
            s[winner] = 10;
            s[loser] = Fighters[loser].KnockdownsInRound > 0 ? 8 : 9;
            return s;
        }

        /// <summary>Решение судей: три судьи со случайной погрешностью.</summary>
        private void DecideOnPoints()
        {
            int[] totals = new int[2];
            var cards = new List<string>();
            int studentWins = 0;
            for (int j = 0; j < 3; j++)
            {
                int a = 0;
                int b = 0;
                foreach (int[] round in roundScores)
                {
                    int ra = round[0];
                    int rb = round[1];
                    if (rng.NextDouble() < 0.2) { int t = ra; ra = rb; rb = t; }
                    if (ra > rb) a++;
                    else if (rb > ra) b++;
                    else a += rng.Next(2) == 0 ? 1 : 0;
                }
                int ca = 0;
                int cb = 0;
                foreach (int[] round in roundScores)
                {
                    ca += round[0];
                    cb += round[1];
                }
                ca += a - b;
                cb += b - a;
                ca = Mathf.Max(ca, 0);
                cb = Mathf.Max(cb, 0);
                totals[0] += ca;
                totals[1] += cb;
                if (ca == cb) ca += Fighters[0].TotalDamage >= Fighters[1].TotalDamage ? 1 : 0;
                cards.Add(ca + ":" + cb);
                if (ca > cb) studentWins++;
            }
            int winner = studentWins >= 2 ? 0 : 1;
            if (studentWins == 1 && totals[0] == totals[1]) winner = Fighters[0].TotalDamage >= Fighters[1].TotalDamage ? 0 : 1;
            FinishFight(winner, "РЕШ", new List<FightEvent>());
            Result.Scorecards = string.Join(", ", cards);
            Result.Round = RoundCount;
        }

        private void UpdateAdviceTimers()
        {
            foreach (FighterSim f in Fighters)
            {
                if (f.AdviceTimer > 0f)
                {
                    f.AdviceTimer -= TickSeconds;
                    if (f.AdviceTimer <= 0f)
                    {
                        f.ActiveAdvice = AdviceEffect.None;
                        f.AdviceScore = 0f;
                    }
                }
            }
        }

        private static string PunchName(PunchKind p)
        {
            switch (p)
            {
                case PunchKind.Left: return "Левый прямой";
                case PunchKind.Right: return "Правый прямой";
                case PunchKind.Hook: return "Хук";
                case PunchKind.Body: return "Удар по корпусу";
                default: return "Апперкот";
            }
        }
    }
}
