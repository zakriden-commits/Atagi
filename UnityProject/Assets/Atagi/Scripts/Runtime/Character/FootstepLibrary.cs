using System;
using System.Collections.Generic;
using UnityEngine;

namespace Atagi.Game.Character
{
    /// <summary>
    /// Библиотека звуков шагов по поверхностям. Ассеты можно взять из
    /// freesound.org / Sonniss GDC, либо сгенерировать (AudioGen, ElevenLabs SFX).
    /// Если библиотека пуста — FootstepPlayer синтезирует шаги процедурно.
    /// </summary>
    [CreateAssetMenu(menuName = "Atagi/Footstep Library", fileName = "FootstepLibrary")]
    public sealed class FootstepLibrary : ScriptableObject
    {
        [Serializable]
        public sealed class SurfaceSet
        {
            public FootstepSurface surface = FootstepSurface.Snow;
            public AudioClip[] clips = new AudioClip[0];
            [Range(0f, 2f)] public float volume = 1f;
            public Vector2 pitchRange = new Vector2(0.94f, 1.06f);
        }

        public List<SurfaceSet> sets = new List<SurfaceSet>();

        public SurfaceSet Find(FootstepSurface surface)
        {
            for (int i = 0; i < sets.Count; i++)
            {
                if (sets[i] != null && sets[i].surface == surface)
                    return sets[i];
            }

            return null;
        }

        public AudioClip PickClip(FootstepSurface surface, out float volume, out Vector2 pitchRange)
        {
            volume = 1f;
            pitchRange = new Vector2(0.95f, 1.05f);

            SurfaceSet set = Find(surface);
            if (set == null || set.clips == null || set.clips.Length == 0)
                return null;

            volume = set.volume;
            pitchRange = set.pitchRange;

            int index = UnityEngine.Random.Range(0, set.clips.Length);
            return set.clips[index];
        }
    }
}
