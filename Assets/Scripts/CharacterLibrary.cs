using UnityEngine;

/// <summary>
/// Runtime loader for the FBX characters from Google Drive
/// ("Atagi — Персонажи", папка "FBX для Unity").
///
/// Keys (slug = file name without extension):
///   citizen     -> Assets/Resources/Models/Characters/citizen.fbx     (RU: Гражданин, лоу-поли)
///   taxi_driver -> Assets/Resources/Models/Characters/taxi_driver.fbx (RU: Водитель такси)
///   bus_driver  -> Assets/Resources/Models/Characters/bus_driver.fbx  (RU: Водитель автобуса)
///   fsb         -> Assets/Resources/Models/Characters/fsb.fbx         (RU: Боец ФСБ, лоу-поли)
///   character_fsb     -> Assets/Resources/Models/character_fsb.fbx     (RU: Боец ФСБ, реалистичный, MakeHuman CC0)
///   character         -> Assets/Resources/Models/character.fbx         (RU: Реалистичный мужчина, casual)
///   character_civilian-> Assets/Resources/Models/character_civilian.fbx
///   character_bus     -> Assets/Resources/Models/character_bus.fbx
///   character_taxi    -> Assets/Resources/Models/character_taxi.fbx
///
/// Loading without external packages: Resources.Load + Instantiate.
/// The low-poly FBX models are ~1.80 m tall, feet at Y = 0, facing +Z,
/// Humanoid rig (21 bones), clips: Idle / Walk / Run / Punch / Arrest / Sit.
/// The realistic MakeHuman models (Ataginsk_Unity.zip) have skin/clothing
/// textures in Assets/Resources/Models/Textures/character/.
/// </summary>
public static class CharacterLibrary
{
    public const string CitizenKey = "citizen";
    public const string TaxiDriverKey = "taxi_driver";
    public const string BusDriverKey = "bus_driver";
    public const string FsbKey = "fsb";

    public const string RealisticFsbKey = "character_fsb";
    public const string RealisticKey = "character";
    public const string RealisticCivilianKey = "character_civilian";
    public const string RealisticBusKey = "character_bus";
    public const string RealisticTaxiKey = "character_taxi";
    public const string WomanCasualKey = "character_woman_casual";
    public const string WomanElegantKey = "character_woman_elegant";
    public const string WomanDressKey = "character_woman_dress";
    public const string WomanSportKey = "character_woman_sport";
    public const string GuyPoloKey = "character_guy_polo";
    public const string GuyJacketKey = "character_guy_jacket";
    public const string MuscularKey = "character_muscular";
    public const string FsbBalaclavaKey = "character_fsb_balaclava";
    public const string FsbHelmetKey = "character_fsb_helmet";
    public const string FsbCapKey = "character_fsb_cap";

    public const string ResourceFolder = "Models/Characters/";
    public const string RealisticResourceFolder = "Models/";

    /// <summary>Loads a prefab trying the realistic folder first, then the low-poly folder.</summary>
    public static GameObject LoadPrefab(string key)
    {
        if (string.IsNullOrEmpty(key))
        {
            return null;
        }
        GameObject prefab = Resources.Load<GameObject>(RealisticResourceFolder + key);
        if (prefab != null)
        {
            return prefab;
        }
        return Resources.Load<GameObject>(ResourceFolder + key);
    }

    public static bool Has(string key)
    {
        return LoadPrefab(key) != null;
    }

    /// <summary>
    /// Returns an instance with an Animator (Humanoid), scaled to the
    /// requested height. Returns null if the asset is missing — the caller
    /// should then build a procedural fallback (see FSBCharacterBuilder).
    /// </summary>
    public static GameObject Spawn(string key, Transform parent, Vector3 localPos,
        float targetHeight = 1.80f, float yaw = 0f)
    {
        GameObject prefab = LoadPrefab(key);
        if (prefab == null)
        {
            return null;
        }

        GameObject go = Object.Instantiate(prefab, parent);
        go.name = "Humanoid_" + key;
        go.transform.localPosition = localPos;
        go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);

        // Height: models are already ~1.80 m, adjust only if another height is asked.
        float h = MeasureHeight(go);
        if (h > 0.01f)
        {
            go.transform.localScale = Vector3.one * (targetHeight / h);
        }

        Animator anim = go.GetComponent<Animator>();
        if (anim == null)
        {
            anim = go.AddComponent<Animator>();
        }
        Avatar avatar = FindAvatar(key);
        if (avatar != null)
        {
            anim.avatar = avatar;
        }
        anim.applyRootMotion = false;
        return go;
    }

    public static float MeasureHeight(GameObject go)
    {
        Renderer renderer = go.GetComponentInChildren<Renderer>();
        return renderer == null ? 0f : renderer.bounds.size.y;
    }

    public static Avatar FindAvatar(string key)
    {
        // Unity does not allow Resources.Load<Avatar> — the avatar is taken
        // from the same FBX prefab.
        GameObject prefab = LoadPrefab(key);
        if (prefab == null)
        {
            return null;
        }
        Animator animator = prefab.GetComponent<Animator>();
        return animator != null ? animator.avatar : null;
    }

    /// <summary>
    /// Blender clips come with the "Armature|" prefix, so search by suffix.
    /// </summary>
    public static AnimationClip FindClip(Animator anim, string clipName)
    {
        if (anim == null || anim.runtimeAnimatorController == null)
        {
            return null;
        }
        AnimationClip[] clips = anim.runtimeAnimatorController.animationClips;
        for (int i = 0; i < clips.Length; i++)
        {
            string name = clips[i].name;
            if (name == clipName || name.EndsWith("|" + clipName) || name.EndsWith(clipName))
            {
                return clips[i];
            }
        }
        return null;
    }

    /// <summary>Russian label for a key.</summary>
    public static string GetRussianName(string key)
    {
        switch (key)
        {
            case CitizenKey: return "Гражданин";
            case TaxiDriverKey: return "Водитель такси";
            case BusDriverKey: return "Водитель автобуса";
            case FsbKey: return "Боец ФСБ";
            case RealisticFsbKey: return "Боец ФСБ (реалистичный)";
            case RealisticKey: return "Мужчина (реалистичный)";
            case RealisticCivilianKey: return "Гражданин (реалистичный)";
            case RealisticBusKey: return "Водитель автобуса (реалистичный)";
            case RealisticTaxiKey: return "Водитель такси (реалистичный)";
            case WomanCasualKey: return "Девушка (повседневная одежда)";
            case WomanElegantKey: return "Девушка (костюм)";
            case WomanDressKey: return "Девушка (платье)";
            case WomanSportKey: return "Девушка (спортивная)";
            case GuyPoloKey: return "Парень (поло)";
            case GuyJacketKey: return "Парень (куртка)";
            case MuscularKey: return "Накачанный мужчина";
            case FsbBalaclavaKey: return "Боец ФСБ (балаклава, зелёная форма)";
            case FsbHelmetKey: return "Боец ФСБ (каска, зелёная форма)";
            case FsbCapKey: return "Боец ФСБ (кепка, зелёная форма)";
            default: return key;
        }
    }
}
