using UnityEngine;

namespace Atagi.Game.Character
{
    /// <summary>Поверхность, по которой идёт персонаж (влияет на набор звуков шагов).</summary>
    public enum FootstepSurface
    {
        Snow = 0,
        Wood = 1,
        Stone = 2,
        Ice = 3,
        Grass = 4
    }

    /// <summary>
    /// Вешается на коллайдер/объект, чтобы шаги звучали правильно:
    /// деревянный настил перрона, камень, лёд, снег.
    /// </summary>
    public sealed class FootstepSurfaceTag : MonoBehaviour
    {
        [SerializeField] private FootstepSurface surface = FootstepSurface.Snow;

        public FootstepSurface Surface
        {
            get { return surface; }
            set { surface = value; }
        }
    }
}
