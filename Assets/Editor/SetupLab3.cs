#if UNITY_EDITOR
using System;
using System.IO;
using System.Reflection;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class SetupLab3
{
    static SetupLab3()
    {
        EditorApplication.delayCall += () =>
        {
            if (!File.Exists("Assets/Audio/GameMixer.mixer") || !File.Exists("Assets/Art/Characters/PlayerAnimatorController.controller"))
            {
                RunSetup();
            }
        };
    }

    [MenuItem("Lab3/Run Setup")]
    public static void RunSetup()
    {
        Debug.Log("=== Starting Automated Setup for Lab 3 ===");
        try
        {
            // 1. AudioMixer setup
            AudioMixerGroup sfxGroup = SetupAudioMixer();

            // 2. Animation setup
            var (idleClip, runClip, animController) = SetupAnimations();

            // 3. Scene setup
            SetupScene(sfxGroup, animController);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("=== Lab 3 Setup Completed Successfully! ===");
        }
        catch (Exception ex)
        {
            Debug.LogError($"SetupLab3 Failed: {ex}");
        }
    }

    public static AudioMixerGroup SetupAudioMixer()
    {
        string mixerPath = "Assets/Audio/GameMixer.mixer";
        AudioMixer mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(mixerPath);
        AudioMixerGroup sfxGroup = null;

        if (mixer == null)
        {
            try
            {
                Type controllerType = Type.GetType("UnityEditor.Audio.AudioMixerController, UnityEditor");
                if (controllerType != null)
                {
                    BindingFlags allFlags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;
                    MethodInfo createMethod = controllerType.GetMethod("CreateMixerControllerAtPath", allFlags);
                    if (createMethod != null)
                    {
                        object controllerObj = createMethod.Invoke(null, new object[] { mixerPath });
                        if (controllerObj != null)
                        {
                            PropertyInfo masterProp = controllerType.GetProperty("masterGroup", allFlags);
                            object masterGroup = masterProp != null ? masterProp.GetValue(controllerObj) : null;

                            MethodInfo createGroupMethod = controllerType.GetMethod("CreateNewGroup", allFlags, null, new Type[] { typeof(string), typeof(bool) }, null);
                            MethodInfo addChildMethod = controllerType.GetMethod("AddChildToParent", allFlags);

                            string[] subGroups = new string[] { "Music", "SFX", "UI" };
                            foreach (var gName in subGroups)
                            {
                                if (createGroupMethod != null)
                                {
                                    object newGroup = createGroupMethod.Invoke(controllerObj, new object[] { gName, true });
                                    if (addChildMethod != null && newGroup != null && masterGroup != null)
                                    {
                                        addChildMethod.Invoke(controllerObj, new object[] { newGroup, masterGroup });
                                    }
                                }
                            }

                            AssetDatabase.SaveAssets();
                            AssetDatabase.ImportAsset(mixerPath);
                            Debug.Log("GameMixer.mixer created with groups: Master -> Music, SFX, UI via AudioMixerController.");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"Reflection AudioMixerController creation failed: {ex.Message}. Falling back to default asset load.");
            }

            mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(mixerPath);
        }

        if (mixer != null)
        {
            AudioMixerGroup[] groups = mixer.FindMatchingGroups("SFX");
            if (groups != null && groups.Length > 0)
            {
                sfxGroup = groups[0];
            }
            else
            {
                AudioMixerGroup[] allGroups = mixer.FindMatchingGroups("Master");
                if (allGroups != null && allGroups.Length > 0) sfxGroup = allGroups[0];
            }
        }

        return sfxGroup;
    }

    public static (AnimationClip, AnimationClip, RuntimeAnimatorController) SetupAnimations()
    {
        // 1. Load player sprites
        Sprite idle0 = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Characters/player_idle_0.png");
        Sprite idle1 = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Characters/player_idle_1.png");
        Sprite run0 = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Characters/player_run_0.png");
        Sprite run1 = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Characters/player_run_1.png");

        if (idle0 == null || run0 == null)
        {
            Debug.LogWarning("Player character sprites not found or not imported as Sprites!");
        }

        // 2. Idle Clip
        string idlePath = "Assets/Art/Characters/Player_Idle.anim";
        AnimationClip idleClip = AssetDatabase.LoadAssetAtPath<AnimationClip>(idlePath);
        if (idleClip == null)
        {
            idleClip = new AnimationClip();
            idleClip.name = "Player_Idle";
            idleClip.frameRate = 8;

            EditorCurveBinding spriteBinding = new EditorCurveBinding
            {
                type = typeof(SpriteRenderer),
                path = "",
                propertyName = "m_Sprite"
            };

            ObjectReferenceKeyframe[] keyframes = new ObjectReferenceKeyframe[2];
            keyframes[0] = new ObjectReferenceKeyframe { time = 0f, value = idle0 };
            keyframes[1] = new ObjectReferenceKeyframe { time = 0.125f, value = idle1 != null ? idle1 : idle0 };

            AnimationUtility.SetObjectReferenceCurve(idleClip, spriteBinding, keyframes);

            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(idleClip);
            settings.loopTime = true;
            AnimationUtility.SetAnimationClipSettings(idleClip, settings);

            AssetDatabase.CreateAsset(idleClip, idlePath);
            Debug.Log("Created Player_Idle.anim");
        }

        // 3. Run Clip
        string runPath = "Assets/Art/Characters/Player_Run.anim";
        AnimationClip runClip = AssetDatabase.LoadAssetAtPath<AnimationClip>(runPath);
        if (runClip == null)
        {
            runClip = new AnimationClip();
            runClip.name = "Player_Run";
            runClip.frameRate = 8;

            EditorCurveBinding spriteBinding = new EditorCurveBinding
            {
                type = typeof(SpriteRenderer),
                path = "",
                propertyName = "m_Sprite"
            };

            ObjectReferenceKeyframe[] keyframes = new ObjectReferenceKeyframe[2];
            keyframes[0] = new ObjectReferenceKeyframe { time = 0f, value = run0 };
            keyframes[1] = new ObjectReferenceKeyframe { time = 0.125f, value = run1 != null ? run1 : run0 };

            AnimationUtility.SetObjectReferenceCurve(runClip, spriteBinding, keyframes);

            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(runClip);
            settings.loopTime = true;
            AnimationUtility.SetAnimationClipSettings(runClip, settings);

            AssetDatabase.CreateAsset(runClip, runPath);
            Debug.Log("Created Player_Run.anim");
        }

        // 4. Animator Controller
        string controllerPath = "Assets/Art/Characters/PlayerAnimatorController.controller";
        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
        if (controller == null)
        {
            controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);

            var rootStateMachine = controller.layers[0].stateMachine;

            var idleState = rootStateMachine.AddState("Player_Idle");
            idleState.motion = idleClip;
            rootStateMachine.defaultState = idleState;

            var runState = rootStateMachine.AddState("Player_Run");
            runState.motion = runClip;

            // Idle -> Run
            var idleToRun = idleState.AddTransition(runState);
            idleToRun.hasExitTime = false;
            idleToRun.duration = 0f;
            idleToRun.AddCondition(AnimatorConditionMode.Greater, 0.1f, "Speed");

            // Run -> Idle
            var runToIdle = runState.AddTransition(idleState);
            runToIdle.hasExitTime = false;
            runToIdle.duration = 0f;
            runToIdle.AddCondition(AnimatorConditionMode.Less, 0.1f, "Speed");

            EditorUtility.SetDirty(controller);
            Debug.Log("Created PlayerAnimatorController.controller with Speed parameter and transitions.");
        }

        return (idleClip, runClip, controller);
    }

    public static void SetupScene(AudioMixerGroup sfxGroup, RuntimeAnimatorController animController)
    {
        string scenePath = "Assets/Scenes/Level01.unity";
        Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);

        // 1. Ensure CameraRig hierarchy and CameraShake
        GameObject cameraRig = GameObject.Find("CameraRig");
        Camera mainCam = Camera.main;
        if (mainCam != null)
        {
            if (cameraRig == null)
            {
                cameraRig = new GameObject("CameraRig");
                cameraRig.transform.position = Vector3.zero;
            }

            if (mainCam.transform.parent != cameraRig.transform)
            {
                mainCam.transform.SetParent(cameraRig.transform, true);
                mainCam.transform.localPosition = new Vector3(0f, 0f, -10f);
            }

            if (mainCam.GetComponent<CameraShake>() == null)
            {
                mainCam.gameObject.AddComponent<CameraShake>();
                Debug.Log("Added CameraShake to Main Camera.");
            }
        }

        // 2. Ensure SYSTEMS has HitStop
        GameObject systems = GameObject.Find("SYSTEMS");
        if (systems == null)
        {
            systems = new GameObject("SYSTEMS");
        }
        HitStop hitStop = systems.GetComponent<HitStop>();
        if (hitStop == null)
        {
            hitStop = systems.AddComponent<HitStop>();
            Debug.Log("Added HitStop to SYSTEMS.");
        }

        // 3. Locate or create GAMEPLAY
        GameObject gameplay = GameObject.Find("GAMEPLAY");
        if (gameplay == null)
        {
            gameplay = new GameObject("GAMEPLAY");
        }

        // 4. Ensure Ground layer on platform prefab and scene platforms
        int groundLayerIndex = LayerMask.NameToLayer("Ground");
        if (groundLayerIndex == -1) groundLayerIndex = 8;

        string platformPrefabPath = "Assets/Prefabs/Platform.prefab";
        GameObject platformPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(platformPrefabPath);
        if (platformPrefab != null)
        {
            platformPrefab.layer = groundLayerIndex;
            EditorUtility.SetDirty(platformPrefab);
        }

        // 5. Setup Player GameObject
        GameObject player = GameObject.Find("Player");
        if (player == null)
        {
            player = new GameObject("Player");
            player.transform.SetParent(gameplay.transform, false);
            player.transform.position = new Vector3(0f, -2f, 0f);
            Debug.Log("Created Player GameObject in GAMEPLAY.");
        }

        player.layer = 0; // Default layer

        // SpriteRenderer
        Sprite idle0 = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Characters/player_idle_0.png");
        SpriteRenderer sr = player.GetComponent<SpriteRenderer>();
        if (sr == null) sr = player.AddComponent<SpriteRenderer>();
        sr.sprite = idle0;
        sr.color = new Color(76f / 255f, 201f / 255f, 240f / 255f, 1f); // #4CC9F0 palette cyan
        sr.sortingLayerName = "Player";
        sr.sortingOrder = 0;

        // Rigidbody2D
        Rigidbody2D rb = player.GetComponent<Rigidbody2D>();
        if (rb == null) rb = player.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.gravityScale = 3f;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        rb.constraints = RigidbodyConstraints2D.FreezeRotation;

        // PhysicsMaterial2D
        PhysicsMaterial2D mat = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>("Assets/Settings/CharacterPhysicsMaterial.physicsMaterial2D");

        // BoxCollider2D
        BoxCollider2D col = player.GetComponent<BoxCollider2D>();
        if (col == null) col = player.AddComponent<BoxCollider2D>();
        col.sharedMaterial = mat;
        // Since character is 16x16 with bottom pivot (0.5, 0), bounds extend from y=0 to y=1, x=-0.5 to 0.5
        col.size = new Vector2(0.8f, 0.95f);
        col.offset = new Vector2(0f, 0.475f);

        // GroundCheck child
        Transform groundCheck = player.transform.Find("GroundCheck");
        if (groundCheck == null)
        {
            GameObject gcObj = new GameObject("GroundCheck");
            gcObj.transform.SetParent(player.transform, false);
            gcObj.transform.localPosition = new Vector3(0f, 0f, 0f);
            groundCheck = gcObj.transform;
            Debug.Log("Created GroundCheck child under Player.");
        }

        // Animator
        Animator anim = player.GetComponent<Animator>();
        if (anim == null) anim = player.AddComponent<Animator>();
        anim.runtimeAnimatorController = animController;

        // AudioSource
        AudioSource audioSource = player.GetComponent<AudioSource>();
        if (audioSource == null) audioSource = player.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.loop = false;
        if (sfxGroup != null)
        {
            audioSource.outputAudioMixerGroup = sfxGroup;
        }

        // Footstep clips
        AudioClip clip0 = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/footstep_carpet_000.ogg");
        AudioClip clip1 = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/footstep_carpet_001.ogg");
        AudioClip clip2 = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/footstep_carpet_002.ogg");
        List<AudioClip> footstepList = new List<AudioClip>();
        if (clip0 != null) footstepList.Add(clip0);
        if (clip1 != null) footstepList.Add(clip1);
        if (clip2 != null) footstepList.Add(clip2);

        // PlayerController script
        PlayerController pc = player.GetComponent<PlayerController>();
        if (pc == null) pc = player.AddComponent<PlayerController>();

        // Set fields via SerializedObject to persist in scene
        SerializedObject so = new SerializedObject(pc);
        so.Update();

        so.FindProperty("groundCheck").objectReferenceValue = groundCheck;
        so.FindProperty("groundCheckRadius").floatValue = 0.15f;
        so.FindProperty("groundLayer").intValue = 1 << groundLayerIndex;

        so.FindProperty("jumpHeight").floatValue = 3f;
        so.FindProperty("baseGravity").floatValue = 3f;
        so.FindProperty("fallMultiplier").floatValue = 2.2f;
        so.FindProperty("lowJumpMultiplier").floatValue = 3.5f;

        so.FindProperty("coyoteTime").floatValue = 0.12f;
        so.FindProperty("jumpBufferTime").floatValue = 0.15f;

        so.FindProperty("animator").objectReferenceValue = anim;
        so.FindProperty("spriteRenderer").objectReferenceValue = sr;

        so.FindProperty("hardLandingSpeed").floatValue = 9f;
        so.FindProperty("hitStop").objectReferenceValue = hitStop;
        if (mainCam != null)
        {
            so.FindProperty("cameraShake").objectReferenceValue = mainCam.GetComponent<CameraShake>();
        }

        so.FindProperty("source").objectReferenceValue = audioSource;
        so.FindProperty("pitchVariance").floatValue = 0.12f;
        so.FindProperty("stepInterval").floatValue = 0.32f;

        SerializedProperty footstepsProp = so.FindProperty("footsteps");
        footstepsProp.arraySize = footstepList.Count;
        for (int i = 0; i < footstepList.Count; i++)
        {
            footstepsProp.GetArrayElementAtIndex(i).objectReferenceValue = footstepList[i];
        }

        so.ApplyModifiedProperties();
        EditorUtility.SetDirty(player);
        EditorUtility.SetDirty(pc);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("Level01 scene successfully configured with Player, GroundCheck, CameraRig, HitStop, and AudioMixer!");
    }
}
#endif
