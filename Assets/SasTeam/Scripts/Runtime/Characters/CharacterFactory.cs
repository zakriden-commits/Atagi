using UnityEngine;
using SasTeam.Data;

namespace SasTeam.Characters
{
    /// <summary>Создание персонажей из префабов с заданной внешностью.</summary>
    public static class CharacterFactory
    {
        /// <summary>Создать персонажа. Возвращает null, если префаб не назначен в GameConfig.</summary>
        public static CharacterRig Spawn(GameObject prefab, string objectName, Vector3 position, float yaw, FighterAppearance look, Transform parent = null)
        {
            if (prefab == null)
            {
                Debug.LogError("[CharacterFactory] Префаб персонажа не назначен. Запустите меню SasTeam → Собрать проект.");
                return null;
            }
            GameObject go = Object.Instantiate(prefab, position, Quaternion.Euler(0f, yaw, 0f), parent);
            go.name = objectName;
            CharacterRig rig = go.GetComponent<CharacterRig>();
            if (rig == null)
            {
                Debug.LogError("[CharacterFactory] В префабе нет CharacterRig: " + prefab.name);
                return null;
            }
            rig.AutoBind();
            rig.ApplyAppearance(look ?? new FighterAppearance());
            return rig;
        }
    }
}
