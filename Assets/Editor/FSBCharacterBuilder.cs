using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Builder for the three FSB character forms (Unity 2022.3.62f2).
///
/// Primary path — REALISTIC human models (MakeHuman / MPFB2, CC0 1.0)
/// from the Ataginsk_Unity.zip set, with skin/clothing textures in
/// Assets/Resources/Models/Textures/character/:
///   Assets/Resources/Models/character_fsb.fbx        (Боец ФСБ — элегантный костюм)
///   Assets/Resources/Models/character.fbx            (мужчина, casual)
///   Assets/Resources/Models/character_civilian.fbx   (гражданин)
///   Assets/Resources/Models/character_bus.fbx        (водитель автобуса)
///   Assets/Resources/Models/character_taxi.fbx       (водитель такси)
///   Assets/Resources/Models/character_fsb_balaclava.fbx (ФСБ №1: балаклава + зелёная форма)
///   Assets/Resources/Models/character_fsb_helmet.fbx    (ФСБ №2: каска + зелёная форма)
///   Assets/Resources/Models/character_fsb_cap.fbx       (ФСБ №4: кепка + зелёная форма)
///   Assets/Resources/Models/character_woman_casual.fbx  (девушка, повседневная)
///   Assets/Resources/Models/character_woman_elegant.fbx (девушка в костюме)
///   Assets/Resources/Models/character_woman_dress.fbx   (девушка в платье)
///   Assets/Resources/Models/character_woman_sport.fbx   (спортивная девушка)
///   Assets/Resources/Models/character_guy_polo.fbx      (парень в поло)
///   Assets/Resources/Models/character_guy_jacket.fbx    (парень в куртке)
///   Assets/Resources/Models/character_muscular.fbx      (накачанный мужчина)
/// Forms 1/2/4 use their own green-uniform bodies (balaclava/helmet/cap are
/// part of the FBX, skinned to the Head bone); only the "ФСБ" TextMesh
/// plates are added by this builder. Form 3 keeps character_fsb.fbx +
/// glasses/tie add-ons.
/// Each FSB form is the realistic character_fsb.fbx body (fitted to
/// 1.80 m, feet at Y = 0, centred on XZ, facing +Z) + procedural add-ons
/// (balaclava / cap / helmet / glasses / tie) with TextMesh "ФСБ".
/// Before building, run FSB -> Setup FBX Import (Humanoid) once.
///
/// Fallbacks, in order, if the realistic FBX is missing:
///   1. the low-poly Drive skin Assets/Resources/Models/Characters/fsb.fbx;
///   2. a fully procedural body built from Unity primitives,
/// so the project still compiles and runs with zero errors.
///
/// Menu:
///   FSB / Build All 4 Characters   -> prefabs + materials + showcase scene
///   FSB / Build Form 1 - Balaclava + Cap
///   FSB / Build Form 2 - Uniform + Helmet
///   FSB / Build Form 3 - Elegant + Glasses + Tie
///   FSB / Build Form 4 - Uniform + Cap
///   FSB / Build Base Character Prefabs (FBX)
///   FSB / Build Showcase Scene Only
///
/// Output:
///   Assets/Prefabs/FSB_Form1_BalaclavaCap.prefab
///   Assets/Prefabs/FSB_Form2_UniformHelmet.prefab
///   Assets/Prefabs/FSB_Form3_ElegantGlassesTie.prefab
///   Assets/Prefabs/FSB_Form4_UniformCap.prefab
///   Assets/Prefabs/Characters/*.prefab  (from all FBX skins: 15 realistic + 4 low-poly)
///   Assets/Materials/*.mat
///   Assets/Scenes/FSB_Characters.unity
/// </summary>
public static class FSBCharacterBuilder
{
    private const string PrefabFolder = "Assets/Prefabs";
    private const string MaterialFolder = "Assets/Materials";
    private const string SceneFolder = "Assets/Scenes";

    private const string Form1Prefab = "FSB_Form1_BalaclavaCap";
    private const string Form2Prefab = "FSB_Form2_UniformHelmet";
    private const string Form3Prefab = "FSB_Form3_ElegantGlassesTie";
    private const string Form4Prefab = "FSB_Form4_UniformCap";

    /// <summary>Realistic MakeHuman FSB body (elegant suit outfit).</summary>
    private const string RealisticFsbFbxPath = "Assets/Resources/Models/character_fsb.fbx";

    /// <summary>New green-uniform FSB bodies (balaclava / helmet / cap in the FBX).</summary>
    private const string RealisticBalaclavaFbxPath = "Assets/Resources/Models/character_fsb_balaclava.fbx";
    private const string RealisticHelmetFbxPath = "Assets/Resources/Models/character_fsb_helmet.fbx";
    private const string RealisticCapFbxPath = "Assets/Resources/Models/character_fsb_cap.fbx";

    /// <summary>Legacy low-poly Drive skin, used only if the realistic one is missing.</summary>
    private const string FsbFbxPath = "Assets/Resources/Models/Characters/fsb.fbx";

    /// <summary>Every FBX body is fitted to this height, feet at Y = 0, centred on XZ.</summary>
    private const float TargetHeight = 1.80f;

    private const string CharacterPrefabFolder = "Assets/Prefabs/Characters";

    // ------------------------------------------------------------------ menu

    [MenuItem("FSB/Build All 4 Characters")]
    public static void BuildAll()
    {
        BuildForm1();
        BuildForm2();
        BuildForm3();
        BuildForm4();
        BuildShowcaseScene();
        AssetDatabase.Refresh();
        Debug.Log("[FSB] All 4 characters built: " + PrefabFolder + "/ + showcase scene in " + SceneFolder);
    }

    [MenuItem("FSB/Build Form 1 - Balaclava + Cap")]
    public static void BuildForm1()
    {
        EnsureFolder(PrefabFolder);
        EnsureFolder(MaterialFolder);

        if (TryBuildForm1FromFBX())
        {
            return;
        }
        Debug.LogWarning("[FSB] No FSB FBX found (realistic or low-poly), building Form 1 procedurally.");

        Material skin = GetMaterial("Skin", new Color(0.85f, 0.62f, 0.45f));
        Material blackTee = GetMaterial("Black_TShirt", new Color(0.05f, 0.05f, 0.06f));
        Material blackPants = GetMaterial("Black_Pants", new Color(0.07f, 0.07f, 0.08f));
        Material blackBoots = GetMaterial("Black_Boots", new Color(0.03f, 0.03f, 0.03f));
        Material balaclava = GetMaterial("Balaclava_Black", new Color(0.04f, 0.04f, 0.04f));
        Material capMat = GetMaterial("Cap_Black", new Color(0.06f, 0.06f, 0.07f));
        Material eyeWhite = GetMaterial("Eye_White", new Color(0.95f, 0.95f, 0.95f));
        Material eyeDark = GetMaterial("Eye_Dark", new Color(0.05f, 0.05f, 0.05f));
        Material glove = GetMaterial("Gloves_Black", new Color(0.05f, 0.05f, 0.05f));

        GameObject root = CreateRoot(Form1Prefab, FSBCharacterForm.BalaclavaCap,
            "Форма 1 — Балаклава + кепка ФСБ, чёрная футболка ФСБ");

        // Muscular body: black T-shirt base, balaclava instead of skin head.
        BuildMuscularBody(root.transform, balaclava, blackTee, blackTee, skin,
            blackPants, blackBoots, balaclava, glove);

        // --- Balaclava eye openings (white + dark pupil) ---
        AddPart(root.transform, PrimitiveType.Sphere, "Eye_L",
            new Vector3(-0.07f, 2.00f, 0.155f), new Vector3(0.055f, 0.045f, 0.03f), Vector3.zero, eyeWhite);
        AddPart(root.transform, PrimitiveType.Sphere, "Eye_R",
            new Vector3(0.07f, 2.00f, 0.155f), new Vector3(0.055f, 0.045f, 0.03f), Vector3.zero, eyeWhite);
        AddPart(root.transform, PrimitiveType.Sphere, "Pupil_L",
            new Vector3(-0.07f, 2.00f, 0.175f), new Vector3(0.025f, 0.025f, 0.015f), Vector3.zero, eyeDark);
        AddPart(root.transform, PrimitiveType.Sphere, "Pupil_R",
            new Vector3(0.07f, 2.00f, 0.175f), new Vector3(0.025f, 0.025f, 0.015f), Vector3.zero, eyeDark);

        // --- Cap with FSB text ---
        AddPart(root.transform, PrimitiveType.Cylinder, "Cap_Top",
            new Vector3(0f, 2.20f, 0f), new Vector3(0.40f, 0.16f, 0.40f), Vector3.zero, capMat);
        AddPart(root.transform, PrimitiveType.Sphere, "Cap_Crown",
            new Vector3(0f, 2.27f, 0f), new Vector3(0.38f, 0.18f, 0.38f), Vector3.zero, capMat);
        AddPart(root.transform, PrimitiveType.Box, "Cap_Brim",
            new Vector3(0f, 2.14f, 0.26f), new Vector3(0.34f, 0.035f, 0.20f), Vector3.zero, capMat);
        AddPart(root.transform, PrimitiveType.Cylinder, "Cap_Button",
            new Vector3(0f, 2.35f, 0f), new Vector3(0.07f, 0.04f, 0.07f), Vector3.zero, capMat);

        // FSB text on the cap (front, slightly tilted to follow the cap).
        AddText(root.transform, "ФСБ", "Cap_Text_FSB",
            new Vector3(0f, 2.21f, 0.205f), new Vector3(-8f, 0f, 0f),
            48, 0.0035f, new Color(1f, 1f, 1f));

        // FSB text on the black T-shirt chest.
        AddText(root.transform, "ФСБ", "Chest_Text_FSB",
            new Vector3(0f, 1.56f, 0.315f), Vector3.zero,
            64, 0.006f, new Color(1f, 1f, 1f));

        // Small FSB text on the sleeve.
        AddText(root.transform, "ФСБ", "Sleeve_Text_FSB",
            new Vector3(-0.63f, 1.52f, 0.16f), new Vector3(0f, -35f, 0f),
            48, 0.003f, new Color(0.85f, 0.85f, 0.85f));

        SavePrefab(root, Form1Prefab);
    }

    [MenuItem("FSB/Build Form 2 - Uniform + Helmet")]
    public static void BuildForm2()
    {
        EnsureFolder(PrefabFolder);
        EnsureFolder(MaterialFolder);

        if (TryBuildForm2FromFBX())
        {
            return;
        }
        Debug.LogWarning("[FSB] No FSB FBX found (realistic or low-poly), building Form 2 procedurally.");

        Material skin = GetMaterial("Skin", new Color(0.85f, 0.62f, 0.45f));
        Material uniform = GetMaterial("Uniform_Green", new Color(0.23f, 0.33f, 0.16f));
        Material uniformDark = GetMaterial("Uniform_GreenDark", new Color(0.16f, 0.24f, 0.11f));
        Material helmetMat = GetMaterial("Helmet_Green", new Color(0.20f, 0.30f, 0.14f));
        Material vestMat = GetMaterial("Vest_DarkGreen", new Color(0.10f, 0.14f, 0.08f));
        Material beltMat = GetMaterial("Belt_Brown", new Color(0.25f, 0.16f, 0.08f));
        Material boots = GetMaterial("Black_Boots", new Color(0.03f, 0.03f, 0.03f));
        Material epaulette = GetMaterial("Epaulette_Yellow", new Color(0.85f, 0.65f, 0.15f));
        Material glove = GetMaterial("Gloves_Black", new Color(0.05f, 0.05f, 0.05f));

        GameObject root = CreateRoot(Form2Prefab, FSBCharacterForm.UniformHelmet,
            "Форма 2 — Зелёная форма + каска, надпись ФСБ");

        // Muscular body in greenish uniform (full sleeves, dark green pants).
        BuildMuscularBody(root.transform, skin, uniform, uniform, uniform,
            uniformDark, boots, skin, glove);

        // --- Belt ---
        AddPart(root.transform, PrimitiveType.Cylinder, "Belt",
            new Vector3(0f, 1.08f, 0f), new Vector3(0.66f, 0.10f, 0.44f), Vector3.zero, beltMat);
        AddPart(root.transform, PrimitiveType.Box, "Belt_Buckle",
            new Vector3(0f, 1.08f, 0.225f), new Vector3(0.12f, 0.08f, 0.03f), Vector3.zero, epaulette);

        // --- Tactical vest with pouches ---
        AddPart(root.transform, PrimitiveType.Box, "Vest_Front",
            new Vector3(0f, 1.45f, 0.27f), new Vector3(0.56f, 0.52f, 0.12f), Vector3.zero, vestMat);
        AddPart(root.transform, PrimitiveType.Box, "Vest_Pouch_L",
            new Vector3(-0.15f, 1.32f, 0.34f), new Vector3(0.16f, 0.16f, 0.06f), Vector3.zero, uniformDark);
        AddPart(root.transform, PrimitiveType.Box, "Vest_Pouch_R",
            new Vector3(0.15f, 1.32f, 0.34f), new Vector3(0.16f, 0.16f, 0.06f), Vector3.zero, uniformDark);
        AddPart(root.transform, PrimitiveType.Box, "Vest_Pouch_C",
            new Vector3(0f, 1.52f, 0.34f), new Vector3(0.20f, 0.12f, 0.06f), Vector3.zero, uniformDark);

        // --- Epaulettes (shoulder boards) ---
        AddPart(root.transform, PrimitiveType.Box, "Epaulette_L",
            new Vector3(-0.50f, 1.72f, 0f), new Vector3(0.22f, 0.03f, 0.16f), Vector3.zero, epaulette);
        AddPart(root.transform, PrimitiveType.Box, "Epaulette_R",
            new Vector3(0.50f, 1.72f, 0f), new Vector3(0.22f, 0.03f, 0.16f), Vector3.zero, epaulette);

        // --- Collar ---
        AddPart(root.transform, PrimitiveType.Cylinder, "Collar",
            new Vector3(0f, 1.76f, 0f), new Vector3(0.26f, 0.10f, 0.26f), Vector3.zero, uniformDark);

        // --- Helmet ---
        AddPart(root.transform, PrimitiveType.Sphere, "Helmet_Top",
            new Vector3(0f, 2.10f, 0f), new Vector3(0.46f, 0.36f, 0.48f), Vector3.zero, helmetMat);
        AddPart(root.transform, PrimitiveType.Cylinder, "Helmet_Brim",
            new Vector3(0f, 2.02f, 0f), new Vector3(0.58f, 0.06f, 0.58f), Vector3.zero, helmetMat);
        AddPart(root.transform, PrimitiveType.Box, "Helmet_FrontBrim",
            new Vector3(0f, 2.02f, 0.26f), new Vector3(0.30f, 0.04f, 0.14f), Vector3.zero, helmetMat);
        AddPart(root.transform, PrimitiveType.Box, "Helmet_Strap_L",
            new Vector3(-0.19f, 1.90f, 0.05f), new Vector3(0.04f, 0.16f, 0.10f), Vector3.zero, vestMat);
        AddPart(root.transform, PrimitiveType.Box, "Helmet_Strap_R",
            new Vector3(0.19f, 1.90f, 0.05f), new Vector3(0.04f, 0.16f, 0.10f), Vector3.zero, vestMat);

        // FSB text on the chest (over the vest) and on the helmet.
        AddText(root.transform, "ФСБ", "Chest_Text_FSB",
            new Vector3(0f, 1.62f, 0.345f), Vector3.zero,
            64, 0.005f, new Color(1f, 0.9f, 0.3f));
        AddText(root.transform, "ФСБ", "Helmet_Text_FSB",
            new Vector3(0f, 2.12f, 0.245f), new Vector3(-10f, 0f, 0f),
            48, 0.0035f, new Color(1f, 1f, 1f));

        SavePrefab(root, Form2Prefab);
    }

    [MenuItem("FSB/Build Form 3 - Elegant + Glasses + Tie")]
    public static void BuildForm3()
    {
        EnsureFolder(PrefabFolder);
        EnsureFolder(MaterialFolder);

        if (TryBuildForm3FromFBX())
        {
            return;
        }
        Debug.LogWarning("[FSB] No FSB FBX found (realistic or low-poly), building Form 3 procedurally.");

        Material skin = GetMaterial("Skin", new Color(0.85f, 0.62f, 0.45f));
        Material suit = GetMaterial("Suit_Black", new Color(0.08f, 0.08f, 0.10f));
        Material suitPants = GetMaterial("Suit_Pants", new Color(0.07f, 0.07f, 0.09f));
        Material shirtWhite = GetMaterial("Shirt_White", new Color(0.96f, 0.96f, 0.96f));
        Material tieMat = GetMaterial("Tie_DarkRed", new Color(0.45f, 0.08f, 0.12f));
        Material shoes = GetMaterial("Shoes_Polished", new Color(0.04f, 0.04f, 0.04f));
        Material hairMat = GetMaterial("Hair_DarkBrown", new Color(0.16f, 0.10f, 0.06f));
        Material frameMat = GetMaterial("Glasses_Frame", new Color(0.05f, 0.05f, 0.05f));
        Material lensMat = GetLensMaterial();
        Material gold = GetMaterial("Gold", new Color(0.85f, 0.65f, 0.15f));

        GameObject root = CreateRoot(Form3Prefab, FSBCharacterForm.ElegantGlassesTie,
            "Форма 3 — Элегантный костюм, очки, галстук с надписью ФСБ");

        // Muscular body: black suit jacket base (black T-shirt base under the jacket).
        BuildMuscularBody(root.transform, skin, suit, suit, suit,
            suitPants, shoes, skin, skin);

        // --- White shirt front + lapels ---
        AddPart(root.transform, PrimitiveType.Box, "Shirt_Front",
            new Vector3(0f, 1.52f, 0.295f), new Vector3(0.20f, 0.52f, 0.04f), Vector3.zero, shirtWhite);
        AddPart(root.transform, PrimitiveType.Box, "Lapel_L",
            new Vector3(-0.16f, 1.58f, 0.30f), new Vector3(0.14f, 0.42f, 0.03f),
            new Vector3(0f, 0f, 12f), suitPants);
        AddPart(root.transform, PrimitiveType.Box, "Lapel_R",
            new Vector3(0.16f, 1.58f, 0.30f), new Vector3(0.14f, 0.42f, 0.03f),
            new Vector3(0f, 0f, -12f), suitPants);
        AddPart(root.transform, PrimitiveType.Box, "Shirt_Collar_L",
            new Vector3(-0.07f, 1.74f, 0.27f), new Vector3(0.10f, 0.08f, 0.03f),
            new Vector3(0f, 20f, 0f), shirtWhite);
        AddPart(root.transform, PrimitiveType.Box, "Shirt_Collar_R",
            new Vector3(0.07f, 1.74f, 0.27f), new Vector3(0.10f, 0.08f, 0.03f),
            new Vector3(0f, -20f, 0f), shirtWhite);

        // --- Tie with FSB text on the tie ---
        AddPart(root.transform, PrimitiveType.Box, "Tie_Knot",
            new Vector3(0f, 1.71f, 0.325f), new Vector3(0.09f, 0.09f, 0.045f), Vector3.zero, tieMat);
        AddPart(root.transform, PrimitiveType.Box, "Tie_Blade",
            new Vector3(0f, 1.42f, 0.325f), new Vector3(0.11f, 0.46f, 0.035f), Vector3.zero, tieMat);
        AddPart(root.transform, PrimitiveType.Box, "Tie_Tip",
            new Vector3(0f, 1.17f, 0.325f), new Vector3(0.11f, 0.08f, 0.035f),
            new Vector3(0f, 0f, 45f), tieMat);
        // FSB text directly on the tie blade.
        AddText(root.transform, "ФСБ", "Tie_Text_FSB",
            new Vector3(0f, 1.46f, 0.348f), Vector3.zero,
            48, 0.0016f, new Color(1f, 0.85f, 0.3f));

        // --- Pocket square + cufflinks ---
        AddPart(root.transform, PrimitiveType.Box, "PocketSquare",
            new Vector3(-0.28f, 1.60f, 0.30f), new Vector3(0.10f, 0.05f, 0.03f), Vector3.zero, shirtWhite);
        AddPart(root.transform, PrimitiveType.Sphere, "Cufflink_L",
            new Vector3(-0.72f, 0.86f, 0.10f), new Vector3(0.045f, 0.045f, 0.045f), Vector3.zero, gold);
        AddPart(root.transform, PrimitiveType.Sphere, "Cufflink_R",
            new Vector3(0.72f, 0.86f, 0.10f), new Vector3(0.045f, 0.045f, 0.045f), Vector3.zero, gold);

        // --- Hair ---
        AddPart(root.transform, PrimitiveType.Sphere, "Hair_Top",
            new Vector3(0f, 2.10f, -0.02f), new Vector3(0.36f, 0.26f, 0.38f), Vector3.zero, hairMat);
        AddPart(root.transform, PrimitiveType.Box, "Hair_Back",
            new Vector3(0f, 2.02f, -0.16f), new Vector3(0.32f, 0.22f, 0.08f), Vector3.zero, hairMat);

        // --- Glasses ---
        // Lenses (transparent) + black frames + bridge + temples.
        AddPart(root.transform, PrimitiveType.Box, "Lens_L",
            new Vector3(-0.085f, 2.01f, 0.175f), new Vector3(0.14f, 0.10f, 0.015f), Vector3.zero, lensMat);
        AddPart(root.transform, PrimitiveType.Box, "Lens_R",
            new Vector3(0.085f, 2.01f, 0.175f), new Vector3(0.14f, 0.10f, 0.015f), Vector3.zero, lensMat);
        AddPart(root.transform, PrimitiveType.Box, "Frame_L_Top",
            new Vector3(-0.085f, 2.065f, 0.18f), new Vector3(0.15f, 0.02f, 0.02f), Vector3.zero, frameMat);
        AddPart(root.transform, PrimitiveType.Box, "Frame_R_Top",
            new Vector3(0.085f, 2.065f, 0.18f), new Vector3(0.15f, 0.02f, 0.02f), Vector3.zero, frameMat);
        AddPart(root.transform, PrimitiveType.Box, "Frame_L_Bottom",
            new Vector3(-0.085f, 1.955f, 0.18f), new Vector3(0.15f, 0.02f, 0.02f), Vector3.zero, frameMat);
        AddPart(root.transform, PrimitiveType.Box, "Frame_R_Bottom",
            new Vector3(0.085f, 1.955f, 0.18f), new Vector3(0.15f, 0.02f, 0.02f), Vector3.zero, frameMat);
        AddPart(root.transform, PrimitiveType.Box, "Frame_L_Side",
            new Vector3(-0.16f, 2.01f, 0.18f), new Vector3(0.02f, 0.12f, 0.02f), Vector3.zero, frameMat);
        AddPart(root.transform, PrimitiveType.Box, "Frame_R_Side",
            new Vector3(0.16f, 2.01f, 0.18f), new Vector3(0.02f, 0.12f, 0.02f), Vector3.zero, frameMat);
        AddPart(root.transform, PrimitiveType.Cylinder, "Glasses_Bridge",
            new Vector3(0f, 2.02f, 0.18f), new Vector3(0.035f, 0.06f, 0.035f),
            new Vector3(0f, 0f, 90f), frameMat);
        AddPart(root.transform, PrimitiveType.Cylinder, "Temple_L",
            new Vector3(-0.17f, 2.02f, 0.08f), new Vector3(0.025f, 0.20f, 0.025f),
            new Vector3(90f, 0f, 0f), frameMat);
        AddPart(root.transform, PrimitiveType.Cylinder, "Temple_R",
            new Vector3(0.17f, 2.02f, 0.08f), new Vector3(0.025f, 0.20f, 0.025f),
            new Vector3(90f, 0f, 0f), frameMat);

        // Eyes behind the lenses.
        AddPart(root.transform, PrimitiveType.Sphere, "Eye_L",
            new Vector3(-0.085f, 2.01f, 0.16f), new Vector3(0.04f, 0.035f, 0.02f), Vector3.zero, skin);
        AddPart(root.transform, PrimitiveType.Sphere, "Eye_R",
            new Vector3(0.085f, 2.01f, 0.16f), new Vector3(0.04f, 0.035f, 0.02f), Vector3.zero, skin);

        SavePrefab(root, Form3Prefab);
    }

    [MenuItem("FSB/Build Form 4 - Uniform + Cap")]
    public static void BuildForm4()
    {
        EnsureFolder(PrefabFolder);
        EnsureFolder(MaterialFolder);

        if (TryBuildForm4FromFBX())
        {
            return;
        }
        Debug.LogWarning("[FSB] No FSB FBX found (realistic or low-poly), building Form 4 procedurally.");

        Material skin = GetMaterial("Skin", new Color(0.85f, 0.62f, 0.45f));
        Material uniform = GetMaterial("Uniform_Green", new Color(0.23f, 0.33f, 0.16f));
        Material uniformDark = GetMaterial("Uniform_GreenDark", new Color(0.16f, 0.24f, 0.11f));
        Material capMat = GetMaterial("Cap_GreenDark", new Color(0.10f, 0.14f, 0.07f));
        Material boots = GetMaterial("Black_Boots", new Color(0.03f, 0.03f, 0.03f));
        Material glove = GetMaterial("Gloves_Black", new Color(0.05f, 0.05f, 0.05f));

        GameObject root = CreateRoot(Form4Prefab, FSBCharacterForm.UniformCap,
            "Форма 4 — Зелёная форма + кепка, надпись ФСБ");

        BuildMuscularBody(root.transform, skin, uniform, uniform, uniform,
            uniformDark, boots, skin, glove);

        // Cap (procedural body is ~2.1 m tall, head centre ~2.00 m).
        AddPart(root.transform, PrimitiveType.Cylinder, "Cap_Top",
            new Vector3(0f, 2.16f, 0f), new Vector3(0.40f, 0.14f, 0.40f), Vector3.zero, capMat);
        AddPart(root.transform, PrimitiveType.Sphere, "Cap_Crown",
            new Vector3(0f, 2.22f, 0f), new Vector3(0.38f, 0.17f, 0.38f), Vector3.zero, capMat);
        AddPart(root.transform, PrimitiveType.Box, "Cap_Brim",
            new Vector3(0f, 2.10f, 0.24f), new Vector3(0.33f, 0.035f, 0.18f), Vector3.zero, capMat);

        AddText(root.transform, "ФСБ", "Cap_Text_FSB",
            new Vector3(0f, 2.17f, 0.20f), new Vector3(-8f, 0f, 0f),
            48, 0.0035f, new Color(1f, 1f, 1f));
        AddText(root.transform, "ФСБ", "Chest_Text_FSB",
            new Vector3(0f, 1.56f, 0.32f), Vector3.zero,
            64, 0.006f, new Color(1f, 1f, 1f));

        SavePrefab(root, Form4Prefab);
    }

    private static bool TryBuildForm4FromFBX()
    {
        bool usedPreferred;
        GameObject root = CreateFBXRoot(Form4Prefab, FSBCharacterForm.UniformCap,
            "Форма 4 — Зелёная форма + кепка ФСБ (реалистичная FBX-модель)",
            RealisticCapFbxPath, out usedPreferred);
        if (root == null)
        {
            return false;
        }
        if (usedPreferred)
        {
            // character_fsb_cap.fbx already includes the green uniform + cap:
            // only the ФСБ plates are added (fitted 1.80 m body, jacket
            // front surface ~Z +0.16, cap front ~Z +0.13 at ~1.80 m).
            AddText(root.transform, "ФСБ", "Chest_Text_FSB",
                new Vector3(0f, 1.42f, 0.168f), Vector3.zero,
                64, 0.0038f, new Color(1f, 1f, 1f));
            AddText(root.transform, "ФСБ", "Back_Text_FSB",
                new Vector3(0f, 1.42f, -0.168f), new Vector3(0f, 180f, 0f),
                64, 0.0038f, new Color(1f, 1f, 1f));
            AddText(root.transform, "ФСБ", "Cap_Text_FSB",
                new Vector3(0f, 1.795f, 0.138f), new Vector3(-8f, 0f, 0f),
                48, 0.002f, new Color(1f, 1f, 1f));
            SavePrefab(root, Form4Prefab);
            return true;
        }

        Material capMat = GetMaterial("Cap_GreenDark", new Color(0.10f, 0.14f, 0.07f));
        AddPart(root.transform, PrimitiveType.Cylinder, "Cap_Top",
            new Vector3(0f, 1.80f, 0f), new Vector3(0.23f, 0.08f, 0.23f), Vector3.zero, capMat);
        AddPart(root.transform, PrimitiveType.Sphere, "Cap_Crown",
            new Vector3(0f, 1.84f, 0f), new Vector3(0.21f, 0.10f, 0.21f), Vector3.zero, capMat);
        AddPart(root.transform, PrimitiveType.Box, "Cap_Brim",
            new Vector3(0f, 1.775f, 0.13f), new Vector3(0.19f, 0.02f, 0.11f), Vector3.zero, capMat);
        AddText(root.transform, "ФСБ", "Cap_Text_FSB",
            new Vector3(0f, 1.825f, 0.105f), new Vector3(-8f, 0f, 0f),
            48, 0.002f, new Color(1f, 1f, 1f));
        AddText(root.transform, "ФСБ", "Chest_Text_FSB",
            new Vector3(0f, 1.42f, 0.16f), Vector3.zero,
            64, 0.0038f, new Color(1f, 1f, 1f));

        SavePrefab(root, Form4Prefab);
        return true;
    }

    [MenuItem("FSB/Build Base Character Prefabs (FBX)")]
    public static void BuildBaseCharacterPrefabs()
    {
        EnsureFolder(CharacterPrefabFolder);

        // Realistic MakeHuman set (primary) + low-poly Drive set (reference).
        // Heights are the native heights of each skin (women ~1.60 m stay
        // 1.60 m; men are normalised to 1.80 m).
        string[] keys =
        {
            "character", "character_civilian", "character_bus", "character_taxi", "character_fsb",
            "character_woman_casual", "character_woman_elegant", "character_woman_dress",
            "character_woman_sport", "character_guy_polo", "character_guy_jacket",
            "character_muscular",
            "character_fsb_balaclava", "character_fsb_helmet", "character_fsb_cap",
            "citizen", "taxi_driver", "bus_driver", "fsb"
        };
        string[] paths =
        {
            "Assets/Resources/Models/character.fbx",
            "Assets/Resources/Models/character_civilian.fbx",
            "Assets/Resources/Models/character_bus.fbx",
            "Assets/Resources/Models/character_taxi.fbx",
            "Assets/Resources/Models/character_fsb.fbx",
            "Assets/Resources/Models/character_woman_casual.fbx",
            "Assets/Resources/Models/character_woman_elegant.fbx",
            "Assets/Resources/Models/character_woman_dress.fbx",
            "Assets/Resources/Models/character_woman_sport.fbx",
            "Assets/Resources/Models/character_guy_polo.fbx",
            "Assets/Resources/Models/character_guy_jacket.fbx",
            "Assets/Resources/Models/character_muscular.fbx",
            "Assets/Resources/Models/character_fsb_balaclava.fbx",
            "Assets/Resources/Models/character_fsb_helmet.fbx",
            "Assets/Resources/Models/character_fsb_cap.fbx",
            "Assets/Resources/Models/Characters/citizen.fbx",
            "Assets/Resources/Models/Characters/taxi_driver.fbx",
            "Assets/Resources/Models/Characters/bus_driver.fbx",
            "Assets/Resources/Models/Characters/fsb.fbx"
        };
        float[] heights =
        {
            1.80f, 1.80f, 1.80f, 1.80f, 1.80f,
            1.60f, 1.61f, 1.59f, 1.60f, 1.79f, 1.77f,
            1.80f,
            1.80f, 1.80f, 1.80f,
            1.80f, 1.80f, 1.80f, 1.80f
        };

        for (int i = 0; i < keys.Length; i++)
        {
            GameObject fbx = AssetDatabase.LoadAssetAtPath<GameObject>(paths[i]);
            if (fbx == null)
            {
                Debug.LogWarning("[FSB] FBX not found, skipping: " + paths[i]);
                continue;
            }
            GameObject root = new GameObject("Character_" + keys[i]);
            GameObject body = (GameObject)Object.Instantiate(fbx, root.transform);
            body.name = keys[i];
            body.transform.localPosition = Vector3.zero;
            body.transform.localRotation = Quaternion.identity;
            body.transform.localScale = Vector3.one;

            // Normalise to the skin's native height (feet at Y = 0, centred on XZ).
            FitBodyToHeight(body, heights[i]);

            if (body.GetComponent<Animator>() == null)
            {
                body.AddComponent<Animator>();
            }
            string prefabPath = CharacterPrefabFolder + "/Character_" + keys[i] + ".prefab";
            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);
            Debug.Log("[FSB] Base prefab saved: " + prefabPath);
        }
        AssetDatabase.Refresh();
    }

    // ------------------------------------------------------------ FBX forms
    // The body is normalised by FitBodyToHeight(): 1.80 m tall, feet at
    // Y = 0, centred on XZ, facing +Z. Add-on positions below assume that.
    // Realistic MakeHuman proportions (1.80 m man): head centre ~1.66 m,
    // eyes ~1.68 m, shoulders ~1.52 m, chest centre ~1.38 m, chest front
    // surface Z ~ +0.14, face front surface Z ~ +0.11.

    /// <summary>
    /// Creates the form root on a real FBX body.
    /// Prefers the realistic MakeHuman character_fsb.fbx; falls back to the
    /// low-poly Drive fsb.fbx. Returns null only if both are missing.
    /// </summary>
    private static GameObject CreateFBXRoot(string prefabName, FSBCharacterForm form, string label)
    {
        bool usedPreferred;
        return CreateFBXRoot(prefabName, form, label, RealisticFsbFbxPath, out usedPreferred);
    }

    /// <summary>
    /// Tries the form's own realistic body first (e.g. the green-uniform
    /// balaclava/helmet/cap FBX), then character_fsb.fbx, then the
    /// low-poly fsb.fbx. <paramref name="usedPreferred"/> is true only
    /// when the first body was used (its balaclava/helmet/cap is already
    /// part of the mesh, skinned to the Head bone).
    /// </summary>
    private static GameObject CreateFBXRoot(string prefabName, FSBCharacterForm form, string label,
        string preferredRealisticPath, out bool usedPreferred)
    {
        usedPreferred = false;
        GameObject root = CreateFBXRootFromPath(preferredRealisticPath, prefabName, form, label);
        if (root != null)
        {
            usedPreferred = true;
            return root;
        }
        if (!string.Equals(preferredRealisticPath, RealisticFsbFbxPath))
        {
            Debug.LogWarning("[FSB] Form body not found (" + preferredRealisticPath +
                "), trying " + RealisticFsbFbxPath);
            root = CreateFBXRootFromPath(RealisticFsbFbxPath, prefabName, form, label);
            if (root != null)
            {
                return root;
            }
        }
        Debug.LogWarning("[FSB] Realistic model not found (" + RealisticFsbFbxPath +
            "), trying low-poly fallback: " + FsbFbxPath);
        return CreateFBXRootFromPath(FsbFbxPath, prefabName, form, label);
    }

    private static GameObject CreateFBXRootFromPath(string fbxPath, string prefabName,
        FSBCharacterForm form, string label)
    {
        GameObject fbx = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
        if (fbx == null)
        {
            return null;
        }
        GameObject root = CreateRoot(prefabName, form, label);
        GameObject body = (GameObject)Object.Instantiate(fbx, root.transform);
        body.name = "FSB_Body_FBX";
        body.transform.localPosition = Vector3.zero;
        body.transform.localRotation = Quaternion.identity;
        body.transform.localScale = Vector3.one;

        // Normalise height/origin so the add-ons below sit correctly
        // regardless of the source model's exact size or pivot.
        FitBodyToHeight(body, TargetHeight);

        if (body.GetComponent<Animator>() == null)
        {
            body.AddComponent<Animator>();
        }
        return root;
    }

    /// <summary>
    /// Scales <paramref name="body"/> so its total renderer bounds are
    /// <paramref name="targetHeight"/> metres tall, then shifts it so the
    /// feet rest at Y = 0 and the bounds centre sits at XZ = 0 (the root
    /// is at the origin, unrotated, unit scale). No-op if the model has
    /// no renderers or an implausible height.
    /// </summary>
    private static void FitBodyToHeight(GameObject body, float targetHeight)
    {
        Bounds bounds;
        if (!TryGetBounds(body, out bounds) || bounds.size.y <= 0.01f)
        {
            Debug.LogWarning("[FSB] Could not measure body bounds, leaving as imported: " + body.name);
            return;
        }

        float scale = targetHeight / bounds.size.y;
        body.transform.localScale = Vector3.one * scale;

        if (TryGetBounds(body, out bounds))
        {
            Vector3 shift = new Vector3(-bounds.center.x, -bounds.min.y, -bounds.center.z);
            body.transform.position += shift;
            Debug.Log("[FSB] Fitted " + body.name + ": scale " + scale.ToString("0.###") +
                ", height " + targetHeight + " m, feet at Y = 0.");
        }
    }

    private static bool TryGetBounds(GameObject go, out Bounds bounds)
    {
        bounds = new Bounds();
        bool found = false;
        Renderer[] renderers = go.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            if (!found)
            {
                bounds = renderers[i].bounds;
                found = true;
            }
            else
            {
                bounds.Encapsulate(renderers[i].bounds);
            }
        }
        return found;
    }

    private static bool TryBuildForm1FromFBX()
    {
        bool usedPreferred;
        GameObject root = CreateFBXRoot(Form1Prefab, FSBCharacterForm.BalaclavaCap,
            "Форма 1 — Балаклава + зелёная форма ФСБ (реалистичная FBX-модель)",
            RealisticBalaclavaFbxPath, out usedPreferred);
        if (root == null)
        {
            return false;
        }
        if (usedPreferred)
        {
            // character_fsb_balaclava.fbx already has the balaclava (with
            // eye/mouth holes, skinned to Head) and the green uniform:
            // only the ФСБ plates are added (fitted 1.80 m body, jacket
            // front surface ~Z +0.16, back ~Z -0.16).
            AddText(root.transform, "ФСБ", "Chest_Text_FSB",
                new Vector3(0f, 1.42f, 0.168f), Vector3.zero,
                64, 0.0038f, new Color(1f, 1f, 1f));
            AddText(root.transform, "ФСБ", "Back_Text_FSB",
                new Vector3(0f, 1.42f, -0.168f), new Vector3(0f, 180f, 0f),
                64, 0.0038f, new Color(1f, 1f, 1f));
            SavePrefab(root, Form1Prefab);
            return true;
        }
        Material capMat = GetMaterial("Cap_Black", new Color(0.06f, 0.06f, 0.07f));
        Material balaclava = GetMaterial("Balaclava_Black", new Color(0.04f, 0.04f, 0.04f));
        Material eyeWhite = GetMaterial("Eye_White", new Color(0.95f, 0.95f, 0.95f));
        Material eyeDark = GetMaterial("Eye_Dark", new Color(0.05f, 0.05f, 0.05f));

        // Balaclava: a black shell slightly larger than the head
        // (head centre ~1.66 m after fitting to 1.80 m; head front ~Z +0.10).
        AddPart(root.transform, PrimitiveType.Sphere, "Balaclava_Head",
            new Vector3(0f, 1.66f, 0.005f), new Vector3(0.21f, 0.26f, 0.23f), Vector3.zero, balaclava);

        // Eye openings on the balaclava front.
        AddPart(root.transform, PrimitiveType.Sphere, "Eye_L",
            new Vector3(-0.038f, 1.68f, 0.108f), new Vector3(0.040f, 0.028f, 0.018f), Vector3.zero, eyeWhite);
        AddPart(root.transform, PrimitiveType.Sphere, "Eye_R",
            new Vector3(0.038f, 1.68f, 0.108f), new Vector3(0.040f, 0.028f, 0.018f), Vector3.zero, eyeWhite);
        AddPart(root.transform, PrimitiveType.Sphere, "Pupil_L",
            new Vector3(-0.038f, 1.68f, 0.122f), new Vector3(0.018f, 0.018f, 0.010f), Vector3.zero, eyeDark);
        AddPart(root.transform, PrimitiveType.Sphere, "Pupil_R",
            new Vector3(0.038f, 1.68f, 0.122f), new Vector3(0.018f, 0.018f, 0.010f), Vector3.zero, eyeDark);

        // Cap over the balaclava (head top ~1.80 m).
        AddPart(root.transform, PrimitiveType.Cylinder, "Cap_Top",
            new Vector3(0f, 1.81f, 0f), new Vector3(0.23f, 0.09f, 0.23f), Vector3.zero, capMat);
        AddPart(root.transform, PrimitiveType.Sphere, "Cap_Crown",
            new Vector3(0f, 1.85f, 0f), new Vector3(0.21f, 0.11f, 0.21f), Vector3.zero, capMat);
        AddPart(root.transform, PrimitiveType.Box, "Cap_Brim",
            new Vector3(0f, 1.785f, 0.135f), new Vector3(0.19f, 0.022f, 0.11f), Vector3.zero, capMat);

        AddText(root.transform, "ФСБ", "Cap_Text_FSB",
            new Vector3(0f, 1.83f, 0.108f), new Vector3(-8f, 0f, 0f),
            48, 0.0022f, new Color(1f, 1f, 1f));
        // FSB text on the suit chest (chest front ~Z +0.14 at 1.38 m).
        AddText(root.transform, "ФСБ", "Chest_Text_FSB",
            new Vector3(0f, 1.40f, 0.158f), Vector3.zero,
            64, 0.0038f, new Color(1f, 1f, 1f));

        SavePrefab(root, Form1Prefab);
        return true;
    }

    private static bool TryBuildForm2FromFBX()
    {
        bool usedPreferred;
        GameObject root = CreateFBXRoot(Form2Prefab, FSBCharacterForm.UniformHelmet,
            "Форма 2 — Зелёная форма + каска (реалистичная FBX-модель)",
            RealisticHelmetFbxPath, out usedPreferred);
        if (root == null)
        {
            return false;
        }
        if (usedPreferred)
        {
            // character_fsb_helmet.fbx already has the helmet (skinned to
            // Head) and the green uniform: only the ФСБ plates are added.
            AddText(root.transform, "ФСБ", "Chest_Text_FSB",
                new Vector3(0f, 1.44f, 0.17f), Vector3.zero,
                64, 0.0038f, new Color(1f, 0.9f, 0.3f));
            AddText(root.transform, "ФСБ", "Back_Text_FSB",
                new Vector3(0f, 1.44f, -0.158f), new Vector3(0f, 180f, 0f),
                64, 0.0038f, new Color(1f, 0.9f, 0.3f));
            AddText(root.transform, "ФСБ", "Helmet_Text_FSB",
                new Vector3(0f, 1.78f, 0.152f), new Vector3(-14f, 0f, 0f),
                48, 0.002f, new Color(1f, 1f, 1f));
            SavePrefab(root, Form2Prefab);
            return true;
        }
        Material helmetMat = GetMaterial("Helmet_Green", new Color(0.20f, 0.30f, 0.14f));
        Material uniform = GetMaterial("Uniform_Green", new Color(0.23f, 0.33f, 0.16f));
        Material epaulette = GetMaterial("Epaulette_Yellow", new Color(0.85f, 0.65f, 0.15f));

        // Green uniform chest panel over the suit jacket
        // (chest front ~Z +0.14; panel front face at ~Z +0.155).
        AddPart(root.transform, PrimitiveType.Box, "Uniform_ChestPlate",
            new Vector3(0f, 1.36f, 0.135f), new Vector3(0.34f, 0.38f, 0.04f), Vector3.zero, uniform);
        // Yellow shoulder boards (shoulder line ~1.52 m, half-width ~0.21 m).
        AddPart(root.transform, PrimitiveType.Box, "Epaulette_L",
            new Vector3(-0.205f, 1.525f, 0f), new Vector3(0.13f, 0.018f, 0.10f), Vector3.zero, epaulette);
        AddPart(root.transform, PrimitiveType.Box, "Epaulette_R",
            new Vector3(0.205f, 1.525f, 0f), new Vector3(0.13f, 0.018f, 0.10f), Vector3.zero, epaulette);

        // Helmet over the head (head top ~1.80 m).
        AddPart(root.transform, PrimitiveType.Sphere, "Helmet_Top",
            new Vector3(0f, 1.80f, 0f), new Vector3(0.27f, 0.19f, 0.29f), Vector3.zero, helmetMat);
        AddPart(root.transform, PrimitiveType.Cylinder, "Helmet_Brim",
            new Vector3(0f, 1.735f, 0f), new Vector3(0.33f, 0.028f, 0.33f), Vector3.zero, helmetMat);
        AddPart(root.transform, PrimitiveType.Box, "Helmet_FrontBrim",
            new Vector3(0f, 1.735f, 0.145f), new Vector3(0.20f, 0.022f, 0.09f), Vector3.zero, helmetMat);

        AddText(root.transform, "ФСБ", "Chest_Text_FSB",
            new Vector3(0f, 1.42f, 0.160f), Vector3.zero,
            64, 0.0035f, new Color(1f, 0.9f, 0.3f));
        AddText(root.transform, "ФСБ", "Helmet_Text_FSB",
            new Vector3(0f, 1.805f, 0.138f), new Vector3(-10f, 0f, 0f),
            48, 0.0022f, new Color(1f, 1f, 1f));

        SavePrefab(root, Form2Prefab);
        return true;
    }

    private static bool TryBuildForm3FromFBX()
    {
        GameObject root = CreateFBXRoot(Form3Prefab, FSBCharacterForm.ElegantGlassesTie,
            "Форма 3 — Элегантный + очки + галстук ФСБ (реалистичная FBX-модель)");
        if (root == null)
        {
            return false;
        }
        Material shirtWhite = GetMaterial("Shirt_White", new Color(0.96f, 0.96f, 0.96f));
        Material suit = GetMaterial("Suit_Black", new Color(0.08f, 0.08f, 0.10f));
        Material tieMat = GetMaterial("Tie_DarkRed", new Color(0.45f, 0.08f, 0.12f));
        Material frameMat = GetMaterial("Glasses_Frame", new Color(0.05f, 0.05f, 0.05f));
        Material lensMat = GetLensMaterial();

        // The realistic character_fsb.fbx already wears an elegant suit;
        // the add-ons below sharpen the look: white shirt front + lapels
        // (chest front ~Z +0.14, neckline ~1.52 m).
        AddPart(root.transform, PrimitiveType.Box, "Shirt_Front",
            new Vector3(0f, 1.40f, 0.142f), new Vector3(0.11f, 0.30f, 0.02f), Vector3.zero, shirtWhite);
        AddPart(root.transform, PrimitiveType.Box, "Lapel_L",
            new Vector3(-0.085f, 1.42f, 0.143f), new Vector3(0.07f, 0.28f, 0.015f),
            new Vector3(0f, 0f, 12f), suit);
        AddPart(root.transform, PrimitiveType.Box, "Lapel_R",
            new Vector3(0.085f, 1.42f, 0.143f), new Vector3(0.07f, 0.28f, 0.015f),
            new Vector3(0f, 0f, -12f), suit);

        // Tie with FSB text on the tie blade.
        AddPart(root.transform, PrimitiveType.Box, "Tie_Knot",
            new Vector3(0f, 1.53f, 0.158f), new Vector3(0.045f, 0.05f, 0.025f), Vector3.zero, tieMat);
        AddPart(root.transform, PrimitiveType.Box, "Tie_Blade",
            new Vector3(0f, 1.33f, 0.155f), new Vector3(0.06f, 0.34f, 0.018f), Vector3.zero, tieMat);
        AddText(root.transform, "ФСБ", "Tie_Text_FSB",
            new Vector3(0f, 1.36f, 0.168f), Vector3.zero,
            48, 0.0012f, new Color(1f, 0.85f, 0.3f));

        // Glasses on the real face (eyes ~1.68 m, face front ~Z +0.10).
        AddPart(root.transform, PrimitiveType.Box, "Lens_L",
            new Vector3(-0.038f, 1.68f, 0.115f), new Vector3(0.058f, 0.042f, 0.008f), Vector3.zero, lensMat);
        AddPart(root.transform, PrimitiveType.Box, "Lens_R",
            new Vector3(0.038f, 1.68f, 0.115f), new Vector3(0.058f, 0.042f, 0.008f), Vector3.zero, lensMat);
        AddPart(root.transform, PrimitiveType.Box, "Frame_L_Top",
            new Vector3(-0.038f, 1.704f, 0.118f), new Vector3(0.062f, 0.009f, 0.012f), Vector3.zero, frameMat);
        AddPart(root.transform, PrimitiveType.Box, "Frame_R_Top",
            new Vector3(0.038f, 1.704f, 0.118f), new Vector3(0.062f, 0.009f, 0.012f), Vector3.zero, frameMat);
        AddPart(root.transform, PrimitiveType.Box, "Frame_L_Bottom",
            new Vector3(-0.038f, 1.656f, 0.118f), new Vector3(0.062f, 0.009f, 0.012f), Vector3.zero, frameMat);
        AddPart(root.transform, PrimitiveType.Box, "Frame_R_Bottom",
            new Vector3(0.038f, 1.656f, 0.118f), new Vector3(0.062f, 0.009f, 0.012f), Vector3.zero, frameMat);
        AddPart(root.transform, PrimitiveType.Box, "Frame_L_Side",
            new Vector3(-0.068f, 1.68f, 0.118f), new Vector3(0.009f, 0.05f, 0.012f), Vector3.zero, frameMat);
        AddPart(root.transform, PrimitiveType.Box, "Frame_R_Side",
            new Vector3(0.068f, 1.68f, 0.118f), new Vector3(0.009f, 0.05f, 0.012f), Vector3.zero, frameMat);
        AddPart(root.transform, PrimitiveType.Cylinder, "Glasses_Bridge",
            new Vector3(0f, 1.685f, 0.118f), new Vector3(0.016f, 0.032f, 0.016f),
            new Vector3(0f, 0f, 90f), frameMat);
        AddPart(root.transform, PrimitiveType.Cylinder, "Temple_L",
            new Vector3(-0.072f, 1.69f, 0.07f), new Vector3(0.012f, 0.10f, 0.012f),
            new Vector3(90f, 0f, 0f), frameMat);
        AddPart(root.transform, PrimitiveType.Cylinder, "Temple_R",
            new Vector3(0.072f, 1.69f, 0.07f), new Vector3(0.012f, 0.10f, 0.012f),
            new Vector3(90f, 0f, 0f), frameMat);

        SavePrefab(root, Form3Prefab);
        return true;
    }

    [MenuItem("FSB/Build Showcase Scene Only")]
    public static void BuildShowcaseSceneOnly()
    {
        BuildShowcaseScene();
        AssetDatabase.Refresh();
    }

    // ------------------------------------------------------------- body core

    /// <summary>
    /// Builds a muscular humanoid (~2.1 m tall, facing +Z) from primitives.
    /// Materials are injected so each form can re-skin the same body.
    /// </summary>
    private static void BuildMuscularBody(Transform root, Material headMat, Material torsoMat,
        Material upperArmMat, Material lowerArmMat, Material pantsMat, Material bootsMat,
        Material skinMat, Material handMat)
    {
        // Boots
        AddPart(root, PrimitiveType.Box, "Boot_L",
            new Vector3(-0.18f, 0.06f, 0.04f), new Vector3(0.22f, 0.12f, 0.36f), Vector3.zero, bootsMat);
        AddPart(root, PrimitiveType.Box, "Boot_R",
            new Vector3(0.18f, 0.06f, 0.04f), new Vector3(0.22f, 0.12f, 0.36f), Vector3.zero, bootsMat);

        // Shins + thighs (thick, muscular)
        AddPart(root, PrimitiveType.Capsule, "Shin_L",
            new Vector3(-0.20f, 0.38f, 0f), new Vector3(0.26f, 0.42f, 0.26f), Vector3.zero, pantsMat);
        AddPart(root, PrimitiveType.Capsule, "Shin_R",
            new Vector3(0.20f, 0.38f, 0f), new Vector3(0.26f, 0.42f, 0.26f), Vector3.zero, pantsMat);
        AddPart(root, PrimitiveType.Capsule, "Thigh_L",
            new Vector3(-0.21f, 0.78f, 0f), new Vector3(0.36f, 0.52f, 0.36f), Vector3.zero, pantsMat);
        AddPart(root, PrimitiveType.Capsule, "Thigh_R",
            new Vector3(0.21f, 0.78f, 0f), new Vector3(0.36f, 0.52f, 0.36f), Vector3.zero, pantsMat);

        // Hips
        AddPart(root, PrimitiveType.Box, "Hips",
            new Vector3(0f, 1.04f, 0f), new Vector3(0.62f, 0.26f, 0.38f), Vector3.zero, pantsMat);

        // Torso (wide muscular capsule) + chest + abs
        AddPart(root, PrimitiveType.Capsule, "Torso",
            new Vector3(0f, 1.46f, 0f), new Vector3(0.98f, 0.72f, 0.56f), Vector3.zero, torsoMat);
        AddPart(root, PrimitiveType.Sphere, "Pec_L",
            new Vector3(-0.20f, 1.56f, 0.20f), new Vector3(0.34f, 0.24f, 0.20f), Vector3.zero, torsoMat);
        AddPart(root, PrimitiveType.Sphere, "Pec_R",
            new Vector3(0.20f, 1.56f, 0.20f), new Vector3(0.34f, 0.24f, 0.20f), Vector3.zero, torsoMat);
        AddPart(root, PrimitiveType.Box, "Abs",
            new Vector3(0f, 1.24f, 0.24f), new Vector3(0.46f, 0.28f, 0.10f), Vector3.zero, torsoMat);
        AddPart(root, PrimitiveType.Box, "Back",
            new Vector3(0f, 1.48f, -0.24f), new Vector3(0.70f, 0.55f, 0.10f), Vector3.zero, torsoMat);

        // Neck + head
        AddPart(root, PrimitiveType.Cylinder, "Neck",
            new Vector3(0f, 1.80f, 0f), new Vector3(0.18f, 0.16f, 0.18f), Vector3.zero, skinMat);
        AddPart(root, PrimitiveType.Sphere, "Head",
            new Vector3(0f, 2.00f, 0f), new Vector3(0.34f, 0.38f, 0.36f), Vector3.zero, headMat);
        AddPart(root, PrimitiveType.Sphere, "Jaw",
            new Vector3(0f, 1.90f, 0.06f), new Vector3(0.26f, 0.18f, 0.26f), Vector3.zero, headMat);

        // Shoulders (deltoids)
        AddPart(root, PrimitiveType.Sphere, "Shoulder_L",
            new Vector3(-0.52f, 1.68f, 0f), new Vector3(0.34f, 0.34f, 0.34f), Vector3.zero, upperArmMat);
        AddPart(root, PrimitiveType.Sphere, "Shoulder_R",
            new Vector3(0.52f, 1.68f, 0f), new Vector3(0.34f, 0.34f, 0.34f), Vector3.zero, upperArmMat);

        // Upper arms (thick biceps) + biceps bulge
        AddPart(root, PrimitiveType.Capsule, "UpperArm_L",
            new Vector3(-0.63f, 1.44f, 0f), new Vector3(0.30f, 0.52f, 0.30f),
            new Vector3(0f, 0f, 8f), upperArmMat);
        AddPart(root, PrimitiveType.Capsule, "UpperArm_R",
            new Vector3(0.63f, 1.44f, 0f), new Vector3(0.30f, 0.52f, 0.30f),
            new Vector3(0f, 0f, -8f), upperArmMat);
        AddPart(root, PrimitiveType.Sphere, "Biceps_L",
            new Vector3(-0.64f, 1.52f, 0.10f), new Vector3(0.24f, 0.30f, 0.24f), Vector3.zero, upperArmMat);
        AddPart(root, PrimitiveType.Sphere, "Biceps_R",
            new Vector3(0.64f, 1.52f, 0.10f), new Vector3(0.24f, 0.30f, 0.24f), Vector3.zero, upperArmMat);

        // Forearms + hands
        AddPart(root, PrimitiveType.Capsule, "Forearm_L",
            new Vector3(-0.70f, 1.06f, 0.02f), new Vector3(0.26f, 0.48f, 0.26f),
            new Vector3(0f, 0f, 5f), lowerArmMat);
        AddPart(root, PrimitiveType.Capsule, "Forearm_R",
            new Vector3(0.70f, 1.06f, 0.02f), new Vector3(0.26f, 0.48f, 0.26f),
            new Vector3(0f, 0f, -5f), lowerArmMat);
        AddPart(root, PrimitiveType.Sphere, "Hand_L",
            new Vector3(-0.73f, 0.78f, 0.04f), new Vector3(0.18f, 0.22f, 0.18f), Vector3.zero, handMat);
        AddPart(root, PrimitiveType.Sphere, "Hand_R",
            new Vector3(0.73f, 0.78f, 0.04f), new Vector3(0.18f, 0.22f, 0.18f), Vector3.zero, handMat);
    }

    // ---------------------------------------------------------------- helpers

    private static GameObject CreateRoot(string prefabName, FSBCharacterForm form, string label)
    {
        GameObject root = new GameObject(prefabName);
        FSBCharacter character = root.AddComponent<FSBCharacter>();
        character.form = form;
        character.displayName = prefabName;
        character.autoRotate = false;
        Debug.Log("[FSB] Building " + label);
        return root;
    }

    private static void SavePrefab(GameObject root, string prefabName)
    {
        string path = PrefabFolder + "/" + prefabName + ".prefab";
        PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
        Debug.Log("[FSB] Prefab saved: " + path);
    }

    private static GameObject AddPart(Transform parent, PrimitiveType type, string partName,
        Vector3 localPos, Vector3 localScale, Vector3 localEuler, Material material)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = partName;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localRotation = Quaternion.Euler(localEuler);
        go.transform.localScale = localScale;

        Collider collider = go.GetComponent<Collider>();
        if (collider != null)
        {
            Object.DestroyImmediate(collider);
        }

        if (material != null)
        {
            Renderer renderer = go.GetComponent<Renderer>();
            if (renderer != null)
            {
                renderer.sharedMaterial = material;
            }
        }
        return go;
    }

    private static void AddText(Transform parent, string text, string objectName,
        Vector3 localPos, Vector3 localEuler, int fontSize, float characterSize, Color color)
    {
        GameObject go = new GameObject(objectName);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localRotation = Quaternion.Euler(localEuler);
        go.transform.localScale = Vector3.one;

        TextMesh textMesh = go.AddComponent<TextMesh>();
        textMesh.text = text;
        textMesh.fontSize = fontSize;
        textMesh.characterSize = characterSize;
        textMesh.fontStyle = FontStyle.Bold;
        textMesh.alignment = TextAlignment.Center;
        textMesh.anchor = TextAnchor.MiddleCenter;
        textMesh.color = color;
        textMesh.richText = false;

        Font builtinFont = Resources.GetBuiltinResource<Font>("Arial.ttf");
        if (builtinFont != null)
        {
            textMesh.font = builtinFont;
        }
    }

    private static Material GetMaterial(string materialName, Color color)
    {
        EnsureFolder(MaterialFolder);
        string path = MaterialFolder + "/" + materialName + ".mat";
        Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing != null)
        {
            existing.color = color;
            return existing;
        }

        Shader shader = Shader.Find("Standard");
        if (shader == null)
        {
            shader = Shader.Find("Legacy Shaders/Diffuse");
        }
        if (shader == null)
        {
            shader = Shader.Find("Unlit/Color");
        }

        Material material = new Material(shader);
        material.color = color;
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    private static Material GetLensMaterial()
    {
        EnsureFolder(MaterialFolder);
        string path = MaterialFolder + "/Lens_Glasses.mat";
        Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing != null)
        {
            return existing;
        }

        Shader shader = Shader.Find("Legacy Shaders/Transparent/Diffuse");
        if (shader == null)
        {
            shader = Shader.Find("Standard");
        }
        if (shader == null)
        {
            shader = Shader.Find("Unlit/Color");
        }

        Material material = new Material(shader);
        material.color = new Color(0.65f, 0.82f, 0.92f, 0.35f);
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    private static void EnsureFolder(string folderPath)
    {
        if (AssetDatabase.IsValidFolder(folderPath))
        {
            return;
        }
        string parent = Path.GetDirectoryName(folderPath);
        string leaf = Path.GetFileName(folderPath);
        if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent))
        {
            EnsureFolder(parent);
        }
        AssetDatabase.CreateFolder(parent, leaf);
    }

    // ------------------------------------------------------------------ scene

    private static void BuildShowcaseScene()
    {
        EnsureFolder(SceneFolder);
        EnsureFolder(PrefabFolder);

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneSetupMode.Single);

        // Ground
        Material groundMat = GetMaterial("Ground_Grey", new Color(0.35f, 0.35f, 0.38f));
        GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.name = "Ground";
        ground.transform.localScale = new Vector3(4f, 4f, 4f);
        Renderer groundRenderer = ground.GetComponent<Renderer>();
        if (groundRenderer != null)
        {
            groundRenderer.sharedMaterial = groundMat;
        }

        // Directional light
        GameObject lightObject = new GameObject("Directional Light");
        Light light = lightObject.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.1f;
        lightObject.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

        // Camera
        GameObject cameraObject = new GameObject("Main Camera");
        Camera camera = cameraObject.AddComponent<Camera>();
        camera.transform.position = new Vector3(0f, 1.7f, 6.2f);
        camera.transform.LookAt(new Vector3(0f, 1.1f, 0f));
        cameraObject.tag = "MainCamera";

        // Place the four prefabs side by side.
        string[] prefabNames = { Form1Prefab, Form2Prefab, Form3Prefab, Form4Prefab };
        float[] positionsX = { -3.3f, -1.1f, 1.1f, 3.3f };
        for (int i = 0; i < prefabNames.Length; i++)
        {
            string prefabPath = PrefabFolder + "/" + prefabNames[i] + ".prefab";
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab == null)
            {
                Debug.LogWarning("[FSB] Prefab not found, skipping in scene: " + prefabPath +
                    " (run FSB > Build All 3 Characters first)");
                continue;
            }
            GameObject instance = (GameObject)Object.Instantiate(prefab);
            instance.transform.position = new Vector3(positionsX[i], 0f, 0f);
            instance.transform.rotation = Quaternion.identity;
        }

        string scenePath = SceneFolder + "/FSB_Characters.unity";
        EditorSceneManager.SaveScene(scene, scenePath);
        Debug.Log("[FSB] Showcase scene saved: " + scenePath);
    }
}
