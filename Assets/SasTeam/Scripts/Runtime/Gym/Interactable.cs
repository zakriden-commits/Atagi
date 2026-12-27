using System;
using System.Collections.Generic;
using UnityEngine;

namespace SasTeam.Gym
{
    /// <summary>
    /// Объект, с которым можно взаимодействовать клавишей E (компьютер, станции, стена памяти).
    /// Все активные объекты регистрируются в статическом списке.
    /// </summary>
    public class Interactable : MonoBehaviour
    {
        /// <summary>Все активные интерактивные объекты сцены.</summary>
        public static readonly List<Interactable> All = new List<Interactable>();

        [Tooltip("Уникальный идентификатор, по которому контроллер сцены привязывает действие.")]
        public string Id = "";
        [Tooltip("Подсказка над объектом.")]
        public string Prompt = "E — использовать";
        public float Radius = 2.4f;

        /// <summary>Срабатывает при нажатии E рядом с объектом.</summary>
        public event Action Used;

        private void OnEnable()
        {
            if (!All.Contains(this)) All.Add(this);
        }

        private void OnDisable()
        {
            All.Remove(this);
        }

        /// <summary>Выполнить действие объекта.</summary>
        public void Use()
        {
            Used?.Invoke();
        }

        /// <summary>Найти объект по идентификатору.</summary>
        public static Interactable Find(string id)
        {
            foreach (Interactable i in All)
            {
                if (i.Id == id) return i;
            }
            return null;
        }

        /// <summary>Ближайший доступный объект в радиусе действия.</summary>
        public static Interactable Nearest(Vector3 position, float maxDistance)
        {
            Interactable best = null;
            float bestDist = float.MaxValue;
            foreach (Interactable i in All)
            {
                if (i == null || !i.isActiveAndEnabled) continue;
                Vector3 p = i.transform.position;
                float d = Vector3.Distance(new Vector3(p.x, 0f, p.z), new Vector3(position.x, 0f, position.z));
                if (d <= Mathf.Min(maxDistance, i.Radius) && d < bestDist)
                {
                    best = i;
                    bestDist = d;
                }
            }
            return best;
        }
    }
}
