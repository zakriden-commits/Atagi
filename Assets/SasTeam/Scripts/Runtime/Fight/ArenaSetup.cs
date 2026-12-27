using System.Collections.Generic;
using UnityEngine;
using SasTeam.Characters;
using SasTeam.Data;

namespace SasTeam.Fight
{
    /// <summary>
    /// Масштаб арены по лиге: в крупной лиге больше публики, прожекторы и экран; в мелкой — скромный зал.
    /// Якоря: «Crowd_Rows» (потомки Row_0…Row_5), «Arena_Spots» (потомки Spot_0…Spot_3), «Arena_Screen».
    /// </summary>
    public static class ArenaSetup
    {
        /// <summary>Настроить публику и свет по лиге. Возвращает число зрителей.</summary>
        public static int Apply(GameConfig config, LeagueData league, Transform stands, Transform spots, GameObject screen)
        {
            float prestige = league != null ? league.Prestige : 0.2f;
            int tier = league != null ? league.Tier : 5;

            // Прожекторы и экран появляются только в верхних лигах.
            if (spots != null)
            {
                for (int i = 0; i < spots.childCount; i++)
                {
                    spots.GetChild(i).gameObject.SetActive(i < Mathf.RoundToInt(prestige * spots.childCount) + 1 && tier <= 3);
                }
            }
            if (screen != null) screen.SetActive(tier <= 2);

            int viewers = 0;
            if (stands == null || config.CrowdPersonPrefab == null) return 0;
            int target = Mathf.RoundToInt(Mathf.Lerp(8f, 70f, prestige));
            var rng = new System.Random(tier * 977 + (league != null ? league.Id.GetHashCode() : 0));
            var rows = new List<Transform>();
            for (int i = 0; i < stands.childCount; i++) rows.Add(stands.GetChild(i));
            for (int i = 0; i < target && rows.Count > 0; i++)
            {
                Transform row = rows[i % rows.Count];
                Vector3 local = new Vector3(Mathf.Lerp(-9f, 9f, (float)rng.NextDouble()), 0f, Mathf.Lerp(-0.4f, 0.4f, (float)rng.NextDouble()));
                Vector3 pos = row.TransformPoint(local);
                Quaternion rot = Quaternion.LookRotation((Vector3.zero - pos).normalized, Vector3.up);
                GameObject person = Object.Instantiate(config.CrowdPersonPrefab, pos, Quaternion.Euler(0f, rot.eulerAngles.y, 0f), stands);
                person.name = "Fan_" + i;
                viewers++;
            }
            return viewers;
        }
    }
}
