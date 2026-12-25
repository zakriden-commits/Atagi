using UnityEditor;
using UnityEngine;

/// <summary>
/// Applies the FBX import settings from the Google Drive instruction
/// ("Atagi — персонажи — инструкции") to all character FBX files:
/// Humanoid rig, Scale Factor 1, no blend shapes / cameras / lights,
/// mesh compression off, Standard materials.
///
/// Files covered:
///   Realistic MakeHuman CC0 set (Assets/Resources/Models/):
///     character.fbx, character_civilian.fbx, character_bus.fbx,
///     character_taxi.fbx, character_fsb.fbx
///     (textures live in Assets/Resources/Models/Textures/character/,
///      the paths are already embedded in the FBX files)
///   Low-poly Drive set (Assets/Resources/Models/Characters/):
///     citizen.fbx, taxi_driver.fbx, bus_driver.fbx, fsb.fbx
///
/// Run once after cloning: menu FSB -> Setup FBX Import (Humanoid).
/// </summary>
public static class FBXImportSettings
{
    private static readonly string[] CharacterFbxPaths =
    {
        // Realistic MakeHuman models (primary)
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

        // Low-poly Google Drive models (fallback / reference)
        "Assets/Resources/Models/Characters/citizen.fbx",
        "Assets/Resources/Models/Characters/taxi_driver.fbx",
        "Assets/Resources/Models/Characters/bus_driver.fbx",
        "Assets/Resources/Models/Characters/fsb.fbx"
    };

    [MenuItem("FSB/Setup FBX Import (Humanoid)")]
    public static void SetupAll()
    {
        int done = 0;
        for (int i = 0; i < CharacterFbxPaths.Length; i++)
        {
            if (SetupOne(CharacterFbxPaths[i]))
            {
                done++;
            }
        }
        AssetDatabase.Refresh();
        Debug.Log("[FSB] FBX import settings applied to " + done + "/" + CharacterFbxPaths.Length + " files.");
    }

    private static bool SetupOne(string path)
    {
        ModelImporter importer = AssetDatabase.GetImporter(path) as ModelImporter;
        if (importer == null)
        {
            Debug.LogWarning("[FSB] FBX not found (importer is null): " + path);
            return false;
        }

        // Model tab (from the instruction doc)
        importer.globalScale = 1f;
        importer.useFileScale = true;
        importer.importBlendShapes = false;
        importer.importCameras = false;
        importer.importLights = false;
        importer.importNormals = ModelImporterNormals.Import;
        importer.importTangents = ModelImporterTangents.CalculateMikk;
        importer.meshCompression = ModelImporterMeshCompression.Off;
        importer.optimizeMesh = true;
        importer.addCollider = false;
        importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;

        // Rig tab
        importer.animationType = ModelImporterAnimationType.Human;
        importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;

        // Animation tab
        importer.importAnimation = true;

        importer.SaveAndReimport();
        Debug.Log("[FSB] Import settings set: " + path);
        return true;
    }
}
