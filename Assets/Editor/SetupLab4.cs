#if UNITY_EDITOR
using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using Unity.Cinemachine;

public static class SetupLab4
{
    [MenuItem("Lab4/Run Full Setup")]
    public static void RunSetup()
    {
        if (EditorApplication.isPlaying)
        {
            EditorApplication.isPlaying = false;
            Debug.LogWarning("Stopped Play mode. Please run Lab4 -> Run Full Setup again.");
            return;
        }

        Debug.Log("=== Starting Automated Setup for Lab 4 ===");
        try
        {
            // 1. Ensure tileset is sliced 16x16
            var tiles = LoadTilesetSprites();
            if (tiles.Count == 0)
            {
                Debug.LogError("Tileset sprites not found! Run Lab3/SetupTileset16x16 first.");
                return;
            }

            // 2. Create Tile assets, MainPalette, and GroundRuleTile
            RuleTile groundRuleTile = CreateRuleTileAndPalette(tiles);

            // 3. Setup Scene (Tilemaps, Level, Checkpoints, Lever, Cinemachine, Parallax)
            SetupLevelScene(tiles, groundRuleTile);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("=== Lab 4 Setup Completed Successfully! ===");
        }
        catch (Exception ex)
        {
            Debug.LogError($"SetupLab4 Failed: {ex}");
        }
    }

    private static Dictionary<string, Sprite> LoadTilesetSprites()
    {
        string path = "Assets/Art/Tilesets/monochrome_tilemap_transparent_packed.png";
        UnityEngine.Object[] assets = AssetDatabase.LoadAllAssetsAtPath(path);
        var dict = new Dictionary<string, Sprite>();
        if (assets != null)
        {
            foreach (var a in assets)
            {
                if (a is Sprite s)
                    dict[s.name] = s;
            }
        }
        return dict;
    }

    private static Tile CreateOrLoadTile(string name, Sprite sprite, Color color)
    {
        string folder = "Assets/Art/Tilesets/Tiles";
        if (!AssetDatabase.IsValidFolder(folder))
            AssetDatabase.CreateFolder("Assets/Art/Tilesets", "Tiles");

        string path = $"{folder}/{name}.asset";
        Tile tile = AssetDatabase.LoadAssetAtPath<Tile>(path);
        if (tile == null)
        {
            tile = ScriptableObject.CreateInstance<Tile>();
            AssetDatabase.CreateAsset(tile, path);
        }
        tile.sprite = sprite;
        tile.color = color;
        tile.colliderType = Tile.ColliderType.Sprite;
        EditorUtility.SetDirty(tile);
        return tile;
    }

    private static RuleTile CreateRuleTileAndPalette(Dictionary<string, Sprite> sprites)
    {
        // Create individual Tile assets for MainPalette
        string[] paletteTileNames = {
            "tile_0087", "tile_0088", "tile_0089",
            "tile_0107", "tile_0108", "tile_0109",
            "tile_0127", "tile_0128", "tile_0129",
            "tile_0122", // Spikes
            "tile_0013", "tile_0016", "tile_0017", "tile_0018", "tile_0036", "tile_0038", // Decor
            "tile_0188", "tile_0208" // Background
        };
        foreach (var tName in paletteTileNames)
        {
            if (sprites.TryGetValue(tName, out var sp))
                CreateOrLoadTile(tName, sp, Color.white);
        }

        // Create GroundRuleTile
        string ruleTilePath = "Assets/Art/Tilesets/GroundRuleTile.asset";
        RuleTile ruleTile = AssetDatabase.LoadAssetAtPath<RuleTile>(ruleTilePath);
        if (ruleTile == null)
        {
            ruleTile = ScriptableObject.CreateInstance<RuleTile>();
            AssetDatabase.CreateAsset(ruleTile, ruleTilePath);
        }

        sprites.TryGetValue("tile_0088", out var sTop);
        sprites.TryGetValue("tile_0108", out var sMid);
        sprites.TryGetValue("tile_0128", out var sBot);
        sprites.TryGetValue("tile_0107", out var sLeft);
        sprites.TryGetValue("tile_0109", out var sRight);
        sprites.TryGetValue("tile_0087", out var sTopLeft);
        sprites.TryGetValue("tile_0089", out var sTopRight);
        sprites.TryGetValue("tile_0127", out var sBotLeft);
        sprites.TryGetValue("tile_0129", out var sBotRight);

        ruleTile.m_DefaultSprite = sMid != null ? sMid : sTop;
        ruleTile.m_DefaultColliderType = Tile.ColliderType.Sprite;
        ruleTile.m_TilingRules.Clear();

        // Helper to add a 4-neighbor cardinal rule
        void AddRule(Sprite sp, int up, int down, int left, int right)
        {
            var r = new RuleTile.TilingRule();
            r.m_Sprites = new Sprite[] { sp };
            r.m_ColliderType = Tile.ColliderType.Sprite;
            r.m_NeighborPositions = new List<Vector3Int>
            {
                new Vector3Int(0, 1, 0),
                new Vector3Int(0, -1, 0),
                new Vector3Int(-1, 0, 0),
                new Vector3Int(1, 0, 0)
            };
            r.m_Neighbors = new List<int> { up, down, left, right };
            ruleTile.m_TilingRules.Add(r);
        }

        const int This = RuleTile.TilingRuleOutput.Neighbor.This;
        const int NotThis = RuleTile.TilingRuleOutput.Neighbor.NotThis;
        const int Any = 0;

        // 1. Middle (surrounded on all 4 sides)
        AddRule(sMid, This, This, This, This);
        // 2-5. Four outer corners
        AddRule(sTopLeft, NotThis, This, NotThis, This);
        AddRule(sTopRight, NotThis, This, This, NotThis);
        AddRule(sBotLeft, This, NotThis, NotThis, This);
        AddRule(sBotRight, This, NotThis, This, NotThis);
        // 6-9. Four edges
        AddRule(sTop, NotThis, This, Any, Any);
        AddRule(sBot, This, NotThis, Any, Any);
        AddRule(sLeft, Any, Any, NotThis, This);
        AddRule(sRight, Any, Any, This, NotThis);
        // 10. Default fallback (no conditions) — MUST BE LAST!
        var fallback = new RuleTile.TilingRule();
        fallback.m_Sprites = new Sprite[] { sTop != null ? sTop : sMid };
        fallback.m_ColliderType = Tile.ColliderType.Sprite;
        ruleTile.m_TilingRules.Add(fallback);

        EditorUtility.SetDirty(ruleTile);

        // Create MainPalette prefab if not exists
        string palettePath = "Assets/Art/Tilesets/MainPalette.prefab";
        if (AssetDatabase.LoadAssetAtPath<GameObject>(palettePath) == null)
        {
            GameObject palGo = new GameObject("MainPalette");
            Grid palGrid = palGo.AddComponent<Grid>();
            palGrid.cellSize = new Vector3(1, 1, 0);

            GameObject layerGo = new GameObject("Layer1");
            layerGo.transform.SetParent(palGo.transform, false);
            Tilemap palTm = layerGo.AddComponent<Tilemap>();
            layerGo.AddComponent<TilemapRenderer>();

            palTm.SetTile(new Vector3Int(0, 0, 0), ruleTile);
            int px = 1;
            foreach (var tName in paletteTileNames)
            {
                Tile t = AssetDatabase.LoadAssetAtPath<Tile>($"Assets/Art/Tilesets/Tiles/{tName}.asset");
                if (t != null)
                {
                    palTm.SetTile(new Vector3Int(px % 6, -(px / 6), 0), t);
                    px++;
                }
            }

            PrefabUtility.SaveAsPrefabAsset(palGo, palettePath);
            UnityEngine.Object.DestroyImmediate(palGo);
        }

        return ruleTile;
    }

    private static void SetupLevelScene(Dictionary<string, Sprite> sprites, RuleTile groundRuleTile)
    {
        string scenePath = "Assets/Scenes/Level01.unity";
        Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);

        Material unlitMat = AssetDatabase.GetBuiltinExtraResource<Material>("Sprites-Default.mat");

        int layerGround = LayerMask.NameToLayer("Ground");
        int layerHazard = LayerMask.NameToLayer("Hazard");
        int layerInteractable = LayerMask.NameToLayer("Interactable");

        // Containers
        GameObject env = GameObject.Find("ENV") ?? new GameObject("ENV");
        GameObject gameplay = GameObject.Find("GAMEPLAY") ?? new GameObject("GAMEPLAY");
        GameObject systems = GameObject.Find("SYSTEMS") ?? new GameObject("SYSTEMS");

        // Remove old individual Ground/Platform_* objects from Lab 2/3
        var toDestroy = new List<GameObject>();
        foreach (Transform child in gameplay.transform)
        {
            if (child.name.StartsWith("Ground") || child.name.StartsWith("Platform") || child.name == "BridgePlatform" || child.name.StartsWith("Checkpoint") || child.name == "Lever" || child.name == "FinishDoor")
                toDestroy.Add(child.gameObject);
        }
        foreach (var go in toDestroy)
            UnityEngine.Object.DestroyImmediate(go);

        // Remove old Grid if re-running
        Transform oldGrid = env.transform.Find("Grid");
        if (oldGrid != null) UnityEngine.Object.DestroyImmediate(oldGrid.gameObject);

        // 1. Create Grid & 4 Tilemaps under ENV
        GameObject gridGo = new GameObject("Grid");
        gridGo.transform.SetParent(env.transform, false);
        Grid grid = gridGo.AddComponent<Grid>();
        grid.cellSize = new Vector3(1, 1, 0);

        Tilemap CreateTilemapLayer(string name, string sortingLayer, int orderInLayer, int physicsLayer, Color tint)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(gridGo.transform, false);
            go.layer = physicsLayer;
            Tilemap tm = go.AddComponent<Tilemap>();
            tm.color = tint;
            TilemapRenderer tr = go.AddComponent<TilemapRenderer>();
            tr.sortingLayerName = sortingLayer;
            tr.sortingOrder = orderInLayer;
            if (unlitMat != null) tr.sharedMaterial = unlitMat;
            return tm;
        }

        // 4 Tilemaps: Background, Ground, Decor, Hazards
        Tilemap tmBackground = CreateTilemapLayer("Background", "Background", 10, 0, new Color(0.18f, 0.20f, 0.25f, 1f));
        Tilemap tmGround = CreateTilemapLayer("Ground", "Environment", 0, layerGround, new Color(0.45f, 0.49f, 0.56f, 1f));
        Tilemap tmDecor = CreateTilemapLayer("Decor", "Foreground", 0, 0, new Color(0.28f, 0.31f, 0.36f, 0.85f));
        Tilemap tmHazards = CreateTilemapLayer("Hazards", "Enemies", 0, layerHazard, new Color(1f, 59f / 255f, 48f / 255f, 1f)); // #FF3B30

        // Composite Collider setup on Ground
        TilemapCollider2D groundCol = tmGround.gameObject.AddComponent<TilemapCollider2D>();
        groundCol.compositeOperation = Collider2D.CompositeOperation.Merge;
        Rigidbody2D groundRb = tmGround.gameObject.AddComponent<Rigidbody2D>();
        groundRb.bodyType = RigidbodyType2D.Static;
        tmGround.gameObject.AddComponent<CompositeCollider2D>();

        // Hazard Collider + Script on Hazards
        TilemapCollider2D hazardCol = tmHazards.gameObject.AddComponent<TilemapCollider2D>();
        hazardCol.isTrigger = true;
        tmHazards.gameObject.AddComponent<Hazard>();

        // 2. Paint the 3-Beat Educational Level (x = -10 to 70)
        void FillGround(int xMin, int xMax, int yMin, int yMax)
        {
            for (int x = xMin; x <= xMax; x++)
                for (int y = yMin; y <= yMax; y++)
                    tmGround.SetTile(new Vector3Int(x, y, 0), groundRuleTile);
        }

        // Beat 1: Introduce (x = -10..15) — safe ground & small step, zero hazards
        FillGround(-10, 15, -6, -4);
        FillGround(-2, 1, -3, -3);   // Low step
        FillGround(5, 9, -3, -2);    // Higher safe step

        // Beat 2: Develop (x = 16..42) — gaps with #FF3B30 spikes
        FillGround(16, 19, -6, -4);
        // Pit 1: x = 20..22
        FillGround(20, 22, -6, -6);
        Tile spikeTile = AssetDatabase.LoadAssetAtPath<Tile>("Assets/Art/Tilesets/Tiles/tile_0122.asset");
        for (int x = 20; x <= 22; x++) tmHazards.SetTile(new Vector3Int(x, -5, 0), spikeTile);

        // Mid platform x = 23..29 (elevated y = -2)
        FillGround(23, 29, -6, -4);
        FillGround(25, 28, -2, -2);
        // Pit 2: x = 30..33
        FillGround(30, 33, -6, -6);
        for (int x = 30; x <= 33; x++) tmHazards.SetTile(new Vector3Int(x, -5, 0), spikeTile);
        FillGround(34, 48, -6, -4);

        // Beat 3: Twist (x = 49..70) — wide chasm requiring Lever to activate bridge!
        FillGround(49, 58, -6, -6);
        for (int x = 49; x <= 58; x++) tmHazards.SetTile(new Vector3Int(x, -5, 0), spikeTile);
        FillGround(59, 70, -6, -4);

        // Decor tiles (no collider, visually quieter)
        Tile bush1 = AssetDatabase.LoadAssetAtPath<Tile>("Assets/Art/Tilesets/Tiles/tile_0017.asset");
        Tile grass1 = AssetDatabase.LoadAssetAtPath<Tile>("Assets/Art/Tilesets/Tiles/tile_0018.asset");
        Tile rock1 = AssetDatabase.LoadAssetAtPath<Tile>("Assets/Art/Tilesets/Tiles/tile_0013.asset");
        Tile flower1 = AssetDatabase.LoadAssetAtPath<Tile>("Assets/Art/Tilesets/Tiles/tile_0016.asset");

        int[] decorXs = { -6, -3, 3, 12, 17, 26, 36, 40, 44, 61, 64 };
        Tile[] decorPool = { bush1, grass1, rock1, flower1 };
        for (int i = 0; i < decorXs.Length; i++)
        {
            int dx = decorXs[i];
            int dy = (dx == 26) ? -1 : -3;
            tmDecor.SetTile(new Vector3Int(dx, dy, 0), decorPool[i % decorPool.Length]);
        }

        // Background mid-ground pillars
        Tile bgPillar = AssetDatabase.LoadAssetAtPath<Tile>("Assets/Art/Tilesets/Tiles/tile_0188.asset");
        for (int x = -8; x <= 68; x += 6)
        {
            for (int y = -3; y <= 4; y++)
                tmBackground.SetTile(new Vector3Int(x, y, 0), bgPillar);
        }

        // 3. Checkpoints Prefab & Instances
        string cpPrefabPath = "Assets/Prefabs/Checkpoint.prefab";
        GameObject cpPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(cpPrefabPath);
        if (cpPrefab == null)
        {
            GameObject cpTemp = new GameObject("Checkpoint");
            SpriteRenderer cpsr = cpTemp.AddComponent<SpriteRenderer>();
            if (sprites.TryGetValue("tile_0057", out var cpSp)) cpsr.sprite = cpSp;
            if (unlitMat != null) cpsr.sharedMaterial = unlitMat;
            cpsr.color = new Color(76f / 255f, 201f / 255f, 240f / 255f, 0.9f);
            cpsr.sortingLayerName = "Environment";
            cpsr.sortingOrder = 2;
            BoxCollider2D cpCol = cpTemp.AddComponent<BoxCollider2D>();
            cpCol.isTrigger = true;
            cpCol.size = new Vector2(1f, 2f);
            cpTemp.AddComponent<Checkpoint>();
            cpPrefab = PrefabUtility.SaveAsPrefabAsset(cpTemp, cpPrefabPath);
            UnityEngine.Object.DestroyImmediate(cpTemp);
        }

        GameObject cp1 = (GameObject)PrefabUtility.InstantiatePrefab(cpPrefab, gameplay.transform);
        cp1.name = "Checkpoint_1";
        cp1.transform.position = new Vector3(16f, -3f, 0f);

        GameObject cp2 = (GameObject)PrefabUtility.InstantiatePrefab(cpPrefab, gameplay.transform);
        cp2.name = "Checkpoint_2";
        cp2.transform.position = new Vector3(41f, -3f, 0f);

        // 4. BridgePlatform (disabled initially) & Lever (Interactable layer)
        GameObject bridge = new GameObject("BridgePlatform");
        bridge.transform.SetParent(gameplay.transform, false);
        bridge.layer = layerGround;
        bridge.transform.position = new Vector3(53.5f, -4f, 0f);
        SpriteRenderer bsr = bridge.AddComponent<SpriteRenderer>();
        if (sprites.TryGetValue("tile_0088", out var brSp)) bsr.sprite = brSp;
        if (unlitMat != null) bsr.sharedMaterial = unlitMat;
        bsr.drawMode = SpriteDrawMode.Tiled;
        bsr.size = new Vector2(6f, 1f);
        bsr.color = new Color(0.30f, 0.79f, 0.94f, 1f); // Cyan-tinted bridge
        bsr.sortingLayerName = "Environment";
        BoxCollider2D bcol = bridge.AddComponent<BoxCollider2D>();
        bcol.size = new Vector2(6f, 1f);
        bridge.SetActive(false);

        GameObject lever = new GameObject("Lever");
        lever.transform.SetParent(gameplay.transform, false);
        lever.layer = layerInteractable;
        lever.transform.position = new Vector3(46f, -3f, 0f);
        SpriteRenderer lsr = lever.AddComponent<SpriteRenderer>();
        if (sprites.TryGetValue("tile_0203", out var lvSp)) lsr.sprite = lvSp;
        if (unlitMat != null) lsr.sharedMaterial = unlitMat;
        lsr.color = new Color(0.97f, 0.98f, 0.98f, 1f); // #F8F9FA
        lsr.sortingLayerName = "Environment";
        lsr.sortingOrder = 2;
        BoxCollider2D lcol = lever.AddComponent<BoxCollider2D>();
        lcol.isTrigger = true;
        lcol.size = new Vector2(1.2f, 1.2f);
        Lever leverScript = lever.AddComponent<Lever>();
        SerializedObject leverSo = new SerializedObject(leverScript);
        leverSo.FindProperty("target").objectReferenceValue = bridge;
        leverSo.ApplyModifiedProperties();

        // Finish Door visual
        GameObject finishDoor = new GameObject("FinishDoor");
        finishDoor.transform.SetParent(gameplay.transform, false);
        finishDoor.transform.position = new Vector3(66f, -3f, 0f);
        SpriteRenderer fsr = finishDoor.AddComponent<SpriteRenderer>();
        if (sprites.TryGetValue("tile_0059", out var fSp)) fsr.sprite = fSp;
        if (unlitMat != null) fsr.sharedMaterial = unlitMat;
        fsr.color = new Color(0.30f, 0.79f, 0.94f, 1f);
        fsr.sortingLayerName = "Environment";
        fsr.sortingOrder = 2;

        // 5. Update Player (position, PlayerRespawn, InteractPoint)
        GameObject player = GameObject.Find("Player");
        if (player != null)
        {
            player.transform.position = new Vector3(-8f, -3f, 0f);
            if (player.GetComponent<PlayerRespawn>() == null)
                player.AddComponent<PlayerRespawn>();

            Transform interactPoint = player.transform.Find("InteractPoint");
            if (interactPoint == null)
            {
                GameObject ip = new GameObject("InteractPoint");
                ip.transform.SetParent(player.transform, false);
                ip.transform.localPosition = new Vector3(0f, 0.5f, 0f);
                interactPoint = ip.transform;
            }

            PlayerController pc = player.GetComponent<PlayerController>();
            if (pc != null)
            {
                SerializedObject pcSo = new SerializedObject(pc);
                pcSo.Update();
                pcSo.FindProperty("groundLayer").intValue = 1 << layerGround;
                pcSo.FindProperty("interactPoint").objectReferenceValue = interactPoint;
                pcSo.FindProperty("interactRadius").floatValue = 0.6f;
                pcSo.FindProperty("interactableLayer").intValue = 1 << layerInteractable;
                pcSo.ApplyModifiedProperties();
            }
        }

        // 6. Setup Cinemachine Camera + Confiner 2D
        Camera mainCam = Camera.main;
        if (mainCam != null)
        {
            mainCam.transform.SetParent(null, true);
            mainCam.transform.position = new Vector3(-8f, -1f, -10f);
            var oldShake = mainCam.GetComponent<CameraShake>();
            if (oldShake != null) UnityEngine.Object.DestroyImmediate(oldShake);
            if (mainCam.GetComponent<CinemachineBrain>() == null)
                mainCam.gameObject.AddComponent<CinemachineBrain>();
        }
        GameObject oldRig = GameObject.Find("CameraRig");
        if (oldRig != null) UnityEngine.Object.DestroyImmediate(oldRig);

        GameObject oldBounds = GameObject.Find("LevelBounds");
        if (oldBounds != null) UnityEngine.Object.DestroyImmediate(oldBounds);
        GameObject boundsGo = new GameObject("LevelBounds");
        boundsGo.transform.position = Vector3.zero;
        PolygonCollider2D boundsPoly = boundsGo.AddComponent<PolygonCollider2D>();
        boundsPoly.isTrigger = true;
        boundsPoly.points = new Vector2[]
        {
            new Vector2(-11f, -7f),
            new Vector2(71f, -7f),
            new Vector2(71f, 9f),
            new Vector2(-11f, 9f)
        };

        GameObject oldCmCam = GameObject.Find("CinemachineCamera");
        if (oldCmCam != null) UnityEngine.Object.DestroyImmediate(oldCmCam);
        GameObject cmGo = new GameObject("CinemachineCamera");
        CinemachineCamera cmCam = cmGo.AddComponent<CinemachineCamera>();
        if (player != null)
            cmCam.Target.TrackingTarget = player.transform;
        cmCam.Lens.OrthographicSize = 5.8f;

        var posComposer = cmGo.AddComponent<CinemachinePositionComposer>();
        posComposer.Composition.DeadZone.Enabled = true;
        posComposer.Composition.DeadZone.Size = new Vector2(0.15f, 0.15f);
        posComposer.Lookahead.Enabled = true;
        posComposer.Lookahead.Time = 0.3f;
        posComposer.Lookahead.Smoothing = 4f;
        posComposer.Damping = new Vector3(0.7f, 0.7f, 0f);

        var confiner = cmGo.AddComponent<CinemachineConfiner2D>();
        confiner.BoundingShape2D = boundsPoly;
        confiner.InvalidateBoundingShapeCache();

        // 7. Setup Parallax (root of scene, NOT inside Grid)
        GameObject oldParallax = GameObject.Find("Parallax");
        if (oldParallax != null) UnityEngine.Object.DestroyImmediate(oldParallax);
        GameObject parallaxRoot = new GameObject("Parallax");
        parallaxRoot.transform.position = Vector3.zero;

        void CreateParallaxChild(string name, string spriteName, float factor, int order, Color tint, float yPos)
        {
            GameObject child = new GameObject(name);
            child.transform.SetParent(parallaxRoot.transform, false);
            child.transform.position = new Vector3(30f, yPos, 0f);
            SpriteRenderer sr = child.AddComponent<SpriteRenderer>();
            if (sprites.TryGetValue(spriteName, out var sp)) sr.sprite = sp;
            if (unlitMat != null) sr.sharedMaterial = unlitMat;
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = new Vector2(120f, 16f);
            sr.color = tint;
            sr.sortingLayerName = "Background";
            sr.sortingOrder = order;

            var pl = child.AddComponent<ParallaxLayer>();
            SerializedObject plSo = new SerializedObject(pl);
            plSo.FindProperty("parallaxFactor").floatValue = factor;
            plSo.ApplyModifiedProperties();
        }

        CreateParallaxChild("BG_Far", "tile_0208", 0.2f, 0, new Color(0.14f, 0.15f, 0.19f, 1f), 0f);
        CreateParallaxChild("BG_Near", "tile_0228", 0.5f, 1, new Color(0.16f, 0.18f, 0.23f, 0.75f), -1f);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("Level01 fully configured for Lab 4!");
    }
}
#endif
