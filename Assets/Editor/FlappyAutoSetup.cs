using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Script editor sementara untuk membangun scene, prefab, animasi, tag/layer,
/// dan pengaturan build Android secara otomatis lewat Unity batchmode.
/// </summary>
public static class FlappyAutoSetup
{
    private const string SceneDir = "Assets/Scene";
    private const string PrefabDir = "Assets/Prefab";
    private const string AnimDir = "Assets/Animasi";

    [MenuItem("Flappy Bird/Auto Setup Project")]
    public static void Setup()
    {
        try
        {
            Directory.CreateDirectory(SceneDir);
            Directory.CreateDirectory(PrefabDir);
            Directory.CreateDirectory(AnimDir);

            EnsureTagsAndLayers();
            ConfigureTextures();
            AssetDatabase.Refresh();

            RuntimeAnimatorController controller = CreateAnimator();
            GameObject pipePrefab = CreatePipePrefab();
            CreateSplashScene();
            CreatePlayScene(pipePrefab, controller);
            ConfigurePlayerSettings();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[FlappyAutoSetup] SETUP COMPLETE");
        }
        catch (System.Exception e)
        {
            Debug.LogError("[FlappyAutoSetup] SETUP FAILED: " + e);
            EditorApplication.Exit(1);
        }
    }

    public static void BuildApk()
    {
        try
        {
            Directory.CreateDirectory("Builds");
            var options = new BuildPlayerOptions
            {
                scenes = new[] { SceneDir + "/splash.unity", SceneDir + "/play.unity" },
                locationPathName = "Builds/FlappyBird.apk",
                target = BuildTarget.Android,
                options = BuildOptions.None
            };

            var report = BuildPipeline.BuildPlayer(options);
            Debug.Log("[FlappyAutoSetup] BUILD RESULT: " + report.summary.result +
                      " totalSize=" + report.summary.totalSize +
                      " errors=" + report.summary.totalErrors);

            if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
                EditorApplication.Exit(2);
        }
        catch (System.Exception e)
        {
            Debug.LogError("[FlappyAutoSetup] BUILD FAILED: " + e);
            EditorApplication.Exit(2);
        }
    }

    // ------------------------------------------------------------------ TAGS/LAYERS

    private static void EnsureTagsAndLayers()
    {
        var tagManager = new SerializedObject(
            AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);

        SerializedProperty tags = tagManager.FindProperty("tags");
        foreach (string tag in new[] { "Pipe", "Ground", "ScoreZone" })
        {
            bool exists = false;
            for (int i = 0; i < tags.arraySize; i++)
            {
                if (tags.GetArrayElementAtIndex(i).stringValue == tag)
                {
                    exists = true;
                    break;
                }
            }
            if (!exists)
            {
                tags.InsertArrayElementAtIndex(tags.arraySize);
                tags.GetArrayElementAtIndex(tags.arraySize - 1).stringValue = tag;
            }
        }

        SerializedProperty layers = tagManager.FindProperty("layers");
        SetLayer(layers, 8, "Pipe");
        SetLayer(layers, 9, "Ground");
        SetLayer(layers, 10, "ScoreZone");

        tagManager.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.SaveAssets();
    }

    private static void SetLayer(SerializedProperty layers, int index, string name)
    {
        if (index < layers.arraySize)
            layers.GetArrayElementAtIndex(index).stringValue = name;
    }

    // ------------------------------------------------------------------ TEXTURES

    private static void ConfigureTextures()
    {
        string[] files = Directory.GetFiles("Assets/Gambar", "*.png", SearchOption.TopDirectoryOnly);
        foreach (string file in files)
        {
            string path = file.Replace('\\', '/');
            string name = Path.GetFileNameWithoutExtension(path);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
                continue;

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 100f;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.maxTextureSize = 4096;
            importer.npotScale = TextureImporterNPOTScale.None;

            if (name == "pipes")
            {
                importer.spriteImportMode = SpriteImportMode.Multiple;
                importer.spritesheet = new[]
                {
                    MakeMeta("pipe_atas", new Rect(0f, 0f, 52f, 320f)),
                    MakeMeta("pipe_bawah", new Rect(56f, 0f, 52f, 320f))
                };
            }
            else if (name == "bird")
            {
                importer.spriteImportMode = SpriteImportMode.Multiple;
                importer.spritesheet = new[]
                {
                    MakeMeta("bird_1", new Rect(0f, 0f, 34f, 24f)),
                    MakeMeta("bird_2", new Rect(34f, 0f, 34f, 24f)),
                    MakeMeta("bird_3", new Rect(68f, 0f, 34f, 24f))
                };
            }

            importer.SaveAndReimport();
        }
    }

    private static SpriteMetaData MakeMeta(string name, Rect rect)
    {
        return new SpriteMetaData
        {
            name = name,
            rect = rect,
            alignment = (int)SpriteAlignment.Center,
            pivot = new Vector2(0.5f, 0.5f)
        };
    }

    private static Sprite LoadSprite(string assetPath, string spriteName = null)
    {
        if (string.IsNullOrEmpty(spriteName))
        {
            var single = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
            if (single == null)
                throw new System.Exception("Single sprite not found: " + assetPath);
            return single;
        }

        foreach (Sprite sp in AssetDatabase.LoadAllAssetsAtPath(assetPath).OfType<Sprite>())
        {
            if (sp.name == spriteName)
                return sp;
        }

        throw new System.Exception("Sprite '" + spriteName + "' not found in " + assetPath);
    }

    // ------------------------------------------------------------------ ANIMATOR

    private static RuntimeAnimatorController CreateAnimator()
    {
        Sprite b1 = LoadSprite("Assets/Gambar/bird.png", "bird_1");
        Sprite b2 = LoadSprite("Assets/Gambar/bird.png", "bird_2");
        Sprite b3 = LoadSprite("Assets/Gambar/bird.png", "bird_3");

        string clipPath = AnimDir + "/BirdFlap.anim";
        string controllerPath = AnimDir + "/BirdFlap.controller";
        AssetDatabase.DeleteAsset(clipPath);
        AssetDatabase.DeleteAsset(controllerPath);

        var clip = new AnimationClip();
        clip.frameRate = 12f;
        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = true;
        AnimationUtility.SetAnimationClipSettings(clip, settings);

        var binding = new EditorCurveBinding
        {
            type = typeof(SpriteRenderer),
            path = "",
            propertyName = "m_Sprite"
        };
        AnimationUtility.SetObjectReferenceCurve(clip, binding, new[]
        {
            new ObjectReferenceKeyframe { time = 0f, value = b1 },
            new ObjectReferenceKeyframe { time = 2f / 12f, value = b2 },
            new ObjectReferenceKeyframe { time = 4f / 12f, value = b3 },
            new ObjectReferenceKeyframe { time = 6f / 12f, value = b1 }
        });
        AssetDatabase.CreateAsset(clip, clipPath);

        var controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
        controller.AddParameter("Flap", AnimatorControllerParameterType.Trigger);

        AnimatorStateMachine sm = controller.layers[0].stateMachine;
        AnimatorState idle = sm.AddState("Idle");
        AnimatorState flap = sm.AddState("Flap");
        flap.motion = clip;
        sm.defaultState = idle;

        var idleToFlap = idle.AddTransition(flap);
        idleToFlap.hasExitTime = false;
        idleToFlap.duration = 0f;
        idleToFlap.AddCondition(AnimatorConditionMode.If, 0f, "Flap");

        var anyToFlap = sm.AddAnyStateTransition(flap);
        anyToFlap.hasExitTime = false;
        anyToFlap.duration = 0f;
        anyToFlap.canTransitionToSelf = true;
        anyToFlap.AddCondition(AnimatorConditionMode.If, 0f, "Flap");

        var flapToIdle = flap.AddTransition(idle);
        flapToIdle.hasExitTime = true;
        flapToIdle.exitTime = 1f;
        flapToIdle.duration = 0f;

        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();
        return controller;
    }

    // ------------------------------------------------------------------ PREFAB PIPA

    private static GameObject CreatePipePrefab()
    {
        string prefabPath = PrefabDir + "/PipePair.prefab";
        AssetDatabase.DeleteAsset(prefabPath);

        int pipeLayer = LayerMask.NameToLayer("Pipe");
        int scoreLayer = LayerMask.NameToLayer("ScoreZone");
        Sprite topSprite = LoadSprite("Assets/Gambar/pipes.png", "pipe_atas");
        Sprite bottomSprite = LoadSprite("Assets/Gambar/pipes.png", "pipe_bawah");

        var root = new GameObject("PipePair");
        var mover = root.AddComponent<PipeMover>();

        GameObject top = new GameObject("TopPipe");
        top.transform.SetParent(root.transform, false);
        top.transform.localPosition = new Vector3(0f, 3.5f, 0f);
        top.transform.localScale = new Vector3(1.5f, 1.5f, 1f);
        var topSr = top.AddComponent<SpriteRenderer>();
        topSr.sprite = topSprite;
        topSr.sortingOrder = 0;
        var topCol = top.AddComponent<BoxCollider2D>();
        topCol.size = topSprite.bounds.size;
        top.tag = "Pipe";
        if (pipeLayer >= 0) top.layer = pipeLayer;

        GameObject bottom = new GameObject("BottomPipe");
        bottom.transform.SetParent(root.transform, false);
        bottom.transform.localPosition = new Vector3(0f, -3.5f, 0f);
        bottom.transform.localScale = new Vector3(1.5f, 1.5f, 1f);
        var bottomSr = bottom.AddComponent<SpriteRenderer>();
        bottomSr.sprite = bottomSprite;
        bottomSr.sortingOrder = 0;
        var bottomCol = bottom.AddComponent<BoxCollider2D>();
        bottomCol.size = bottomSprite.bounds.size;
        bottom.tag = "Pipe";
        if (pipeLayer >= 0) bottom.layer = pipeLayer;

        GameObject zone = new GameObject("ScoreZone");
        zone.transform.SetParent(root.transform, false);
        var zoneCol = zone.AddComponent<BoxCollider2D>();
        zoneCol.isTrigger = true;
        zoneCol.size = new Vector2(0.6f, 1.76f);
        zone.tag = "ScoreZone";
        if (scoreLayer >= 0) zone.layer = scoreLayer;

        mover.topPipe = top.transform;
        mover.bottomPipe = bottom.transform;
        mover.scoreZone = zoneCol;
        mover.moveSpeed = 2.5f;
        mover.destroyX = -4f;
        mover.gapSize = 2.2f;
        mover.fallbackPipeLength = 4.8f;

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        Object.DestroyImmediate(root);

        if (prefab == null)
            throw new System.Exception("Failed to save PipePair prefab");

        return prefab;
    }

    // ------------------------------------------------------------------ SCENE SPLASH

    private static void CreateSplashScene()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        CreateCamera();

        var canvasGo = new GameObject("SplashCanvas");
        SetupCanvas(canvasGo);

        var groupGo = new GameObject("SplashGroup", typeof(RectTransform));
        groupGo.transform.SetParent(canvasGo.transform, false);
        Stretch(groupGo.GetComponent<RectTransform>());
        var canvasGroup = groupGo.AddComponent<CanvasGroup>();
        canvasGroup.alpha = 0f;

        CreateUIImage("DeveloperLogo", groupGo.transform, "Assets/Gambar/Logo.png",
            new Vector2(0f, 250f), new Vector2(700f, 160f));
        CreateUIImage("GameLogo", groupGo.transform, "Assets/Gambar/title.png",
            new Vector2(0f, -150f), new Vector2(700f, 190f));

        CreateEventSystem();

        var managerGo = new GameObject("SplashManager");
        var manager = managerGo.AddComponent<SplashManager>();
        manager.canvasGroup = canvasGroup;
        manager.displayDuration = 2.2f;
        manager.fadeDuration = 0.4f;
        manager.targetScene = "play";

        EditorSceneManager.SaveScene(scene, SceneDir + "/splash.unity");
    }

    // ------------------------------------------------------------------ SCENE PLAY

    private static void CreatePlayScene(GameObject pipePrefab, RuntimeAnimatorController controller)
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        CreateCamera();

        // Background
        Sprite bgSprite = LoadSprite("Assets/Gambar/background.png");
        GameObject bgA = CreateSpriteObject("BackgroundA", bgSprite,
            new Vector3(0f, 0f, 0f), new Vector3(2f, 2f, 1f), -10);
        GameObject bgB = CreateSpriteObject("BackgroundB", bgSprite,
            new Vector3(5.76f, 0f, 0f), new Vector3(2f, 2f, 1f), -10);

        // Ground
        int groundLayer = LayerMask.NameToLayer("Ground");
        Sprite groundSprite = LoadSprite("Assets/Gambar/ground.png");
        GameObject groundA = CreateSpriteObject("GroundA", groundSprite,
            new Vector3(0f, -3.99f, 0f), new Vector3(1.8f, 1.8f, 1f), 10);
        SetupGround(groundA, groundSprite, groundLayer);
        GameObject groundB = CreateSpriteObject("GroundB", groundSprite,
            new Vector3(6.03f, -3.99f, 0f), new Vector3(1.8f, 1.8f, 1f), 10);
        SetupGround(groundB, groundSprite, groundLayer);

        // Ground loop
        var looperGo = new GameObject("GroundLooper");
        var looper = looperGo.AddComponent<GroundLooper>();
        looper.groundA = groundA.transform;
        looper.groundB = groundB.transform;
        looper.groundSpeed = 2.5f;
        looper.groundTileWidth = 6.03f;
        looper.backgroundA = bgA.transform;
        looper.backgroundB = bgB.transform;
        looper.backgroundSpeed = 0.4f;
        looper.backgroundTileWidth = 5.76f;

        // Pipe spawner
        var spawnerGo = new GameObject("PipeSpawner");
        var spawner = spawnerGo.AddComponent<PipeSpawner>();
        spawner.pipePrefab = pipePrefab;
        spawner.spawnX = 4f;
        spawner.spawnInterval = 1.6f;
        spawner.firstSpawnDelay = 0.6f;
        spawner.gapSize = 2.2f;
        spawner.minCenterY = -0.8f;
        spawner.maxCenterY = 2.0f;

        // Bird
        var birdGo = new GameObject("Bird");
        birdGo.transform.position = new Vector3(0f, 1.5f, 0f);
        birdGo.transform.localScale = new Vector3(1.5f, 1.5f, 1f);

        var birdSr = birdGo.AddComponent<SpriteRenderer>();
        birdSr.sprite = LoadSprite("Assets/Gambar/bird.png", "bird_1");
        birdSr.sortingOrder = 5;

        var animator = birdGo.AddComponent<Animator>();
        animator.runtimeAnimatorController = controller;

        var rb = birdGo.AddComponent<Rigidbody2D>();
        rb.gravityScale = 2f;
        rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;

        var circle = birdGo.AddComponent<CircleCollider2D>();
        circle.radius = 0.14f;

        var bird = birdGo.AddComponent<BirdController>();
        bird.flapForce = 5.5f;
        bird.gravityScale = 2f;
        bird.maxFallSpeed = -9f;
        bird.tiltUpAngle = 25f;
        bird.tiltDownAngle = -75f;
        bird.tiltSmooth = 8f;
        bird.tapCooldown = 0.08f;
        bird.birdAnimator = animator;

        // UI Canvas
        var canvasGo = new GameObject("GameCanvas");
        SetupCanvas(canvasGo);

        Font font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Font/flappy bird.TTF");
        if (font == null)
            throw new System.Exception("Font not found: Assets/Font/flappy bird.TTF");

        Text scoreText = CreateUIText("ScoreText", canvasGo.transform, font, 90, "0",
            new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f),
            new Vector2(0f, -140f), new Vector2(400f, 160f));

        // Ready panel
        var readyGo = new GameObject("ReadyPanel", typeof(RectTransform));
        readyGo.transform.SetParent(canvasGo.transform, false);
        Stretch(readyGo.GetComponent<RectTransform>());
        CreateUIImage("GetReadyImage", readyGo.transform, "Assets/Gambar/get-ready.png",
            new Vector2(0f, 220f), new Vector2(620f, 175f));
        CreateUIImage("InstructionsImage", readyGo.transform, "Assets/Gambar/instructions.png",
            new Vector2(0f, -60f), new Vector2(300f, 260f));

        // Game over panel
        var gameOverGo = new GameObject("GameOverPanel", typeof(RectTransform));
        gameOverGo.transform.SetParent(canvasGo.transform, false);
        Stretch(gameOverGo.GetComponent<RectTransform>());
        var overlay = gameOverGo.AddComponent<Image>();
        overlay.color = new Color(0f, 0f, 0f, 0.47f);

        CreateUIImage("GameOverTitle", gameOverGo.transform, "Assets/Gambar/gameover.png",
            new Vector2(0f, 430f), new Vector2(620f, 145f));
        CreateUIImage("ScoreboardImage", gameOverGo.transform, "Assets/Gambar/scoreboard.png",
            new Vector2(0f, 40f), new Vector2(660f, 335f));

        Text finalScoreText = CreateUIText("FinalScoreText", gameOverGo.transform, font, 70, "0",
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(150f, 95f), new Vector2(220f, 90f));
        Text bestScoreText = CreateUIText("BestScoreText", gameOverGo.transform, font, 70, "0",
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(150f, -75f), new Vector2(220f, 90f));

        // Play again button
        var buttonGo = new GameObject("PlayAgainButton", typeof(RectTransform));
        buttonGo.transform.SetParent(gameOverGo.transform, false);
        var buttonRt = buttonGo.GetComponent<RectTransform>();
        buttonRt.anchorMin = buttonRt.anchorMax = new Vector2(0.5f, 0.5f);
        buttonRt.pivot = new Vector2(0.5f, 0.5f);
        buttonRt.anchoredPosition = new Vector2(0f, -330f);
        buttonRt.sizeDelta = new Vector2(320f, 180f);
        var buttonImage = buttonGo.AddComponent<Image>();
        buttonImage.sprite = LoadSprite("Assets/Gambar/start-button.png");
        buttonImage.preserveAspect = true;
        var button = buttonGo.AddComponent<Button>();
        button.targetGraphic = buttonImage;

        CreateEventSystem();

        // Game manager
        var gameManagerGo = new GameObject("GameManager");
        var gameManager = gameManagerGo.AddComponent<GameManager>();
        gameManager.scoreText = scoreText;
        gameManager.readyPanel = readyGo;
        gameManager.gameOverPanel = gameOverGo;
        gameManager.finalScoreText = finalScoreText;
        gameManager.bestScoreText = bestScoreText;
        gameManager.playSceneName = "play";
        gameManager.highScoreKey = "FlappyBird.HighScore";

        UnityEventTools.AddVoidPersistentListener(button.onClick, gameManager.RestartGame);

        // Audio manager
        var audioGo = new GameObject("AudioManager");
        var audioSource = audioGo.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.loop = false;
        audioSource.spatialBlend = 0f;
        var audioManager = audioGo.AddComponent<AudioManager>();
        audioManager.wingClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Suara/sfx_wing.mp3");
        audioManager.pointClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Suara/score.mp3");
        audioManager.hitClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Suara/sfx_hit.mp3");
        audioManager.sfxVolume = 1f;

        gameOverGo.SetActive(false);

        EditorSceneManager.SaveScene(scene, SceneDir + "/play.unity");
    }

    // ------------------------------------------------------------------ HELPERS

    private static void CreateCamera()
    {
        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 5f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.31f, 0.75f, 0.79f, 1f);
        camGo.transform.position = new Vector3(0f, 0f, -10f);
        camGo.AddComponent<AudioListener>();
    }

    private static void SetupCanvas(GameObject canvasGo)
    {
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080f, 1920f);
        scaler.matchWidthOrHeight = 0.5f;
        canvasGo.AddComponent<GraphicRaycaster>();
    }

    private static void CreateEventSystem()
    {
        var go = new GameObject("EventSystem");
        go.AddComponent<EventSystem>();
        go.AddComponent<StandaloneInputModule>();
    }

    private static GameObject CreateSpriteObject(string name, Sprite sprite, Vector3 position, Vector3 scale, int sortingOrder)
    {
        var go = new GameObject(name);
        go.transform.position = position;
        go.transform.localScale = scale;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = sortingOrder;
        return go;
    }

    private static void SetupGround(GameObject ground, Sprite sprite, int groundLayer)
    {
        ground.tag = "Ground";
        if (groundLayer >= 0)
            ground.layer = groundLayer;

        var col = ground.AddComponent<BoxCollider2D>();
        col.size = sprite.bounds.size;
    }

    private static Image CreateUIImage(string name, Transform parent, string spritePath, Vector2 anchoredPos, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);

        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = size;

        var image = go.AddComponent<Image>();
        image.sprite = LoadSprite(spritePath);
        image.preserveAspect = true;
        return image;
    }

    private static Text CreateUIText(string name, Transform parent, Font font, int fontSize, string content,
        Vector2 anchor, Vector2 pivot, Vector2 anchoredPos, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);

        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = pivot;
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = size;

        var text = go.AddComponent<Text>();
        text.font = font;
        text.fontSize = fontSize;
        text.text = content;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = Color.white;
        text.resizeTextForBestFit = true;
        text.resizeTextMinSize = 20;
        text.resizeTextMaxSize = fontSize;
        text.raycastTarget = false;

        var shadow = go.AddComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.6f);
        shadow.effectDistance = new Vector2(3f, -3f);

        return text;
    }

    private static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    // ------------------------------------------------------------------ PLAYER SETTINGS

    private static void ConfigurePlayerSettings()
    {
        PlayerSettings.companyName = "NamaDeveloper";
        PlayerSettings.productName = "Flappy Bird";
        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.namadev.flappybird");

        PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
        PlayerSettings.allowedAutorotateToPortrait = true;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.allowedAutorotateToLandscapeLeft = false;
        PlayerSettings.allowedAutorotateToLandscapeRight = false;

        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
        PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;

        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(SceneDir + "/splash.unity", true),
            new EditorBuildSettingsScene(SceneDir + "/play.unity", true)
        };

        AssetDatabase.SaveAssets();
    }
}
