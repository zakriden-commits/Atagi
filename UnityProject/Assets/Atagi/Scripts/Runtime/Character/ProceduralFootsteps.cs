using UnityEngine;

namespace Atagi.Game.Character
{
    /// <summary>
    /// Синтез «черновых» звуков шагов, чтобы игра звучала ещё до подключения аудио-ассетов.
    /// Каждый клип строится из шума + огибающей + простых фильтров:
    ///   · снег  — зернистый хруст (шум с амплитудной модуляцией);
    ///   · дерево — низкий «тук» + короткий клик;
    ///   · камень — яркий клик с быстрым спадом;
    ///   · лёд   — редкие трескучие импульсы;
    ///   · трава — мягкий шум без ВЧ.
    /// </summary>
    public static class ProceduralFootsteps
    {
        public const int SampleRate = 44100;

        public static AudioClip Create(FootstepSurface surface, int seed)
        {
            float duration = surface == FootstepSurface.Ice ? 0.26f : 0.2f;
            int length = Mathf.Max(256, Mathf.RoundToInt(SampleRate * duration));
            var data = new float[length];
            var random = new System.Random(seed);

            float lowpass = 0f;
            float lowpass2 = 0f;

            for (int i = 0; i < length; i++)
            {
                float t = (float)i / length;
                float white = (float)(random.NextDouble() * 2.0 - 1.0);
                float sample;

                switch (surface)
                {
                    case FootstepSurface.Snow:
                    {
                        // Хруст: шум, промодулированный «зёрнами», слегка приглушённый.
                        float grain = Mathf.PerlinNoise(i * 0.075f, seed * 0.317f);
                        float crushed = white * (0.35f + grain * 1.1f);
                        lowpass += (crushed - lowpass) * 0.45f;
                        sample = lowpass * Envelope(t, 0.03f, 3.2f) * 0.85f;
                        break;
                    }

                    case FootstepSurface.Wood:
                    {
                        float thump = Mathf.Sin(2f * Mathf.PI * 132f * i / SampleRate);
                        lowpass += (white - lowpass) * 0.2f;
                        sample = (thump * 0.55f + lowpass * 0.45f) * Envelope(t, 0.004f, 6.5f) * 0.8f;
                        break;
                    }

                    case FootstepSurface.Stone:
                    {
                        lowpass += (white - lowpass) * 0.75f;
                        lowpass2 += (lowpass - lowpass2) * 0.25f;
                        sample = (lowpass - lowpass2) * Envelope(t, 0.002f, 9f) * 1.1f;
                        break;
                    }

                    case FootstepSurface.Ice:
                    {
                        float crackle = random.NextDouble() < 0.012 ? 1f : 0f;
                        lowpass += (white * (0.12f + crackle) - lowpass) * 0.6f;
                        sample = lowpass * Envelope(t, 0.02f, 2.4f) * 0.75f;
                        break;
                    }

                    default: // Grass
                    {
                        lowpass += (white - lowpass) * 0.12f;
                        lowpass2 += (lowpass - lowpass2) * 0.3f;
                        sample = lowpass2 * Envelope(t, 0.05f, 3.6f) * 0.9f;
                        break;
                    }
                }

                data[i] = sample;
            }

            Normalize(data, 0.82f);

            AudioClip clip = AudioClip.Create(
                "procedural_" + surface.ToString().ToLowerInvariant() + "_" + seed,
                length, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>Короткий «свист» прыжка (шум с восходящей огибающей).</summary>
        public static AudioClip CreateJump(int seed)
        {
            int length = Mathf.RoundToInt(SampleRate * 0.16f);
            var data = new float[length];
            var random = new System.Random(seed);
            float lowpass = 0f;

            for (int i = 0; i < length; i++)
            {
                float t = (float)i / length;
                float white = (float)(random.NextDouble() * 2.0 - 1.0);
                lowpass += (white - lowpass) * (0.15f + t * 0.5f);

                float envelope = Mathf.Sin(Mathf.PI * t);
                data[i] = lowpass * envelope * 0.55f;
            }

            Normalize(data, 0.65f);

            AudioClip clip = AudioClip.Create("procedural_jump_" + seed, length, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>Глухой удар при приземлении.</summary>
        public static AudioClip CreateLanding(int seed)
        {
            int length = Mathf.RoundToInt(SampleRate * 0.3f);
            var data = new float[length];
            var random = new System.Random(seed);
            float lowpass = 0f;

            for (int i = 0; i < length; i++)
            {
                float t = (float)i / length;
                float white = (float)(random.NextDouble() * 2.0 - 1.0);
                float thump = Mathf.Sin(2f * Mathf.PI * (95f - 40f * t) * i / SampleRate);
                lowpass += (white - lowpass) * 0.18f;
                data[i] = (thump * 0.6f + lowpass * 0.6f) * Mathf.Exp(-7f * t) * 0.9f;
            }

            Normalize(data, 0.85f);

            AudioClip clip = AudioClip.Create("procedural_land_" + seed, length, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static float Envelope(float t, float attackFraction, float decayPower)
        {
            float attack = attackFraction <= 0f ? 1f : Mathf.Clamp01(t / attackFraction);
            float decay = Mathf.Pow(Mathf.Clamp01(1f - t), decayPower);
            return attack * decay;
        }

        private static void Normalize(float[] data, float peak)
        {
            float max = 0f;
            for (int i = 0; i < data.Length; i++)
                max = Mathf.Max(max, Mathf.Abs(data[i]));

            if (max <= 0.0001f)
                return;

            float scale = peak / max;
            for (int i = 0; i < data.Length; i++)
                data[i] *= scale;
        }
    }
}
