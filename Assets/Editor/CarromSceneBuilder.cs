#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System.IO;

public class CarromSceneBuilder : MonoBehaviour
{
    private const string GenDir = "Assets/Generated";
    private const string ScenePath = "Assets/Scenes/CarromScene.unity";

    [MenuItem("Carrom/Build Complete Scene")]
    public static void BuildScene()
    {
        EnsureDirectory("Assets/Scenes");
        EnsureDirectory(GenDir);

        Scene newScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // 1. Generate & Save High-Resolution Procedural Textures & UI Sprites
        Texture2D boardTex = SaveTexture(GenerateCarromBoardTexture(2048), "CarromBoardTex.png", false);
        Texture2D netTex = SaveTexture(GenerateCottonNetTexture(256), "CottonNetTex.png", true);
        Texture2D whiteStoneTex = SaveTexture(GenerateStoneTexture(256, new Color(0.96f, 0.92f, 0.85f), new Color(0.75f, 0.57f, 0.22f), new Color(0.45f, 0.37f, 0.27f)), "StoneWhiteTex.png", false);
        Texture2D blackStoneTex = SaveTexture(GenerateStoneTexture(256, new Color(0.12f, 0.12f, 0.14f), new Color(0.90f, 0.76f, 0.34f), new Color(0.78f, 0.64f, 0.25f)), "StoneBlackTex.png", false);
        Texture2D queenStoneTex = SaveTexture(GenerateStoneTexture(256, new Color(0.76f, 0.08f, 0.11f), new Color(0.95f, 0.80f, 0.32f), new Color(0.48f, 0.04f, 0.06f)), "StoneQueenTex.png", false);
        Texture2D strikerTex = SaveTexture(GenerateStoneTexture(256, new Color(0.98f, 0.96f, 0.92f), new Color(0.0f, 0.83f, 0.76f), new Color(0.85f, 0.69f, 0.25f)), "StrikerTex.png", false);
        Texture2D powderOverlayTex = SaveTexture(GeneratePowderOverlayTexture(512), "PowderOverlayTex.png", true);
        Texture2D shadowTex = SaveTexture(GenerateShadowDiscTexture(128), "ShadowDiscTex.png", true);

        Sprite knobSprite = SaveSprite(GenerateCircularKnobTexture(128), "SliderKnobTex.png", false);
        Sprite trackSprite = SaveSprite(GeneratePillTexture(256, 48, new Color(0.22f, 0.21f, 0.20f, 1f), new Color(0.84f, 0.69f, 0.25f, 0.55f)), "SliderTrackTex.png", true);

        // 2. Create Matte / Satin Materials (Zero metallic glare!)
        Material boardMat = CreateAndSaveMaterial("BoardMat", Color.white, boardTex, 0.0f, 0.06f, false, true);
        Material frameMat = CreateAndSaveMaterial("FrameMat", new Color(0.065f, 0.055f, 0.050f), null, 0.0f, 0.10f, false, true);
        Material goldMat = CreateAndSaveMaterial("GoldMat", new Color(0.85f, 0.70f, 0.26f), null, 0.12f, 0.35f, false, false);
        Material pitMat = CreateAndSaveMaterial("PocketPitMat", new Color(0.015f, 0.015f, 0.015f), null, 0.0f, 0.05f, false, true);
        Material whiteStoneMat = CreateAndSaveMaterial("WhiteStoneMat", Color.white, whiteStoneTex, 0.0f, 0.16f, false, true);
        Material blackStoneMat = CreateAndSaveMaterial("BlackStoneMat", Color.white, blackStoneTex, 0.0f, 0.18f, false, true);
        Material queenMat = CreateAndSaveMaterial("QueenMat", Color.white, queenStoneTex, 0.0f, 0.20f, false, true);
        Material strikerMat = CreateAndSaveMaterial("StrikerMat", Color.white, strikerTex, 0.0f, 0.22f, false, true);
        Material netMat = CreateAndSaveUnlitMaterial("CottonNetMat", new Color(0.95f, 0.93f, 0.88f, 0.95f), netTex);
        Material shadowMat = CreateAndSaveUnlitMaterial("ShadowDiscMat", new Color(0f, 0f, 0f, 0.55f), shadowTex);
        Material powderOverlayMat = CreateAndSaveUnlitMaterial("PowderOverlayMat", new Color(0.95f, 0.93f, 0.88f, 0.11f), powderOverlayTex);

        // 3. Authentic Wood & Acrylic Physics Materials
        PhysicsMaterial wallPhysMat = CreateAndSavePhysicsMaterial("WallPhysMat", 0.05f, 0.05f, 0.72f, PhysicsMaterialCombine.Average);
        PhysicsMaterial nonePowderMat = CreateAndSavePhysicsMaterial("NonePowderMat", 0.28f, 0.30f, 0.56f, PhysicsMaterialCombine.Average);
        PhysicsMaterial lightPowderMat = CreateAndSavePhysicsMaterial("LightPowderMat", 0.10f, 0.12f, 0.65f, PhysicsMaterialCombine.Average);
        PhysicsMaterial fullPowderMat = CreateAndSavePhysicsMaterial("FullPowderMat", 0.025f, 0.03f, 0.70f, PhysicsMaterialCombine.Average);

        // 4. Camera Setup (Top-Down Orthographic)
        GameObject camObj = new GameObject("Main Camera");
        camObj.tag = "MainCamera";
        Camera cam = camObj.AddComponent<Camera>();
        camObj.AddComponent<AudioListener>();
        cam.transform.position = new Vector3(0f, 14f, 0.15f);
        cam.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        cam.orthographic = true;
        cam.orthographicSize = 6.8f;
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 40f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.045f, 0.042f, 0.042f);

        // 5. Soft Warm Studio Overhead Lighting
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.45f, 0.43f, 0.41f);

        GameObject mainLightObj = new GameObject("Key Directional Light");
        Light keyLight = mainLightObj.AddComponent<Light>();
        keyLight.type = LightType.Directional;
        mainLightObj.transform.rotation = Quaternion.Euler(84f, -15f, 0f);
        keyLight.color = new Color(1.0f, 0.97f, 0.93f);
        keyLight.intensity = 0.82f;
        keyLight.shadows = LightShadows.Soft;
        keyLight.shadowStrength = 0.28f;

        // 6. Board Surface & Ultra-Slim Sleek Frame (wallThick = 0.24!)
        GameObject boardRoot = new GameObject("CarromBoard");

        GameObject surfaceQuad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        surfaceQuad.name = "CarromTable";
        surfaceQuad.transform.SetParent(boardRoot.transform);
        surfaceQuad.transform.position = Vector3.zero;
        surfaceQuad.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        surfaceQuad.transform.localScale = new Vector3(10f, 10f, 1f);
        surfaceQuad.GetComponent<Renderer>().sharedMaterial = boardMat;
        surfaceQuad.GetComponent<Renderer>().receiveShadows = false;
        DestroyImmediate(surfaceQuad.GetComponent<MeshCollider>());

        float halfBoard = 5.0f;
        float wallThick = 0.24f; // Very slim border as requested
        float wallHeight = 0.44f;
        float outerSize = (halfBoard + wallThick) * 2f; // 10.48

        GameObject backing = GameObject.CreatePrimitive(PrimitiveType.Cube);
        backing.name = "BoardBacking";
        backing.transform.SetParent(boardRoot.transform);
        backing.transform.position = new Vector3(0f, -0.32f, 0f);
        backing.transform.localScale = new Vector3(outerSize, 0.60f, outerSize);
        backing.GetComponent<Renderer>().sharedMaterial = frameMat;
        DestroyImmediate(backing.GetComponent<BoxCollider>());

        GameObject powderOverlay = GameObject.CreatePrimitive(PrimitiveType.Quad);
        powderOverlay.name = "PowderOverlay";
        powderOverlay.transform.SetParent(boardRoot.transform);
        powderOverlay.transform.position = new Vector3(0f, 0.004f, 0f);
        powderOverlay.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        powderOverlay.transform.localScale = new Vector3(9.6f, 9.6f, 1f);
        powderOverlay.GetComponent<Renderer>().sharedMaterial = powderOverlayMat;
        powderOverlay.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        DestroyImmediate(powderOverlay.GetComponent<MeshCollider>());

        // Slim Frame Walls (inner boundary strictly at +-5.0)
        CreateWall(boardRoot.transform, "Wall_Top", new Vector3(0f, wallHeight * 0.35f, halfBoard + wallThick * 0.5f), new Vector3(outerSize, wallHeight, wallThick), frameMat, wallPhysMat);
        CreateWall(boardRoot.transform, "Wall_Bottom", new Vector3(0f, wallHeight * 0.35f, -(halfBoard + wallThick * 0.5f)), new Vector3(outerSize, wallHeight, wallThick), frameMat, wallPhysMat);
        CreateWall(boardRoot.transform, "Wall_Left", new Vector3(-(halfBoard + wallThick * 0.5f), wallHeight * 0.35f, 0f), new Vector3(wallThick, wallHeight, halfBoard * 2f), frameMat, wallPhysMat);
        CreateWall(boardRoot.transform, "Wall_Right", new Vector3(halfBoard + wallThick * 0.5f, wallHeight * 0.35f, 0f), new Vector3(wallThick, wallHeight, halfBoard * 2f), frameMat, wallPhysMat);

        // Hairline satin gold inlay trim along the slim frame
        float trimY = wallHeight * 0.35f + wallHeight * 0.5f + 0.006f;
        float trimOffset = halfBoard + wallThick * 0.5f;
        CreateTrimBar(boardRoot.transform, "GoldTrim_Top", new Vector3(0f, trimY, trimOffset), new Vector3(outerSize - 0.18f, 0.015f, 0.035f), goldMat);
        CreateTrimBar(boardRoot.transform, "GoldTrim_Bottom", new Vector3(0f, trimY, -trimOffset), new Vector3(outerSize - 0.18f, 0.015f, 0.035f), goldMat);
        CreateTrimBar(boardRoot.transform, "GoldTrim_Left", new Vector3(-trimOffset, trimY, 0f), new Vector3(0.035f, 0.015f, outerSize - 0.18f), goldMat);
        CreateTrimBar(boardRoot.transform, "GoldTrim_Right", new Vector3(trimOffset, trimY, 0f), new Vector3(0.035f, 0.015f, outerSize - 0.18f), goldMat);

        // 7. Pockets (4 Corners with Visible Woven Cotton Basket Net)
        float pocketOffset = 4.35f;
        CreatePocket(boardRoot.transform, "Pocket_TopLeft", new Vector3(-pocketOffset, 0.01f, pocketOffset), pitMat, netMat);
        CreatePocket(boardRoot.transform, "Pocket_TopRight", new Vector3(pocketOffset, 0.01f, pocketOffset), pitMat, netMat);
        CreatePocket(boardRoot.transform, "Pocket_BottomLeft", new Vector3(-pocketOffset, 0.01f, -pocketOffset), pitMat, netMat);
        CreatePocket(boardRoot.transform, "Pocket_BottomRight", new Vector3(pocketOffset, 0.01f, -pocketOffset), pitMat, netMat);

        // 8. Powder System
        GameObject powderObj = new GameObject("PowderSystem");
        PowderSystem powderSys = powderObj.AddComponent<PowderSystem>();
        powderSys.powderOverlayRenderer = powderOverlay.GetComponent<Renderer>();
        powderSys.ambientPowderPS = CreatePowderParticles(powderObj.transform, "AmbientPowderPS", true);
        powderSys.wakePowderPS = CreatePowderParticles(powderObj.transform, "WakePowderPS", false);

        // 9. Stones Setup (1 Queen + 9 White + 9 Black)
        GameObject stonesParent = new GameObject("StonesContainer");
        CreateStone(stonesParent.transform, "Queen", new Vector3(0f, 0.08f, 0f), queenMat, shadowMat, nonePowderMat, lightPowderMat, fullPowderMat, "Queen");

        float innerR = 0.675f;
        for (int i = 0; i < 6; i++)
        {
            float angle = i * Mathf.PI / 3f + Mathf.PI / 6f;
            Vector3 pos = new Vector3(Mathf.Cos(angle) * innerR, 0.08f, Mathf.Sin(angle) * innerR);
            bool isWhite = (i % 2 == 0);
            CreateStone(stonesParent.transform, (isWhite ? "White_" : "Black_") + i, pos,
                isWhite ? whiteStoneMat : blackStoneMat, shadowMat, nonePowderMat, lightPowderMat, fullPowderMat, isWhite ? "White" : "Black");
        }

        float outerR = 1.35f;
        for (int i = 0; i < 12; i++)
        {
            float angle = i * Mathf.PI / 6f;
            Vector3 pos = new Vector3(Mathf.Cos(angle) * outerR, 0.08f, Mathf.Sin(angle) * outerR);
            bool isWhite = (i % 2 == 0);
            CreateStone(stonesParent.transform, (isWhite ? "White_" : "Black_") + (i + 6), pos,
                isWhite ? whiteStoneMat : blackStoneMat, shadowMat, nonePowderMat, lightPowderMat, fullPowderMat, isWhite ? "White" : "Black");
        }

        // 10. Striker Setup
        GameObject strikerObj = new GameObject("Striker");
        strikerObj.transform.position = new Vector3(0f, 0.08f, -3.55f);

        GameObject strikerVisual = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        strikerVisual.name = "Visual";
        strikerVisual.transform.SetParent(strikerObj.transform, false);
        strikerVisual.transform.localScale = new Vector3(0.80f, 0.075f, 0.80f);
        strikerVisual.GetComponent<Renderer>().sharedMaterial = strikerMat;
        DestroyImmediate(strikerVisual.GetComponent<CapsuleCollider>());

        CreateShadowChild(strikerObj.transform, shadowMat, 0.92f);

        SphereCollider strikerCol = strikerObj.AddComponent<SphereCollider>();
        strikerCol.radius = 0.40f;
        strikerCol.sharedMaterial = lightPowderMat;

        Rigidbody strikerRb = strikerObj.AddComponent<Rigidbody>();
        strikerRb.mass = 1.65f;
        strikerRb.useGravity = false;
        strikerRb.constraints = RigidbodyConstraints.FreezePositionY | RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
        strikerRb.interpolation = RigidbodyInterpolation.Interpolate;

        StonePhysics strikerSp = strikerObj.AddComponent<StonePhysics>();
        strikerSp.stoneType = "Striker";
        strikerSp.noneMaterial = nonePowderMat;
        strikerSp.lightMaterial = lightPowderMat;
        strikerSp.fullMaterial = fullPowderMat;

        strikerObj.AddComponent<LineRenderer>();
        AimLine aimLine = strikerObj.AddComponent<AimLine>();
        aimLine.strikerCastRadius = 0.40f;
        StrikerController strikerCtrl = strikerObj.AddComponent<StrikerController>();
        strikerCtrl.aimLine = aimLine;

        // 11. GameManager Setup
        GameObject gmObj = new GameObject("GameManager");
        GameManager gm = gmObj.AddComponent<GameManager>();
        gm.strikerController = strikerCtrl;
        gm.powderSystem = powderSys;
        gm.mainCamera = cam;

        // 12. Arabic Mobile HUD with Dual Wide Circular-Knob Sliders
        BuildArabicMobileHUD(gm, strikerCtrl, knobSprite, trackSprite);

        EditorSceneManager.SaveScene(newScene, ScenePath);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("Carrom 3D Arabic Luxury Scene Built & Saved at " + ScenePath);
    }

    [MenuItem("Carrom/Build Android APK & Install")]
    public static void BuildAndroidAPK()
    {
        if (!File.Exists(ScenePath))
        {
            BuildScene();
        }

        string buildDir = "Builds";
        string buildPath = Path.Combine(buildDir, "Carrom3D.apk");
        EnsureDirectory(buildDir);

        EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
        ConfigureAndroidExternalTools();

        PlayerSettings.companyName = "CarromStudio";
        PlayerSettings.productName = "Carrom 3D";
        var androidTarget = UnityEditor.Build.NamedBuildTarget.Android;
        PlayerSettings.SetApplicationIdentifier(androidTarget, "com.carromstudio.carrom3d");
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
        PlayerSettings.SetScriptingBackend(androidTarget, ScriptingImplementation.Mono2x);
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
        PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)34;
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARMv7;

        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };

        BuildPlayerOptions options = new BuildPlayerOptions
        {
            scenes = new[] { ScenePath },
            locationPathName = buildPath,
            target = BuildTarget.Android,
            options = BuildOptions.None
        };

        UnityEditor.Build.Reporting.BuildReport report = BuildPipeline.BuildPlayer(options);
        if (report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded)
        {
            Debug.Log("APK Build SUCCEEDED: " + buildPath + " (" + report.summary.totalSize + " bytes)");
        }
        else
        {
            Debug.LogError("APK Build FAILED: " + report.summary.result);
        }
    }

    private static void ConfigureAndroidExternalTools()
    {
        var extType = System.Type.GetType("UnityEditor.Android.AndroidExternalToolsSettings, UnityEditor.Android.Extensions");
        if (extType == null) return;

        string embeddedJdk = Path.Combine(EditorApplication.applicationContentsPath, "PlaybackEngines/AndroidPlayer/OpenJDK");
        if (!Directory.Exists(embeddedJdk))
        {
            string[] jdkCandidates = {
                @"C:\Program Files\Eclipse Adoptium\jdk-17.0.19.10-hotspot",
                @"C:\Program Files\Android\Android Studio\jbr"
            };
            foreach (var c in jdkCandidates)
            {
                if (Directory.Exists(c))
                {
                    SetStaticProp(extType, "useEmbeddedJDK", false);
                    SetStaticProp(extType, "jdkRootPath", c);
                    break;
                }
            }
        }

        string embeddedSdk = Path.Combine(EditorApplication.applicationContentsPath, "PlaybackEngines/AndroidPlayer/SDK");
        if (!Directory.Exists(embeddedSdk))
        {
            string localSdk = Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.LocalApplicationData), @"Android\Sdk");
            if (Directory.Exists(localSdk))
            {
                SetStaticProp(extType, "useEmbeddedSDK", false);
                SetStaticProp(extType, "sdkRootPath", localSdk);
            }
        }

        string embeddedNdk = Path.Combine(EditorApplication.applicationContentsPath, "PlaybackEngines/AndroidPlayer/NDK");
        if (!Directory.Exists(embeddedNdk))
        {
            string ndkShim = @"C:\Users\lenovo\.gemini\antigravity\scratch\ndk_r27c";
            if (Directory.Exists(ndkShim))
            {
                SetStaticProp(extType, "useEmbeddedNDK", false);
                SetStaticProp(extType, "ndkRootPath", ndkShim);
            }
        }
    }

    private static void SetStaticProp(System.Type t, string propName, object val)
    {
        var p = t.GetProperty(propName, System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
        if (p != null && p.CanWrite) p.SetValue(null, val);
    }

    // --- Helper Builders ---

    private static void CreateWall(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat, PhysicsMaterial physMat)
    {
        GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
        wall.name = name;
        wall.transform.SetParent(parent);
        wall.transform.position = pos;
        wall.transform.localScale = scale;
        wall.GetComponent<Renderer>().sharedMaterial = mat;
        wall.GetComponent<BoxCollider>().sharedMaterial = physMat;
    }

    private static void CreateTrimBar(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat)
    {
        GameObject bar = GameObject.CreatePrimitive(PrimitiveType.Cube);
        bar.name = name;
        bar.transform.SetParent(parent);
        bar.transform.position = pos;
        bar.transform.localScale = scale;
        bar.GetComponent<Renderer>().sharedMaterial = mat;
        DestroyImmediate(bar.GetComponent<BoxCollider>());
    }

    private static void CreatePocket(Transform parent, string name, Vector3 pos, Material pitMat, Material netMat)
    {
        GameObject pocket = new GameObject(name);
        pocket.transform.SetParent(parent);
        pocket.transform.position = pos;

        SphereCollider trigger = pocket.AddComponent<SphereCollider>();
        trigger.isTrigger = true;
        trigger.radius = 0.55f;

        GameObject pit = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        pit.name = "PitDisc";
        pit.transform.SetParent(pocket.transform, false);
        pit.transform.localPosition = new Vector3(0f, -0.45f, 0f);
        pit.transform.localScale = new Vector3(1.10f, 0.02f, 1.10f);
        pit.GetComponent<Renderer>().sharedMaterial = pitMat;
        pit.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        DestroyImmediate(pit.GetComponent<CapsuleCollider>());

        GameObject netObj = new GameObject("CottonNetVisual");
        netObj.transform.SetParent(pocket.transform, false);
        netObj.transform.localPosition = new Vector3(0f, 0.005f, 0f);
        MeshFilter mf = netObj.AddComponent<MeshFilter>();
        MeshRenderer mr = netObj.AddComponent<MeshRenderer>();
        mr.sharedMaterial = netMat;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        PocketNet net = pocket.AddComponent<PocketNet>();
        net.netVisual = netObj.transform;
        net.netMeshFilter = mf;
        net.captureRadius = 0.53f;
    }

    private static void CreateStone(Transform parent, string name, Vector3 pos, Material mat, Material shadowMat,
        PhysicsMaterial noneMat, PhysicsMaterial lightMat, PhysicsMaterial fullMat, string type)
    {
        GameObject stone = new GameObject(name);
        stone.transform.SetParent(parent);
        stone.transform.position = pos;

        GameObject visual = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        visual.name = "Visual";
        visual.transform.SetParent(stone.transform, false);
        visual.transform.localScale = new Vector3(0.65f, 0.068f, 0.65f);
        visual.GetComponent<Renderer>().sharedMaterial = mat;
        DestroyImmediate(visual.GetComponent<CapsuleCollider>());

        CreateShadowChild(stone.transform, shadowMat, 0.76f);

        SphereCollider col = stone.AddComponent<SphereCollider>();
        col.radius = 0.325f;
        col.sharedMaterial = lightMat;

        Rigidbody rb = stone.AddComponent<Rigidbody>();
        rb.mass = 1.0f;
        rb.useGravity = false;
        rb.constraints = RigidbodyConstraints.FreezePositionY | RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        rb.interpolation = RigidbodyInterpolation.Interpolate;

        StonePhysics sp = stone.AddComponent<StonePhysics>();
        sp.stoneType = type;
        sp.noneMaterial = noneMat;
        sp.lightMaterial = lightMat;
        sp.fullMaterial = fullMat;
    }

    private static void CreateShadowChild(Transform parent, Material shadowMat, float size)
    {
        GameObject sh = GameObject.CreatePrimitive(PrimitiveType.Quad);
        sh.name = "ShadowDisc";
        sh.transform.SetParent(parent, false);
        sh.transform.localPosition = new Vector3(0.02f, -0.072f, -0.02f);
        sh.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        sh.transform.localScale = new Vector3(size, size, 1f);
        Renderer r = sh.GetComponent<Renderer>();
        r.sharedMaterial = shadowMat;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        DestroyImmediate(sh.GetComponent<MeshCollider>());
    }

    private static ParticleSystem CreatePowderParticles(Transform parent, string name, bool isAmbient)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        obj.transform.position = new Vector3(0f, 0.04f, 0f);

        ParticleSystem ps = obj.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.playOnAwake = isAmbient;
        main.startLifetime = isAmbient ? 3.5f : 2.0f;
        main.startSpeed = isAmbient ? 0.05f : 0f;
        main.startSize = isAmbient ? 0.05f : 0.075f;
        main.startColor = new Color(0.95f, 0.93f, 0.88f, isAmbient ? 0.20f : 0.28f);
        main.maxParticles = isAmbient ? 280 : 550;

        var emission = ps.emission;
        emission.rateOverTime = isAmbient ? 16f : 0f;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(8.6f, 0.05f, 8.6f);

        var colOverLife = ps.colorOverLifetime;
        colOverLife.enabled = true;
        Gradient grad = new Gradient();
        grad.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(0f, 1f) }
        );
        colOverLife.color = grad;

        var renderer = obj.GetComponent<ParticleSystemRenderer>();
        Shader pShader = Shader.Find("Sprites/Default");
        if (pShader != null)
        {
            Material pMat = new Material(pShader);
            pMat.color = Color.white;
            AssetDatabase.CreateAsset(pMat, Path.Combine(GenDir, name + "Mat.mat"));
            renderer.sharedMaterial = pMat;
        }
        return ps;
    }

    private static void BuildArabicMobileHUD(GameManager gm, StrikerController strikerCtrl, Sprite knobSprite, Sprite trackSprite)
    {
        GameObject esObj = new GameObject("EventSystem");
        esObj.AddComponent<EventSystem>();
        esObj.AddComponent<StandaloneInputModule>();

        GameObject canvasObj = new GameObject("HUDCanvas");
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080f, 1920f);
        scaler.matchWidthOrHeight = 0.5f;
        canvasObj.AddComponent<GraphicRaycaster>();

        Font uiFont = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/tahomabd.ttf");
        if (uiFont == null) uiFont = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/tahoma.ttf");
        if (uiFont == null) uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        Color darkPanel = new Color(0.075f, 0.07f, 0.07f, 0.94f);
        Color cardFill = new Color(0.14f, 0.135f, 0.13f, 1f);
        Color goldColor = new Color(0.88f, 0.72f, 0.26f, 1f);
        Color cyanColor = new Color(0.05f, 0.90f, 0.82f, 1f);
        Color crimsonColor = new Color(0.68f, 0.11f, 0.14f, 1f);
        Color ivoryColor = new Color(0.96f, 0.92f, 0.84f, 1f);

        // --- Top HUD Bar ---
        GameObject topBar = CreatePanel(canvasObj.transform, "TopHUD", darkPanel,
            new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0f, -14f), new Vector2(-32f, 224f));

        CreatePanel(topBar.transform, "TopGoldDivider", goldColor,
            new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f),
            Vector2.zero, new Vector2(0f, 3f));

        gm.turnText = CreateText(topBar.transform, "TurnText", ArabicShaper.Fix("الدور: اللاعب الأبيض"), uiFont, 40, goldColor,
            TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -36f), new Vector2(920f, 58f));

        gm.whiteCountText = CreateText(topBar.transform, "WhiteCountText", ArabicShaper.Fix("الأبيض: 9"), uiFont, 33, ivoryColor,
            TextAnchor.MiddleRight, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-210f, -98f), new Vector2(340f, 48f));

        gm.blackCountText = CreateText(topBar.transform, "BlackCountText", ArabicShaper.Fix("الأسود: 9"), uiFont, 33, new Color(0.80f, 0.80f, 0.82f),
            TextAnchor.MiddleLeft, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(210f, -98f), new Vector2(340f, 48f));

        Button powderBtn = CreateButton(topBar.transform, "PowderButton", ArabicShaper.Fix("البودرة: خفيف"), uiFont, 29,
            cardFill, cyanColor,
            new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-235f, 46f), new Vector2(400f, 64f));
        gm.powderButton = powderBtn;
        gm.powderText = powderBtn.GetComponentInChildren<Text>();

        Button resetBtn = CreateButton(topBar.transform, "ResetButton", ArabicShaper.Fix("إعادة اللعب"), uiFont, 29,
            crimsonColor, Color.white,
            new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(215f, 46f), new Vector2(360f, 64f));
        gm.resetButton = resetBtn;

        // --- Top Striker Slider Panel (Player 2 / Black) ---
        GameObject topSliderPanel = CreatePanel(canvasObj.transform, "TopSliderPanel", darkPanel,
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0f, -252f), new Vector2(980f, 148f));
        CreatePanel(topSliderPanel.transform, "TopSliderGoldLine", goldColor,
            new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f),
            Vector2.zero, new Vector2(0f, 3f));

        CreateText(topSliderPanel.transform, "TopSliderLabel", ArabicShaper.Fix("مضرب الأسود (يمين - يسار)"), uiFont, 26, new Color(0.82f, 0.82f, 0.85f),
            TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -26f), new Vector2(780f, 40f));

        strikerCtrl.topSlider = CreateWideStrikerSlider(topSliderPanel.transform, "TopStrikerSlider", knobSprite, trackSprite, goldColor);

        // --- Floating Status Banner (centered cleanly, auto-hidden when idle) ---
        GameObject bannerObj = CreatePanel(canvasObj.transform, "StatusBanner", new Color(0.06f, 0.06f, 0.07f, 0.92f),
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0f, -412f), new Vector2(820f, 66f));
        CreatePanel(bannerObj.transform, "BannerGoldLine", goldColor,
            new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f),
            Vector2.zero, new Vector2(0f, 2f));
        gm.statusBannerContainer = bannerObj;
        gm.statusBannerText = CreateText(bannerObj.transform, "BannerText", ArabicShaper.Fix("اسحب المضرب للخلف للتصويب والإفلات"), uiFont, 28, cyanColor,
            TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(780f, 56f));

        // --- Bottom Striker Slider Panel (Player 1 / White) ---
        GameObject bottomSliderPanel = CreatePanel(canvasObj.transform, "BottomSliderPanel", darkPanel,
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
            new Vector2(0f, 42f), new Vector2(980f, 168f));
        CreatePanel(bottomSliderPanel.transform, "BottomSliderGoldLine", goldColor,
            new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
            Vector2.zero, new Vector2(0f, 3f));

        CreateText(bottomSliderPanel.transform, "BottomSliderLabel", ArabicShaper.Fix("مضرب الأبيض (يمين - يسار)"), uiFont, 26, goldColor,
            TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -28f), new Vector2(780f, 40f));

        strikerCtrl.bottomSlider = CreateWideStrikerSlider(bottomSliderPanel.transform, "BottomStrikerSlider", knobSprite, trackSprite, goldColor);
    }

    private static Slider CreateWideStrikerSlider(Transform parent, string name, Sprite knobSprite, Sprite trackSprite, Color tintColor)
    {
        GameObject sliderObj = new GameObject(name);
        sliderObj.transform.SetParent(parent, false);
        RectTransform sRect = sliderObj.AddComponent<RectTransform>();
        sRect.anchorMin = new Vector2(0.5f, 0f);
        sRect.anchorMax = new Vector2(0.5f, 0f);
        sRect.pivot = new Vector2(0.5f, 0.5f);
        sRect.anchoredPosition = new Vector2(0f, 54f);
        sRect.sizeDelta = new Vector2(900f, 88f); // Wide, comfortable touch target

        Slider slider = sliderObj.AddComponent<Slider>();

        // Wide rounded track bar
        GameObject bg = new GameObject("Background");
        bg.transform.SetParent(sliderObj.transform, false);
        Image bgImg = bg.AddComponent<Image>();
        if (trackSprite != null)
        {
            bgImg.sprite = trackSprite;
            bgImg.type = Image.Type.Sliced;
            bgImg.color = Color.white;
        }
        else
        {
            bgImg.color = new Color(0.22f, 0.21f, 0.20f, 1f);
        }
        RectTransform bgRect = bg.GetComponent<RectTransform>();
        bgRect.anchorMin = new Vector2(0f, 0.5f);
        bgRect.anchorMax = new Vector2(1f, 0.5f);
        bgRect.pivot = new Vector2(0.5f, 0.5f);
        bgRect.sizeDelta = new Vector2(0f, 32f); // Thick wide bar

        GameObject handleArea = new GameObject("Handle Slide Area");
        handleArea.transform.SetParent(sliderObj.transform, false);
        RectTransform haRect = handleArea.AddComponent<RectTransform>();
        haRect.anchorMin = Vector2.zero;
        haRect.anchorMax = Vector2.one;
        haRect.offsetMin = new Vector2(44f, 0f);
        haRect.offsetMax = new Vector2(-44f, 0f);

        // Large crisp circular knob sprite
        GameObject handle = new GameObject("Handle");
        handle.transform.SetParent(handleArea.transform, false);
        Image hImg = handle.AddComponent<Image>();
        if (knobSprite != null)
        {
            hImg.sprite = knobSprite;
            hImg.preserveAspect = true;
            hImg.color = Color.white;
        }
        else
        {
            hImg.color = tintColor;
        }
        RectTransform hRect = handle.GetComponent<RectTransform>();
        hRect.sizeDelta = new Vector2(82f, 82f);

        slider.targetGraphic = hImg;
        slider.handleRect = hRect;
        slider.direction = Slider.Direction.LeftToRight;
        return slider;
    }

    private static GameObject CreatePanel(Transform parent, string name, Color color,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 size)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        Image img = obj.AddComponent<Image>();
        img.color = color;
        RectTransform r = obj.GetComponent<RectTransform>();
        r.anchorMin = anchorMin;
        r.anchorMax = anchorMax;
        r.pivot = pivot;
        r.anchoredPosition = pos;
        r.sizeDelta = size;
        return obj;
    }

    private static Text CreateText(Transform parent, string name, string content, Font font, int size, Color color,
        TextAnchor align, Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 sizeDelta)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        Text txt = obj.AddComponent<Text>();
        txt.text = content;
        txt.font = font;
        txt.fontSize = size;
        txt.color = color;
        txt.alignment = align;

        RectTransform r = obj.GetComponent<RectTransform>();
        r.anchorMin = anchorMin;
        r.anchorMax = anchorMax;
        r.pivot = new Vector2(0.5f, 0.5f);
        r.anchoredPosition = pos;
        r.sizeDelta = sizeDelta;
        return txt;
    }

    private static Button CreateButton(Transform parent, string name, string label, Font font, int fontSize,
        Color bgColor, Color textColor, Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 sizeDelta)
    {
        GameObject btnObj = CreatePanel(parent, name, bgColor, anchorMin, anchorMax, new Vector2(0.5f, 0.5f), pos, sizeDelta);
        Button btn = btnObj.AddComponent<Button>();
        CreateText(btnObj.transform, "Label", label, font, fontSize, textColor,
            TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, sizeDelta);
        return btn;
    }

    // --- High-Resolution Tournament Carrom Texture & Sprite Generators ---

    private static Texture2D GenerateCarromBoardTexture(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
        Color bgWood = new Color(0.055f, 0.052f, 0.050f, 1f);  // Deep Dark Obsidian-Walnut
        Color gold = new Color(0.88f, 0.72f, 0.25f, 1f);        // Rich Satin Gold
        Color goldSoft = new Color(0.88f, 0.72f, 0.25f, 0.62f);
        Color crimson = new Color(0.68f, 0.06f, 0.09f, 1f);     // Deep Ruby Crimson
        Color pitDark = new Color(0.015f, 0.015f, 0.015f, 1f);

        Color[] pixels = new Color[size * size];
        float half = size * 0.5f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float grain = Mathf.PerlinNoise(x * 0.012f, y * 0.003f) * 0.018f
                            + Mathf.PerlinNoise(x * 0.045f, y * 0.010f) * 0.008f;
                float dist01 = Vector2.Distance(new Vector2(x, y), new Vector2(half, half)) / (size * 0.72f);
                float shade = 1.04f - dist01 * 0.16f + grain;
                pixels[y * size + x] = new Color(bgWood.r * shade, bgWood.g * shade, bgWood.b * shade, 1f);
            }
        }
        tex.SetPixels(pixels);

        float pxPerUnit = size / 10f;
        Vector2 c = new Vector2(half, half);

        // --- Ornate Center Medallion & 8-Pointed Lotus Compass Star ---
        DrawCircleRing(tex, c, 1.40f * pxPerUnit, 5.5f, gold);
        DrawCircleRing(tex, c, 1.28f * pxPerUnit, 2.2f, goldSoft);

        // 8 pointed star petals (alternating gold & crimson inner diamonds)
        for (int i = 0; i < 8; i++)
        {
            float a = i * Mathf.PI / 4f;
            float spread = (i % 2 == 0) ? 0.17f : 0.13f;
            float tipR = (i % 2 == 0) ? 1.23f : 1.05f;
            Color petalColor = (i % 2 == 0) ? gold : crimson;

            Vector2 pBase = c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (0.38f * pxPerUnit);
            Vector2 pTip = c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (tipR * pxPerUnit);
            Vector2 pLeft = c + new Vector2(Mathf.Cos(a - spread), Mathf.Sin(a - spread)) * (0.68f * pxPerUnit);
            Vector2 pRight = c + new Vector2(Mathf.Cos(a + spread), Mathf.Sin(a + spread)) * (0.68f * pxPerUnit);

            DrawFilledQuad(tex, pBase, pLeft, pTip, pRight, petalColor);
            DrawLine(tex, pBase, pLeft, 2.2f, gold);
            DrawLine(tex, pLeft, pTip, 2.2f, gold);
            DrawLine(tex, pTip, pRight, 2.2f, gold);
            DrawLine(tex, pRight, pBase, 2.2f, gold);
        }

        // Center Queen Medallion
        DrawFilledCircle(tex, c, 0.34f * pxPerUnit, crimson);
        DrawCircleRing(tex, c, 0.34f * pxPerUnit, 4.2f, gold);
        DrawFilledCircle(tex, c, 0.11f * pxPerUnit, gold);

        // --- 4 Baselines (Strictly spaced so red circles NEVER touch!) ---
        float baseDist = 3.55f * pxPerUnit;
        float baseSpan = 2.42f * pxPerUnit;
        float lineHalfGap = 0.18f * pxPerUnit;
        float endCircleR = 0.185f * pxPerUnit;

        for (int side = 0; side < 4; side++)
        {
            float ang = side * Mathf.PI * 0.5f;
            Vector2 dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
            Vector2 perp = new Vector2(-dir.y, dir.x);
            Vector2 mid = c + perp * baseDist;

            DrawLine(tex, mid - dir * baseSpan + perp * lineHalfGap, mid + dir * baseSpan + perp * lineHalfGap, 4.2f, gold);
            DrawLine(tex, mid - dir * baseSpan - perp * lineHalfGap, mid + dir * baseSpan - perp * lineHalfGap, 2.5f, gold);

            Vector2 endL = mid - dir * baseSpan;
            Vector2 endR = mid + dir * baseSpan;
            DrawFilledCircle(tex, endL, endCircleR, crimson);
            DrawCircleRing(tex, endL, endCircleR, 3.6f, gold);
            DrawFilledCircle(tex, endR, endCircleR, crimson);
            DrawCircleRing(tex, endR, endCircleR, 3.6f, gold);
        }

        // --- 4 Diagonal Foul Arrows + Corner Pockets ---
        float[] sx = { -1f, 1f, -1f, 1f };
        float[] sy = { -1f, -1f, 1f, 1f };
        for (int i = 0; i < 4; i++)
        {
            Vector2 diag = new Vector2(sx[i], sy[i]).normalized;
            Vector2 start = c + diag * (1.76f * pxPerUnit);
            Vector2 end = c + diag * (4.48f * pxPerUnit);
            DrawLine(tex, start, end, 3.2f, new Color(gold.r, gold.g, gold.b, 0.82f));

            Vector2 arcCenter = c + diag * (4.16f * pxPerUnit);
            float baseAngle = Mathf.Atan2(diag.y, diag.x);
            DrawArc(tex, arcCenter, 0.38f * pxPerUnit, baseAngle + 0.58f, baseAngle + Mathf.PI * 2f - 0.58f, 3.0f, goldSoft);

            Vector2 pCenter = c + new Vector2(sx[i] * 4.35f * pxPerUnit, sy[i] * 4.35f * pxPerUnit);
            DrawFilledCircle(tex, pCenter, 0.55f * pxPerUnit, pitDark);
            DrawCircleRing(tex, pCenter, 0.57f * pxPerUnit, 5.0f, gold);
        }

        tex.Apply();
        return tex;
    }

    private static Texture2D GenerateCircularKnobTexture(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
        float half = size * 0.5f;
        Color gold = new Color(0.90f, 0.74f, 0.28f, 1f);
        Color darkRing = new Color(0.10f, 0.10f, 0.11f, 1f);
        Color cyanCore = new Color(0.05f, 0.90f, 0.82f, 1f);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float r = Vector2.Distance(new Vector2(x, y), new Vector2(half, half)) / (half - 2f);
                if (r > 1.0f)
                {
                    tex.SetPixel(x, y, Color.clear);
                    continue;
                }

                float edgeAA = Mathf.Clamp01((1.0f - r) * (half * 0.35f));
                Color c;
                if (r < 0.44f) c = cyanCore;
                else if (r < 0.62f) c = darkRing;
                else c = gold;
                c.a = edgeAA;
                tex.SetPixel(x, y, c);
            }
        }
        tex.Apply();
        return tex;
    }

    private static Texture2D GeneratePillTexture(int w, int h, Color fill, Color border)
    {
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, true);
        float r = h * 0.5f;
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                float cx = Mathf.Clamp(x, r, w - r);
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(cx, r));
                if (d > r)
                {
                    tex.SetPixel(x, y, Color.clear);
                }
                else if (d > r - 3.5f)
                {
                    tex.SetPixel(x, y, border);
                }
                else
                {
                    tex.SetPixel(x, y, fill);
                }
            }
        }
        tex.Apply();
        return tex;
    }

    private static Texture2D GenerateCottonNetTexture(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
        Color[] px = new Color[size * size];
        float freq = 9f;

        for (int y = 0; y < size; y++)
        {
            float v = (float)y / size;
            for (int x = 0; x < size; x++)
            {
                float u = (float)x / size;
                float d1 = Mathf.Abs(Mathf.Sin((u + v) * Mathf.PI * freq));
                float d2 = Mathf.Abs(Mathf.Sin((u - v) * Mathf.PI * freq));
                float strand = Mathf.Max(
                    Mathf.SmoothStep(0.76f, 0.94f, 1f - d1),
                    Mathf.SmoothStep(0.76f, 0.94f, 1f - d2)
                );

                if (v < 0.11f) strand = Mathf.Max(strand, 0.96f);

                float shade = 0.94f + 0.06f * Mathf.PerlinNoise(u * 18f, v * 18f);
                px[y * size + x] = new Color(shade, shade * 0.98f, shade * 0.94f, strand);
            }
        }
        tex.SetPixels(px);
        tex.Apply();
        return tex;
    }

    private static Texture2D GenerateStoneTexture(int size, Color baseColor, Color accentColor, Color rimColor)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
        float half = size * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float r = Vector2.Distance(new Vector2(x, y), new Vector2(half, half)) / half;
                Color c = baseColor;

                if (r > 0.86f)
                {
                    c = rimColor;
                }
                else if (Mathf.Abs(r - 0.72f) < 0.050f || Mathf.Abs(r - 0.44f) < 0.040f || r < 0.16f)
                {
                    c = Color.Lerp(baseColor, accentColor, 0.92f);
                }
                else if (r > 0.52f && r < 0.65f)
                {
                    c = Color.Lerp(baseColor, rimColor, 0.12f);
                }

                c.a = 1f;
                tex.SetPixel(x, y, c);
            }
        }
        tex.Apply();
        return tex;
    }

    private static Texture2D GenerateShadowDiscTexture(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
        float half = size * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float r = Vector2.Distance(new Vector2(x, y), new Vector2(half, half)) / half;
                float alpha = Mathf.SmoothStep(1.0f, 0.55f, r) * 0.72f;
                tex.SetPixel(x, y, new Color(0f, 0f, 0f, alpha));
            }
        }
        tex.Apply();
        return tex;
    }

    private static Texture2D GeneratePowderOverlayTexture(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float n1 = Mathf.PerlinNoise(x * 0.03f, y * 0.03f);
                float n2 = Mathf.PerlinNoise(x * 0.12f + 13.7f, y * 0.12f + 7.1f);
                float dust = Mathf.Clamp01((n1 * 0.65f + n2 * 0.35f) - 0.28f) * 1.25f;
                tex.SetPixel(x, y, new Color(1f, 0.99f, 0.95f, dust));
            }
        }
        tex.Apply();
        return tex;
    }

    private static void DrawFilledQuad(Texture2D tex, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color col)
    {
        int x0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(Mathf.Min(a.x, b.x), Mathf.Min(c.x, d.x))));
        int x1 = Mathf.Min(tex.width - 1, Mathf.CeilToInt(Mathf.Max(Mathf.Max(a.x, b.x), Mathf.Max(c.x, d.x))));
        int y0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(Mathf.Min(a.y, b.y), Mathf.Min(c.y, d.y))));
        int y1 = Mathf.Min(tex.height - 1, Mathf.CeilToInt(Mathf.Max(Mathf.Max(a.y, b.y), Mathf.Max(c.y, d.y))));

        for (int y = y0; y <= y1; y++)
        {
            for (int x = x0; x <= x1; x++)
            {
                Vector2 p = new Vector2(x, y);
                if (PointInTri(p, a, b, c) || PointInTri(p, a, c, d))
                {
                    tex.SetPixel(x, y, Color.Lerp(tex.GetPixel(x, y), col, col.a));
                }
            }
        }
    }

    private static bool PointInTri(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
    {
        float s = (a.x - c.x) * (p.y - c.y) - (a.y - c.y) * (p.x - c.x);
        float t = (b.x - a.x) * (p.y - a.y) - (b.y - a.y) * (p.x - a.x);
        if ((s < 0) != (t < 0) && s != 0 && t != 0) return false;
        float d = (c.x - b.x) * (p.y - b.y) - (c.y - b.y) * (p.x - b.x);
        return d == 0 || (d < 0) == (s + t <= 0);
    }

    private static void DrawFilledCircle(Texture2D tex, Vector2 center, float radius, Color col)
    {
        int x0 = Mathf.Max(0, Mathf.FloorToInt(center.x - radius - 1));
        int x1 = Mathf.Min(tex.width - 1, Mathf.CeilToInt(center.x + radius + 1));
        int y0 = Mathf.Max(0, Mathf.FloorToInt(center.y - radius - 1));
        int y1 = Mathf.Min(tex.height - 1, Mathf.CeilToInt(center.y + radius + 1));
        for (int y = y0; y <= y1; y++)
        {
            for (int x = x0; x <= x1; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), center);
                float aa = Mathf.Clamp01(radius - d + 0.5f);
                if (aa > 0f)
                {
                    tex.SetPixel(x, y, Color.Lerp(tex.GetPixel(x, y), col, aa * col.a));
                }
            }
        }
    }

    private static void DrawCircleRing(Texture2D tex, Vector2 center, float radius, float thickness, Color col)
    {
        float halfT = thickness * 0.5f;
        int x0 = Mathf.Max(0, Mathf.FloorToInt(center.x - radius - halfT - 1));
        int x1 = Mathf.Min(tex.width - 1, Mathf.CeilToInt(center.x + radius + halfT + 1));
        int y0 = Mathf.Max(0, Mathf.FloorToInt(center.y - radius - halfT - 1));
        int y1 = Mathf.Min(tex.height - 1, Mathf.CeilToInt(center.y + radius + halfT + 1));
        for (int y = y0; y <= y1; y++)
        {
            for (int x = x0; x <= x1; x++)
            {
                float d = Mathf.Abs(Vector2.Distance(new Vector2(x, y), center) - radius);
                float aa = Mathf.Clamp01(halfT - d + 0.5f);
                if (aa > 0f)
                {
                    tex.SetPixel(x, y, Color.Lerp(tex.GetPixel(x, y), col, aa * col.a));
                }
            }
        }
    }

    private static void DrawArc(Texture2D tex, Vector2 center, float radius, float startRad, float endRad, float thickness, Color col)
    {
        int segs = 48;
        Vector2 prev = center + new Vector2(Mathf.Cos(startRad), Mathf.Sin(startRad)) * radius;
        for (int i = 1; i <= segs; i++)
        {
            float a = Mathf.Lerp(startRad, endRad, (float)i / segs);
            Vector2 next = center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius;
            DrawLine(tex, prev, next, thickness, col);
            prev = next;
        }
    }

    private static void DrawLine(Texture2D tex, Vector2 a, Vector2 b, float thickness, Color col)
    {
        int steps = Mathf.CeilToInt(Vector2.Distance(a, b) * 1.5f);
        float halfT = thickness * 0.5f;
        for (int i = 0; i <= steps; i++)
        {
            Vector2 p = Vector2.Lerp(a, b, (float)i / Mathf.Max(1, steps));
            int x0 = Mathf.Max(0, Mathf.FloorToInt(p.x - halfT));
            int x1 = Mathf.Min(tex.width - 1, Mathf.CeilToInt(p.x + halfT));
            int y0 = Mathf.Max(0, Mathf.FloorToInt(p.y - halfT));
            int y1 = Mathf.Min(tex.height - 1, Mathf.CeilToInt(p.y + halfT));
            for (int y = y0; y <= y1; y++)
            {
                for (int x = x0; x <= x1; x++)
                {
                    tex.SetPixel(x, y, Color.Lerp(tex.GetPixel(x, y), col, col.a));
                }
            }
        }
    }

    private static Texture2D SaveTexture(Texture2D tex, string fileName, bool alphaIsTransparency)
    {
        string path = Path.Combine(GenDir, fileName);
        File.WriteAllBytes(path, tex.EncodeToPNG());
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer != null)
        {
            importer.alphaIsTransparency = alphaIsTransparency;
            importer.filterMode = FilterMode.Bilinear;
            importer.anisoLevel = 4;
            importer.wrapMode = fileName.Contains("Net") ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    private static Sprite SaveSprite(Texture2D tex, string fileName, bool nineSlice)
    {
        string path = Path.Combine(GenDir, fileName);
        File.WriteAllBytes(path, tex.EncodeToPNG());
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer != null)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            if (nineSlice)
            {
                importer.spriteBorder = new Vector4(24, 12, 24, 12);
            }
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    private static Material CreateAndSaveMaterial(string name, Color color, Texture2D mainTex, float metallic, float smoothness, bool transparent, bool disableSpecular)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        bool isUrp = shader != null;
        if (!isUrp) shader = Shader.Find("Standard");

        Material mat = new Material(shader);
        if (mainTex != null)
        {
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", mainTex);
            mat.mainTexture = mainTex;
        }
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
        mat.color = color;

        if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
        if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", smoothness);

        if (disableSpecular)
        {
            if (mat.HasProperty("_SpecularHighlights")) mat.SetFloat("_SpecularHighlights", 0f);
            if (mat.HasProperty("_EnvironmentReflections")) mat.SetFloat("_EnvironmentReflections", 0f);
            mat.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
            mat.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
        }

        if (transparent)
        {
            if (isUrp)
            {
                mat.SetFloat("_Surface", 1f);
                mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                mat.SetInt("_ZWrite", 0);
                mat.renderQueue = 3000;
            }
            else
            {
                mat.SetFloat("_Mode", 3f);
                mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                mat.SetInt("_ZWrite", 0);
                mat.DisableKeyword("_ALPHATEST_ON");
                mat.EnableKeyword("_ALPHABLEND_ON");
                mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                mat.renderQueue = 3000;
            }
        }

        string path = Path.Combine(GenDir, name + ".mat");
        AssetDatabase.CreateAsset(mat, path);
        return AssetDatabase.LoadAssetAtPath<Material>(path);
    }

    private static Material CreateAndSaveUnlitMaterial(string name, Color color, Texture2D mainTex)
    {
        Shader shader = Shader.Find("Sprites/Default");
        if (shader == null) shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (shader == null) shader = Shader.Find("Unlit/Transparent");

        Material mat = new Material(shader);
        if (mainTex != null)
        {
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", mainTex);
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", mainTex);
            mat.mainTexture = mainTex;
        }
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
        mat.color = color;

        string path = Path.Combine(GenDir, name + ".mat");
        AssetDatabase.CreateAsset(mat, path);
        return AssetDatabase.LoadAssetAtPath<Material>(path);
    }

    private static PhysicsMaterial CreateAndSavePhysicsMaterial(string name, float dynFriction, float statFriction,
        float bounciness, PhysicsMaterialCombine bounceCombine)
    {
        PhysicsMaterial pm = new PhysicsMaterial(name)
        {
            dynamicFriction = dynFriction,
            staticFriction = statFriction,
            bounciness = bounciness,
            bounceCombine = bounceCombine,
            frictionCombine = PhysicsMaterialCombine.Minimum
        };
        string path = Path.Combine(GenDir, name + ".physicMaterial");
        AssetDatabase.CreateAsset(pm, path);
        return AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(path);
    }

    private static void EnsureDirectory(string dir)
    {
        if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
    }
}
#endif
