using System.Collections.Generic;
using UnityEngine;

#if UNITY_5_3_OR_NEWER
// UAL0010/UAL0013 — информационные проверки нового анализатора Unity 6.7 (статическое состояние).
// На игру не влияют; вне Unity (например, в лаунчере) этот блок не компилируется.
#pragma warning disable UAL0010, UAL0013
#endif

namespace Atagi.Game.UI
{
    /// <summary>
    /// Метка на миникарте (игрок, NPC, магазин, точка интереса).
    /// Вешается на любой объект сцены, контроллер сам рисует её в HUD.
    /// </summary>
    public sealed class MinimapBlip : MonoBehaviour
    {
        /// <summary>Все активные метки — их обходит MinimapController.</summary>
        public static readonly List<MinimapBlip> All = new List<MinimapBlip>(32);

        [SerializeField] private Sprite icon;
        [SerializeField] private Color color = new Color(1f, 0.85f, 0.45f, 1f);
        [SerializeField] private float size = 16f;
        [SerializeField] private bool clampToEdge;
        [SerializeField] private Transform pointOverride;

        public Sprite Icon => icon;
        public Color Color => color;
        public float Size => size;
        public bool ClampToEdge => clampToEdge;

        public Transform Target
        {
            get { return pointOverride != null ? pointOverride : transform; }
        }

        public void SetIcon(Sprite value) => icon = value;
        public void SetColor(Color value) => color = value;
        public void SetPoint(Transform value) => pointOverride = value;

        private void OnEnable()
        {
            if (!All.Contains(this))
                All.Add(this);
        }

        private void OnDisable()
        {
            All.Remove(this);
        }
    }
}
