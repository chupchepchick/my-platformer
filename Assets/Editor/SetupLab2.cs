#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using System.IO;
using System.Collections.Generic;

[InitializeOnLoad]
public static class SetupLab2
{
    static SetupLab2()
    {
        EditorApplication.delayCall += () =>
        {
            // Only auto-run if Level01 doesn't exist yet
            if (!File.Exists("Assets/Scenes/Level01.unity"))
            {
                ExecuteSetup();
            }
        };
    }

    [MenuItem("Lab2/Run Full Setup")]
    public static void ExecuteSetup()
    {
        Debug.Log("--- Starting Automated Setup for Lab 2 ---");
        try
        {
            SetupTileset();
            SetupSceneAndPrefabs();
            BuildGame();
            Debug.Log("--- Lab 2 Automated Setup Completed Successfully! ---");
        }
        catch (System.Exception ex)
        {
            Debug.LogError($"SetupLab2 Exception: {ex}");
        }
    }

    private static void SetupTileset()
    {
        string path = "Assets/Art/Tilesets/monochrome_tilemap_transparent_packed.png";
        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer != null)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.spritePixelsPerUnit = 16;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;

            // Generate 16x16 slices for 320x320 sheet (20x20 = 400 tiles)
            List<SpriteMetaData> metas = new List<SpriteMetaData>();
            int tileIndex = 0;
            for (int y = 320 - 16; y >= 0; y -= 16)
            {
                for (int x = 0; x < 320; x += 16)
                {
                    SpriteMetaData smd = new SpriteMetaData();
                    smd.name = $"tile_{tileIndex:D4}";
                    smd.rect = new Rect(x, y, 16, 16);
                    smd.pivot = new Vector2(0.5f, 0.5f);
                    smd.alignment = (int)SpriteAlignment.Center;
                    metas.Add(smd);
                    tileIndex++;
                }
            }
            importer.spritesheet = metas.ToArray();
            EditorUtility.SetDirty(importer);
            importer.SaveAndReimport();
            Debug.Log($"Tileset configured and sliced into {metas.Count} sprites.");
        }
        else
        {
            Debug.LogWarning("Tileset texture not found at: " + path);
        }
    }

    private static void SetupSceneAndPrefabs()
    {
        // 1. Create or open Level01 scene
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

        // 2. Setup Camera
        Camera cam = Camera.main;
        if (cam != null)
        {
            cam.orthographic = true;
            cam.orthographicSize = 5f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(30f / 255f, 30f / 255f, 36f / 255f, 1f); // #1E1E24
        }

        // 3. Load sliced sprites
        string path = "Assets/Art/Tilesets/monochrome_tilemap_transparent_packed.png";
        Object[] assets = AssetDatabase.LoadAllAssetsAtPath(path);
        Sprite groundSprite = null;
        Sprite bgSprite = null;

        foreach (var a in assets)
        {
            if (a is Sprite s)
            {
                if (groundSprite == null) groundSprite = s;
                if (s.name == "tile_0000") groundSprite = s;
                if (s.name == "tile_0020") bgSprite = s;
            }
        }

        // 4. Create Platform Prefab
        GameObject platformSource = new GameObject("Platform");
        SpriteRenderer pr = platformSource.AddComponent<SpriteRenderer>();
        if (groundSprite != null) pr.sprite = groundSprite;
        pr.sortingLayerName = "Environment";
        pr.orderInLayer = 0;
        BoxCollider2D col = platformSource.AddComponent<BoxCollider2D>();
        col.size = new Vector2(1f, 1f);

        string prefabPath = "Assets/Prefabs/Platform.prefab";
        if (!Directory.Exists("Assets/Prefabs")) Directory.CreateDirectory("Assets/Prefabs");
        GameObject platformPrefab = PrefabUtility.SaveAsPrefabAsset(platformSource, prefabPath);
        Object.DestroyImmediate(platformSource);
        Debug.Log("Platform prefab created at " + prefabPath);

        // 5. Create Containers
        GameObject env = new GameObject("ENV");
        env.transform.position = Vector3.zero;

        GameObject gameplay = new GameObject("GAMEPLAY");
        gameplay.transform.position = Vector3.zero;

        GameObject systems = new GameObject("SYSTEMS");
        systems.transform.position = Vector3.zero;

        // 6. Build Level in GAMEPLAY
        // Ground across screen: x = -8 to +8 at y = -4
        for (int x = -8; x <= 8; x++)
        {
            GameObject tile = (GameObject)PrefabUtility.InstantiatePrefab(platformPrefab, gameplay.transform);
            tile.transform.position = new Vector3(x, -4, 0);
        }

        // Platform 1 (left): 3 tiles at y = -2, x = -6 to -4
        for (int x = -6; x <= -4; x++)
        {
            GameObject tile = (GameObject)PrefabUtility.InstantiatePrefab(platformPrefab, gameplay.transform);
            tile.transform.position = new Vector3(x, -2, 0);
        }

        // Platform 2 (middle): 3 tiles at y = 0, x = -1 to 1
        for (int x = -1; x <= 1; x++)
        {
            GameObject tile = (GameObject)PrefabUtility.InstantiatePrefab(platformPrefab, gameplay.transform);
            tile.transform.position = new Vector3(x, 0, 0);
        }

        // Platform 3 (right): 3 tiles at y = 2, x = 4 to 6
        for (int x = 4; x <= 6; x++)
        {
            GameObject tile = (GameObject)PrefabUtility.InstantiatePrefab(platformPrefab, gameplay.transform);
            tile.transform.position = new Vector3(x, 2, 0);
        }

        // 7. Add Background element in ENV
        if (bgSprite != null)
        {
            GameObject bgObj = new GameObject("BackgroundTile");
            bgObj.transform.parent = env.transform;
            bgObj.transform.position = new Vector3(0, 0, 0);
            bgObj.transform.localScale = new Vector3(20, 15, 1);
            SpriteRenderer bgr = bgObj.AddComponent<SpriteRenderer>();
            bgr.sprite = bgSprite;
            bgr.sortingLayerName = "Background";
            bgr.color = new Color(0.2f, 0.2f, 0.25f, 0.4f);
        }

        // 8. Add LifecycleLoggers in SYSTEMS
        GameObject loggerA = new GameObject("LoggerA");
        loggerA.transform.parent = systems.transform;
        LifecycleLogger llA = loggerA.AddComponent<LifecycleLogger>();
        SerializedObject soA = new SerializedObject(llA);
        SerializedProperty spA = soA.FindProperty("label");
        if (spA != null) { spA.stringValue = "A"; soA.ApplyModifiedProperties(); }

        GameObject loggerB = new GameObject("LoggerB");
        loggerB.transform.parent = systems.transform;
        LifecycleLogger llB = loggerB.AddComponent<LifecycleLogger>();
        SerializedObject soB = new SerializedObject(llB);
        SerializedProperty spB = soB.FindProperty("label");
        if (spB != null) { spB.stringValue = "B"; soB.ApplyModifiedProperties(); }

        // 9. Save Scene
        string scenePath = "Assets/Scenes/Level01.unity";
        EditorSceneManager.SaveScene(scene, scenePath);
        Debug.Log("Scene saved at " + scenePath);

        // 10. Configure Build Scenes
        EditorBuildSettings.scenes = new EditorBuildSettingsScene[]
        {
            new EditorBuildSettingsScene(scenePath, true)
        };
    }

    [MenuItem("Lab2/Build Standalone Player")]
    public static void BuildGame()
    {
        string buildDir = "C:/Builds/MyPlatformer-lab02";
        if (!Directory.Exists(buildDir)) Directory.CreateDirectory(buildDir);

        string exePath = Path.Combine(buildDir, "MyPlatformer.exe");
        BuildPlayerOptions opts = new BuildPlayerOptions();
        opts.scenes = new string[] { "Assets/Scenes/Level01.unity" };
        opts.locationPathName = exePath;
        opts.target = BuildTarget.StandaloneWindows64;
        opts.options = BuildOptions.None;

        Debug.Log("Building standalone player to " + exePath);
        var report = BuildPipeline.BuildPlayer(opts);
        Debug.Log($"Build completed with result: {report.summary.result}, total size: {report.summary.totalSize} bytes");
    }
}
#endif
