#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using System.IO;

public class CarromSceneBuilder : MonoBehaviour
{
    [MenuItem("Carrom/Build Complete Scene")]
    public static void BuildScene()
    {
        if (!Directory.Exists("Assets/Scenes"))
        {
            Directory.CreateDirectory("Assets/Scenes");
        }

        Scene newScene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

        // 1. Create Materials
        Material charcoalMat = CreateMaterial("CharcoalMat", new Color(0.12f, 0.12f, 0.12f));
        Material goldMat = CreateMaterial("GoldMat", new Color(0.83f, 0.68f, 0.21f));
        Material whiteStoneMat = CreateMaterial("WhiteStoneMat", new Color(0.95f, 0.95f, 0.92f));
        Material blackStoneMat = CreateMaterial("BlackStoneMat", new Color(0.15f, 0.15f, 0.15f));
        Material queenMat = CreateMaterial("QueenMat", new Color(0.65f, 0.05f, 0.05f));
        Material strikerMat = CreateMaterial("StrikerMat", new Color(0.15f, 0.45f, 0.85f));
        Material netMat = CreateMaterial("NetMat", new Color(0.9f, 0.9f, 0.9f, 0.7f));

        // Physics Materials
        PhysicMaterial wallPhysMat = new PhysicMaterial("WallPhysMat");
        wallPhysMat.bounciness = 0.85f;
        wallPhysMat.bounceCombine = PhysicMaterialCombine.Maximum;
        wallPhysMat.dynamicFriction = 0.05f;
        wallPhysMat.staticFriction = 0.05f;

        PhysicMaterial stonePhysMat = new PhysicMaterial("StonePhysMat");
        stonePhysMat.bounciness = 0.6f;
        stonePhysMat.bounceCombine = PhysicMaterialCombine.Average;
        stonePhysMat.dynamicFriction = 0.02f;
        stonePhysMat.staticFriction = 0.02f;

        // 2. Camera Setup
        Camera cam = Camera.main;
        if (cam == null)
        {
            GameObject camObj = new GameObject("Main Camera");
            cam = camObj.AddComponent<Camera>();
            camObj.tag = "MainCamera";
        }
        cam.transform.position = new Vector3(0, 12, 0);
        cam.transform.rotation = Quaternion.Euler(90, 0, 0);
        cam.orthographic = true;
        cam.orthographicSize = 6.0f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.06f, 0.06f, 0.06f);

        // 3. Lighting Setup
        GameObject lightObj = GameObject.Find("Directional Light");
        Light dirLight;
        if (lightObj == null)
        {
            lightObj = new GameObject("Directional Light");
            dirLight = lightObj.AddComponent<Light>();
            dirLight.type = LightType.Directional;
        }
        else
        {
            dirLight = lightObj.GetComponent<Light>();
        }
        lightObj.transform.rotation = Quaternion.Euler(50, -30, 0);
        dirLight.color = new Color(1f, 0.95f, 0.88f);
        dirLight.intensity = 1.3f;

        // 4. Table Setup
        GameObject table = GameObject.CreatePrimitive(PrimitiveType.Cube);
        table.name = "CarromTable";
        table.transform.position = new Vector3(0, -0.5f, 0);
        table.transform.localScale = new Vector3(10f, 1f, 10f);
        table.GetComponent<Renderer>().material = charcoalMat;
        table.GetComponent<BoxCollider>().sharedMaterial = stonePhysMat;

        // Table Borders (Walls)
        float tableSize = 5.0f;
        float wallThickness = 0.5f;
        float wallHeight = 0.8f;
        CreateWindowWall("Wall_Top", new Vector3(0, wallHeight / 2f, tableSize + wallThickness / 2f), new Vector3(tableSize * 2 + wallThickness, wallHeight, wallThickness), charcoalMat, wallPhysMat);
        CreateWindowWall("Wall_Bottom", new Vector3(0, wallHeight / 2f, -(tableSize + wallThickness / 2f)), new Vector3(tableSize * 2 + wallThickness, wallHeight, wallThickness), charcoalMat, wallPhysMat);
        CreateWindowWall("Wall_Left", new Vector3(-(tableSize + wallThickness / 2f), wallHeight / 2f, 0), new Vector3(wallThickness, wallHeight, tableSize * 2), charcoalMat, wallPhysMat);
        CreateWindowWall("Wall_Right", new Vector3(tableSize + wallThickness / 2f, wallHeight / 2f, 0), new Vector3(wallThickness, wallHeight, tableSize * 2), charcoalMat, wallPhysMat);

        // 5. Pockets (4 Corners)
        float pocketOffset = 4.2f;
        CreatePocket("Pocket_TopLeft", new Vector3(-pocketOffset, 0, pocketOffset), netMat);
        CreatePocket("Pocket_TopRight", new Vector3(pocketOffset, 0, pocketOffset), netMat);
        CreatePocket("Pocket_BottomLeft", new Vector3(-pocketOffset, 0, -pocketOffset), netMat);
        CreatePocket("Pocket_BottomRight", new Vector3(pocketOffset, 0, -pocketOffset), netMat);

        // 6. Powder Particle System
        GameObject powderObj = new GameObject("PowderSystem");
        powderObj.transform.position = new Vector3(0, 0.05f, 0);
        ParticleSystem ps = powderObj.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.startLifetime = 3.0f;
        main.startSpeed = 0.1f;
        main.startSize = 0.05f;
        main.startColor = new Color(1f, 1f, 1f, 0.3f);
        main.maxParticles = 500;
        var emission = ps.emission;
        emission.rateOverTime = 15f;
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(8f, 0.1f, 8f);
        PowderSystem powderSys = powderObj.AddComponent<PowderSystem>();
        powderSys.powderParticleSystem = ps;

        // 7. Stones Setup
        GameObject stonesParent = new GameObject("StonesContainer");
        CreateStone("Queen", Vector3.zero, queenMat, stonePhysMat, "Queen");

        float radius = 1.3f;
        for (int i = 0; i < 6; i++)
        {
            float angle = i * Mathf.PI / 3f;
            Vector3 pos = new Vector3(Mathf.Cos(angle) * radius, 0.1f, Mathf.Sin(angle) * radius);
            string type = (i % 2 == 0) ? "White" : "Black";
            Material mat = (i % 2 == 0) ? whiteStoneMat : blackStoneMat;
            CreateStone(type + "_" + i, pos, mat, stonePhysMat, type);
        }

        float outerRadius = 2.6f;
        for (int i = 0; i < 12; i++)
        {
            float angle = i * Mathf.PI / 6f;
            Vector3 pos = new Vector3(Mathf.Cos(angle) * outerRadius, 0.1f, Mathf.Sin(angle) * outerRadius);
            string type = (i % 2 == 0) ? "Black" : "White";
            Material mat = (i % 2 == 0) ? blackStoneMat : whiteStoneMat;
            CreateStone(type + "_" + (i + 6), pos, mat, stonePhysMat, type);
        }

        // 8. Striker Setup
        GameObject strikerObj = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        strikerObj.name = "Striker";
        strikerObj.tag = "Player";
        strikerObj.transform.position = new Vector3(0, 0.15f, -4.0f);
        strikerObj.transform.localScale = new Vector3(1.2f, 0.1f, 1.2f);
        strikerObj.GetComponent<Renderer>().material = strikerMat;
        Rigidbody strikerRb = strikerObj.AddComponent<Rigidbody>();
        strikerRb.mass = 2.0f;
        strikerRb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        strikerRb.interpolation = RigidbodyInterpolation.Interpolate;
        SphereCollider strikerCol = strikerObj.GetComponent<SphereCollider>();
        strikerCol.sharedMaterial = stonePhysMat;
        StonePhysics strikerSp = strikerObj.AddComponent<StonePhysics>();
        strikerSp.stoneType = "Striker";
        StrikerController strikerCtrl = strikerObj.AddComponent<StrikerController>();
        LineRenderer lr = strikerObj.AddComponent<LineRenderer>();
        AimLine aimLine = strikerObj.AddComponent<AimLine>();
        strikerCtrl.aimLine = aimLine;

        // 9. GameManager Setup
        GameObject gmObj = new GameObject("GameManager");
        GameManager gm = gmObj.AddComponent<GameManager>();
        gm.strikerController = strikerCtrl;
        gm.powderSystem = powderSys;

        // 10. UI Canvas Setup
        GameObject canvasObj = new GameObject("Canvas");
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvasObj.AddComponent<CanvasScaler>();
        canvasObj.AddComponent<GraphicRaycaster>();

        GameObject turnTextObj = CreateUIText(canvasObj.transform, "TurnText", "Turn: White (Player 1)", new Vector2(20, -20), TextAnchor.UpperLeft);
        GameObject whiteTextObj = CreateUIText(canvasObj.transform, "WhiteCountText", "White Stones: 9", new Vector2(20, -50), TextAnchor.UpperLeft);
        GameObject blackTextObj = CreateUIText(canvasObj.transform, "BlackCountText", "Black Stones: 9", new Vector2(20, -80), TextAnchor.UpperLeft);
        GameObject powderTextObj = CreateUIText(canvasObj.transform, "PowderText", "Powder: Light", new Vector2(20, -110), TextAnchor.UpperLeft);

        gm.turnText = turnTextObj.GetComponent<Text>();
        gm.whiteCountText = whiteTextObj.GetComponent<Text>();
        gm.blackCountText = blackTextObj.GetComponent<Text>();
        gm.powderText = powderTextObj.GetComponent<Text>();

        EditorSceneManager.SaveScene(newScene, "Assets/Scenes/CarromScene.unity");
        AssetDatabase.SaveAssets();

        Debug.Log("Carrom Complete Scene Built and Saved Successfully at Assets/Scenes/CarromScene.unity!");
    }

    [MenuItem("Carrom/Build Android APK & Install")]
    public static void BuildAndroidAPK()
    {
        string buildPath = "Builds/CarromGame.apk";
        if (!Directory.Exists("Builds")) Directory.CreateDirectory("Builds");

        EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);

        string[] scenes = { "Assets/Scenes/CarromScene.unity" };
        BuildPlayerOptions buildPlayerOptions = new BuildPlayerOptions();
        buildPlayerOptions.scenes = scenes;
        buildPlayerOptions.locationPathName = buildPath;
        buildPlayerOptions.target = BuildTarget.Android;
        buildPlayerOptions.options = BuildOptions.None;

        UnityEditor.Build.Reporting.BuildReport report = BuildPipeline.BuildPlayer(buildPlayerOptions);
        UnityEditor.Build.Reporting.BuildSummary summary = report.summary;

        if (summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded)
        {
            Debug.Log("APK Build succeeded: " + summary.totalSize + " bytes");
            try
            {
                System.Diagnostics.Process.Start("adb", "install -r " + buildPath);
                Debug.Log("Installing APK on connected phone via ADB...");
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("ADB install failed: " + e.Message);
            }
        }
        else
        {
            Debug.LogError("APK Build failed");
        }
    }

    private static Material CreateMaterial(string name, Color color)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        Material mat = new Material(shader);
        mat.color = color;
        if (name.Contains("Charcoal"))
        {
            mat.SetFloat("_Metallic", 0.0f);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.35f);
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", 0.35f);
        }
        else if (name.Contains("Stone") || name.Contains("Striker"))
        {
            mat.SetFloat("_Metallic", 0.1f);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.7f);
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", 0.7f);
        }
        return mat;
    }

    private static void CreateWindowWall(string name, Vector3 pos, Vector3 scale, Material mat, PhysicMaterial physMat)
    {
        GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
        wall.name = name;
        wall.transform.position = pos;
        wall.transform.localScale = scale;
        wall.GetComponent<Renderer>().material = mat;
        wall.GetComponent<BoxCollider>().sharedMaterial = physMat;
    }

    private static void CreatePocket(string name, Vector3 pos, Material netMat)
    {
        GameObject pocket = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        Destroy(pocket.GetComponent<CapsuleCollider>());
        pocket.name = name;
        pocket.transform.position = pos;
        pocket.transform.localScale = new Vector3(1.2f, 0.1f, 1.2f);
        pocket.GetComponent<Renderer>().enabled = false;

        SphereCollider col = pocket.AddComponent<SphereCollider>();
        col.isTrigger = true;
        col.radius = 0.6f;

        GameObject netVisual = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        netVisual.name = "NetVisual";
        netVisual.transform.SetParent(pocket.transform);
        netVisual.transform.localPosition = new Vector3(0, -0.5f, 0);
        netVisual.transform.localScale = new Vector3(0.9f, 0.5f, 0.9f);
        netVisual.GetComponent<Renderer>().material = netMat;
        Destroy(netVisual.GetComponent<Collider>());

        PocketNet net = pocket.AddComponent<PocketNet>();
        net.netVisual = netVisual.transform;
    }

    private static void CreateStone(string name, Vector3 pos, Material mat, PhysicMaterial physMat, string type)
    {
        GameObject stone = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        stone.name = name;
        stone.tag = "Stone";
        stone.transform.position = pos;
        stone.transform.localScale = new Vector3(0.85f, 0.08f, 0.85f);
        stone.GetComponent<Renderer>().material = mat;

        Rigidbody rb = stone.AddComponent<Rigidbody>();
        rb.mass = 1.0f;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        rb.interpolation = RigidbodyInterpolation.Interpolate;

        SphereCollider col = stone.GetComponent<SphereCollider>();
        col.sharedMaterial = physMat;

        StonePhysics sp = stone.AddComponent<StonePhysics>();
        sp.stoneType = type;
        sp.noneMaterial = physMat;
        sp.lightMaterial = physMat;
        sp.fullMaterial = physMat;
    }

    private static GameObject CreateUIText(Transform parent, string name, string text, Vector2 anchoredPos, TextAnchor alignment)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        Text txt = obj.AddComponent<Text>();
        txt.text = text;
        txt.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        txt.fontSize = 18;
        txt.color = new Color(0.83f, 0.68f, 0.21f);
        txt.alignment = alignment;

        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0, 1);
        rect.anchorMax = new Vector2(0, 1);
        rect.pivot = new Vector2(0, 1);
        rect.anchoredPosition = anchoredPos;
        rect.sizeDelta = new Vector2(300, 40);

        return obj;
    }
}
#endif
