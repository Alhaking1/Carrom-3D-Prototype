using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

    public enum PowderLevel { None, Light, Full }

    [Header("Game State")]
    public int whiteStonesCount = 9;
    public int blackStonesCount = 9;
    public bool queenOnBoard = true;
    public bool isPlayerOneTurn = true; // True = White (P1), False = Black (P2)
    public PowderLevel currentPowder = PowderLevel.Light;

    [Header("UI References")]
    public Text turnText;
    public Text whiteCountText;
    public Text blackCountText;
    public Text powderText;
    public Text statusBannerText;
    public GameObject statusBannerContainer;
    public Button powderButton;
    public Button resetButton;

    [Header("Scene References")]
    public StrikerController strikerController;
    public PowderSystem powderSystem;
    public Camera mainCamera;
    public RectTransform topSliderPanel;
    public RectTransform bottomSliderPanel;

    [Header("Camera Auto-Fit")]
    public float boardFullWidth = 10.95f;

    // Turn tracking
    private bool shotInProgress = false;
    private float restTimer = 0f;
    private bool ownStonePocketedThisTurn = false;
    private bool strikerPocketedThisTurn = false;
    private StonePhysics[] allPieces;
    private PocketNet[] allPockets;

    // Procedural audio
    private AudioSource audioSource;
    private AudioClip stoneClackClip;
    private AudioClip wallBounceClip;
    private AudioClip pocketSwishClip;
    private int lastScreenW = 0;
    private int lastScreenH = 0;
    private Coroutine bannerCoroutine;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else
        {
            Destroy(gameObject);
            return;
        }

        // High-precision 60 FPS mobile setup
        Application.targetFrameRate = 60;
        QualitySettings.vSyncCount = 0;
        Time.fixedDeltaTime = 0.0083333f; // 120 Hz physics for zero tunneling
        Physics.defaultSolverIterations = 12;
        Physics.defaultSolverVelocityIterations = 6;

        SetupProceduralAudio();
    }

    private void Start()
    {
        if (mainCamera == null) mainCamera = Camera.main;
        FitCameraToScreen();

        allPieces = FindObjectsByType<StonePhysics>(FindObjectsInactive.Include);
        allPockets = FindObjectsByType<PocketNet>(FindObjectsInactive.Include);

        if (powderButton != null) powderButton.onClick.AddListener(CyclePowderLevel);
        if (resetButton != null) resetButton.onClick.AddListener(ResetMatch);

        if (statusBannerContainer == null && statusBannerText != null && statusBannerText.transform.parent != null)
        {
            statusBannerContainer = statusBannerText.transform.parent.gameObject;
        }
        if (statusBannerContainer != null)
        {
            statusBannerContainer.SetActive(false);
        }

        ApplyPowderSettings();
        UpdateUI();
        ShowBanner("اسحب المضرب للخلف للتصويب والإفلات", 3.2f);
    }

    private void Update()
    {
        if (Screen.width != lastScreenW || Screen.height != lastScreenH)
        {
            FitCameraToScreen();
        }

        // Keyboard shortcuts for desktop testing
        if (Input.GetKeyDown(KeyCode.P))
        {
            CyclePowderLevel();
        }
        if (Input.GetKeyDown(KeyCode.R))
        {
            ResetMatch();
        }

        if (shotInProgress)
        {
            MonitorBoardRest();
        }
    }

    private void FitCameraToScreen()
    {
        if (mainCamera == null) return;
        lastScreenW = Screen.width;
        lastScreenH = Screen.height;

        float aspect = (float)Screen.width / Mathf.Max(1, Screen.height);
        float requiredHalfHeight = boardFullWidth * 0.66f;
        float requiredHalfWidth = boardFullWidth * 0.515f;

        float orthoForWidth = requiredHalfWidth / Mathf.Max(0.25f, aspect);
        mainCamera.orthographicSize = Mathf.Max(requiredHalfHeight, orthoForWidth);

        float verticalBias = aspect < 0.75f ? 0.12f : 0f;
        mainCamera.transform.position = new Vector3(0f, 14f, verticalBias);

        // Snap Top & Bottom striker sliders cleanly right next to the board edges on every screen ratio
        PositionSlidersNearBoard();
    }

    private void PositionSlidersNearBoard()
    {
        if (mainCamera == null) return;
        Canvas canvas = topSliderPanel != null ? topSliderPanel.GetComponentInParent<Canvas>() :
                        (bottomSliderPanel != null ? bottomSliderPanel.GetComponentInParent<Canvas>() : null);
        if (canvas == null) return;

        RectTransform canvasRect = canvas.GetComponent<RectTransform>();
        float halfBoardWorld = 5.45f; // outer rim edge

        if (topSliderPanel != null)
        {
            Vector3 screenTop = mainCamera.WorldToScreenPoint(new Vector3(0f, 0f, halfBoardWorld));
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screenTop, null, out Vector2 localTop))
            {
                float halfPanel = topSliderPanel.rect.height * 0.5f;
                topSliderPanel.anchoredPosition = new Vector2(0f, localTop.y + halfPanel + 14f);
            }
        }

        if (bottomSliderPanel != null)
        {
            Vector3 screenBot = mainCamera.WorldToScreenPoint(new Vector3(0f, 0f, -halfBoardWorld));
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screenBot, null, out Vector2 localBot))
            {
                float halfPanel = bottomSliderPanel.rect.height * 0.5f;
                bottomSliderPanel.anchoredPosition = new Vector2(0f, localBot.y - halfPanel - 14f);
            }
        }
    }

    public void OnShotFired()
    {
        shotInProgress = true;
        restTimer = 0f;
        ownStonePocketedThisTurn = false;
        strikerPocketedThisTurn = false;
    }

    private void MonitorBoardRest()
    {
        bool anyMoving = false;
        if (allPieces != null)
        {
            for (int i = 0; i < allPieces.Length; i++)
            {
                if (allPieces[i] != null && allPieces[i].IsMoving())
                {
                    anyMoving = true;
                    break;
                }
            }
        }

        if (!anyMoving && allPockets != null)
        {
            for (int i = 0; i < allPockets.Length; i++)
            {
                if (allPockets[i] != null && allPockets[i].IsAnimatingSink)
                {
                    anyMoving = true;
                    break;
                }
            }
        }

        if (anyMoving)
        {
            restTimer = 0f;
        }
        else
        {
            restTimer += Time.deltaTime;
            if (restTimer >= 0.40f)
            {
                shotInProgress = false;
                FinishTurn();
            }
        }
    }

    private void FinishTurn()
    {
        if (whiteStonesCount <= 0 || blackStonesCount <= 0)
        {
            CheckWinCondition();
            return;
        }

        if (strikerPocketedThisTurn)
        {
            ShowBanner("خطأ! سقط المضرب في الحفرة", 2.2f);
            isPlayerOneTurn = !isPlayerOneTurn;
        }
        else if (ownStonePocketedThisTurn)
        {
            ShowBanner(isPlayerOneTurn ? "ضربة موفقة! يستمر الأبيض" : "ضربة موفقة! يستمر الأسود", 1.8f);
        }
        else
        {
            isPlayerOneTurn = !isPlayerOneTurn;
        }

        UpdateUI();
        if (strikerController != null)
        {
            strikerController.ResetStriker(isPlayerOneTurn);
        }
    }

    public void CyclePowderLevel()
    {
        if (currentPowder == PowderLevel.None) currentPowder = PowderLevel.Light;
        else if (currentPowder == PowderLevel.Light) currentPowder = PowderLevel.Full;
        else currentPowder = PowderLevel.None;

        ApplyPowderSettings();
        UpdateUI();
        ShowBanner("مستوى البودرة: " + GetArabicPowderName(currentPowder), 1.5f);
    }

    private static string GetArabicPowderName(PowderLevel lvl)
    {
        switch (lvl)
        {
            case PowderLevel.None: return "بدون";
            case PowderLevel.Light: return "خفيف";
            default: return "كثيف";
        }
    }

    private void ApplyPowderSettings()
    {
        if (powderSystem != null)
        {
            powderSystem.SetPowderLevel(currentPowder);
        }
    }

    public void StoneSunk(string stoneType)
    {
        if (stoneType == "White")
        {
            whiteStonesCount = Mathf.Max(0, whiteStonesCount - 1);
            if (isPlayerOneTurn) ownStonePocketedThisTurn = true;
        }
        else if (stoneType == "Black")
        {
            blackStonesCount = Mathf.Max(0, blackStonesCount - 1);
            if (!isPlayerOneTurn) ownStonePocketedThisTurn = true;
        }
        else if (stoneType == "Queen")
        {
            queenOnBoard = false;
            ownStonePocketedThisTurn = true;
            ShowBanner("تم إدخال حجر الملكة!", 2.2f);
        }

        UpdateUI();
        CheckWinCondition();
    }

    public void OnStrikerPocketed()
    {
        strikerPocketedThisTurn = true;
        ShowBanner("خطأ! سقط المضرب في الحفرة", 2.2f);
    }

    public void ResetMatch()
    {
        shotInProgress = false;
        restTimer = 0f;
        whiteStonesCount = 9;
        blackStonesCount = 9;
        queenOnBoard = true;
        isPlayerOneTurn = true;
        ownStonePocketedThisTurn = false;
        strikerPocketedThisTurn = false;

        if (allPockets != null)
        {
            for (int i = 0; i < allPockets.Length; i++)
            {
                if (allPockets[i] != null) allPockets[i].CancelAllSinks();
            }
        }

        if (allPieces == null || allPieces.Length == 0)
        {
            allPieces = FindObjectsByType<StonePhysics>(FindObjectsInactive.Include);
        }

        if (allPieces != null)
        {
            for (int i = 0; i < allPieces.Length; i++)
            {
                if (allPieces[i] != null && allPieces[i].stoneType != "Striker")
                {
                    allPieces[i].ResetToInitial();
                }
            }
        }

        if (strikerController != null)
        {
            strikerController.ResetStriker(true);
        }

        Physics.SyncTransforms();
        ApplyPowderSettings();
        UpdateUI();
        ShowBanner("بدأت مباراة جديدة", 1.8f);
    }

    private void UpdateUI()
    {
        if (turnText != null)
        {
            string msg = isPlayerOneTurn ? "الدور: اللاعب الأبيض" : "الدور: اللاعب الأسود";
            turnText.text = ArabicShaper.Fix(msg);
        }
        if (whiteCountText != null)
        {
            whiteCountText.text = ArabicShaper.Fix("الأبيض: " + whiteStonesCount);
        }
        if (blackCountText != null)
        {
            blackCountText.text = ArabicShaper.Fix("الأسود: " + blackStonesCount);
        }
        if (powderText != null)
        {
            powderText.text = ArabicShaper.Fix("البودرة: " + GetArabicPowderName(currentPowder));
        }
    }

    private void CheckWinCondition()
    {
        if (whiteStonesCount == 0)
        {
            if (turnText != null) turnText.text = ArabicShaper.Fix("فاز اللاعب الأبيض!");
            ShowBanner("مبروك! فاز اللاعب الأبيض", 5.0f);
        }
        else if (blackStonesCount == 0)
        {
            if (turnText != null) turnText.text = ArabicShaper.Fix("فاز اللاعب الأسود!");
            ShowBanner("مبروك! فاز اللاعب الأسود", 5.0f);
        }
    }

    public void ShowBanner(string message, float duration)
    {
        if (statusBannerText == null) return;
        if (bannerCoroutine != null) StopCoroutine(bannerCoroutine);
        bannerCoroutine = StartCoroutine(ShowBannerRoutine(ArabicShaper.Fix(message), duration));
    }

    private IEnumerator ShowBannerRoutine(string shapedMessage, float duration)
    {
        if (statusBannerContainer != null) statusBannerContainer.SetActive(true);
        statusBannerText.text = shapedMessage;
        statusBannerText.gameObject.SetActive(true);
        yield return new WaitForSeconds(duration);
        statusBannerText.gameObject.SetActive(false);
        if (statusBannerContainer != null) statusBannerContainer.SetActive(false);
    }

    // --- Warm, Realistic, Ear-Friendly Wooden Carrom Acoustic Synthesis ---
    private void SetupProceduralAudio()
    {
        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 0f;

        stoneClackClip = CreateWoodTapClip("StoneClack", 0.048f, 360f, 740f, 180f, 92f);
        wallBounceClip = CreateWoodTapClip("WallBounce", 0.068f, 155f, 295f, 95f, 65f);
        pocketSwishClip = CreateSwishClip("PocketSwish", 0.17f);
    }

    private static AudioClip CreateWoodTapClip(string name, float duration, float freqA, float freqB, float bodyFreq, float decay)
    {
        int sampleRate = 44100;
        int samples = Mathf.CeilToInt(sampleRate * duration);
        float[] data = new float[samples];
        float attackTime = 0.0018f;
        float noiseSmooth = 0f;

        for (int i = 0; i < samples; i++)
        {
            float t = (float)i / sampleRate;
            float attack = Mathf.Clamp01(t / attackTime);
            float env = attack * Mathf.Exp(-t * decay);
            float thudEnv = attack * Mathf.Exp(-t * decay * 1.9f);

            float rawNoise = Random.value * 2f - 1f;
            noiseSmooth = Mathf.Lerp(noiseSmooth, rawNoise, 0.18f);

            float tone = Mathf.Sin(2f * Mathf.PI * freqA * t) * 0.48f
                       + Mathf.Sin(2f * Mathf.PI * freqB * t) * 0.16f
                       + Mathf.Sin(2f * Mathf.PI * bodyFreq * t) * 0.24f * thudEnv
                       + noiseSmooth * 0.14f * thudEnv;
            data[i] = Mathf.Clamp(tone * env, -0.95f, 0.95f);
        }
        AudioClip clip = AudioClip.Create(name, samples, 1, sampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }

    private static AudioClip CreateSwishClip(string name, float duration)
    {
        int sampleRate = 44100;
        int samples = Mathf.CeilToInt(sampleRate * duration);
        float[] data = new float[samples];
        float prev = 0f;
        for (int i = 0; i < samples; i++)
        {
            float t = (float)i / sampleRate;
            float env = Mathf.Sin(Mathf.PI * (t / duration)) * Mathf.Exp(-t * 7f);
            float noise = (Random.value * 2f - 1f);
            prev = Mathf.Lerp(prev, noise, 0.12f);
            float softThump = Mathf.Sin(2f * Mathf.PI * 130f * t) * 0.22f * Mathf.Exp(-t * 35f);
            data[i] = Mathf.Clamp(prev * env * 0.55f + softThump, -0.9f, 0.9f);
        }
        AudioClip clip = AudioClip.Create(name, samples, 1, sampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }

    public void PlayStoneHitSound(float impactSpeed)
    {
        if (audioSource == null || stoneClackClip == null) return;
        float vol = Mathf.Clamp(impactSpeed / 15f, 0.08f, 1f) * 0.58f;
        audioSource.pitch = Random.Range(0.95f, 1.05f);
        audioSource.PlayOneShot(stoneClackClip, vol);
    }

    public void PlayWallHitSound(float impactSpeed)
    {
        if (audioSource == null || wallBounceClip == null) return;
        float vol = Mathf.Clamp(impactSpeed / 15f, 0.08f, 1f) * 0.52f;
        audioSource.pitch = Random.Range(0.94f, 1.04f);
        audioSource.PlayOneShot(wallBounceClip, vol);
    }

    public void PlayPocketSound(float impactSpeed)
    {
        if (audioSource == null || pocketSwishClip == null) return;
        float vol = Mathf.Clamp(0.35f + impactSpeed * 0.035f, 0.35f, 0.65f);
        audioSource.pitch = Random.Range(0.96f, 1.04f);
        audioSource.PlayOneShot(pocketSwishClip, vol);
    }
}
