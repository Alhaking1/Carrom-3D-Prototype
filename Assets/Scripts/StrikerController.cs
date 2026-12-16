using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(StonePhysics))]
public class StrikerController : MonoBehaviour
{
    [Header("Movement Bounds")]
    public float minX = -2.32f;
    public float maxX = 2.32f;
    public float playerOneBaselineZ = -3.56f;
    public float playerTwoBaselineZ = 3.56f;

    [Header("Shot Parameters")]
    public float maxPullBackDistance = 2.5f;
    public float minPowerToShoot = 0.20f;
    public float maxLaunchSpeed = 22.0f;

    [Header("References")]
    public AimLine aimLine;
    public Slider bottomSlider; // Player 1 (White)
    public Slider topSlider;    // Player 2 (Black)

    private Rigidbody rb;
    private StonePhysics stonePhysics;
    private Renderer visualRenderer;
    private Color defaultStrikerColor = Color.white;
    private Color blockedStrikerColor = new Color(0.95f, 0.30f, 0.30f);

    private bool isReadyToAim = true;
    private bool isDragging = false;
    private bool isPlacementBlocked = false;
    private bool isPlayerOneActive = true;
    private Vector3 currentAimVector = Vector3.zero;
    private float currentPower01 = 0f;
    private float currentBaselineZ;

    private readonly Plane boardPlane = new Plane(Vector3.up, Vector3.zero);

    public bool IsReadyToAim => isReadyToAim;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        stonePhysics = GetComponent<StonePhysics>();
        Transform v = transform.Find("Visual");
        visualRenderer = v != null ? v.GetComponent<Renderer>() : GetComponentInChildren<Renderer>();
        currentBaselineZ = playerOneBaselineZ;
    }

    private void Start()
    {
        ConfigureSlider(bottomSlider, true);
        ConfigureSlider(topSlider, false);
        ResetStriker(true);
    }

    private void ConfigureSlider(Slider s, bool isBottom)
    {
        if (s == null) return;
        s.minValue = minX;
        s.maxValue = maxX;
        s.value = 0f;
        if (isBottom)
            s.onValueChanged.AddListener(OnBottomSliderChanged);
        else
            s.onValueChanged.AddListener(OnTopSliderChanged);
    }

    private void Update()
    {
        if (!isReadyToAim) return;

        UpdatePlacementValidity();
        HandleKeyboardSlide();
        HandlePointerAiming();
    }

    private void HandleKeyboardSlide()
    {
        if (isDragging) return;
        float h = Input.GetAxis("Horizontal");
        if (Mathf.Abs(h) > 0.01f)
        {
            float nextX = Mathf.Clamp(transform.position.x + h * Time.deltaTime * 6.5f, minX, maxX);
            SetStrikerX(nextX);
            SyncSliders(nextX);
        }
    }

    public void OnBottomSliderChanged(float xValue)
    {
        if (!isReadyToAim || isDragging || !isPlayerOneActive) return;
        SetStrikerX(Mathf.Clamp(xValue, minX, maxX));
    }

    public void OnTopSliderChanged(float xValue)
    {
        if (!isReadyToAim || isDragging || isPlayerOneActive) return;
        SetStrikerX(Mathf.Clamp(xValue, minX, maxX));
    }

    private void SyncSliders(float x)
    {
        if (bottomSlider != null) bottomSlider.SetValueWithoutNotify(x);
        if (topSlider != null) topSlider.SetValueWithoutNotify(x);
    }

    private void SetSliderStates(bool aimingEnabled)
    {
        if (bottomSlider != null)
        {
            bool active = aimingEnabled && isPlayerOneActive;
            bottomSlider.interactable = active;
            SetSliderVisualAlpha(bottomSlider, isPlayerOneActive ? 1.0f : 0.35f);
        }
        if (topSlider != null)
        {
            bool active = aimingEnabled && !isPlayerOneActive;
            topSlider.interactable = active;
            SetSliderVisualAlpha(topSlider, !isPlayerOneActive ? 1.0f : 0.35f);
        }
    }

    private static void SetSliderVisualAlpha(Slider s, float alpha)
    {
        CanvasGroup cg = s.GetComponent<CanvasGroup>();
        if (cg == null) cg = s.gameObject.AddComponent<CanvasGroup>();
        cg.alpha = alpha;
    }

    private void SetStrikerX(float x)
    {
        transform.position = new Vector3(x, 0.08f, currentBaselineZ);
        UpdatePlacementValidity();
    }

    private void UpdatePlacementValidity()
    {
        float checkRadius = stonePhysics != null ? stonePhysics.Radius * 0.96f : 0.40f;
        Collider[] overlaps = Physics.OverlapSphere(transform.position, checkRadius, ~0, QueryTriggerInteraction.Ignore);
        bool blocked = false;

        for (int i = 0; i < overlaps.Length; i++)
        {
            if (overlaps[i].transform == transform) continue;
            if (overlaps[i].GetComponent<StonePhysics>() != null)
            {
                blocked = true;
                break;
            }
        }

        if (blocked != isPlacementBlocked)
        {
            isPlacementBlocked = blocked;
            if (visualRenderer != null)
            {
                Color c = isPlacementBlocked ? blockedStrikerColor : defaultStrikerColor;
                if (visualRenderer.material.HasProperty("_BaseColor"))
                    visualRenderer.material.SetColor("_BaseColor", c);
                if (visualRenderer.material.HasProperty("_Color"))
                    visualRenderer.material.SetColor("_Color", c);
            }
        }
    }

    private void HandlePointerAiming()
    {
        bool pointerDown = false;
        bool pointerHeld = false;
        bool pointerUp = false;
        Vector2 screenPos = Vector2.zero;
        int pointerId = -1;

        if (Input.touchCount > 0)
        {
            Touch touch = Input.GetTouch(0);
            screenPos = touch.position;
            pointerId = touch.fingerId;
            pointerDown = touch.phase == TouchPhase.Began;
            pointerHeld = touch.phase == TouchPhase.Moved || touch.phase == TouchPhase.Stationary;
            pointerUp = touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled;
        }
        else
        {
            screenPos = Input.mousePosition;
            pointerDown = Input.GetMouseButtonDown(0);
            pointerHeld = Input.GetMouseButton(0);
            pointerUp = Input.GetMouseButtonUp(0);
        }

        if (pointerDown)
        {
            if (IsPointerOverUI(pointerId)) return;
            if (isPlacementBlocked) return;

            if (TryGetBoardPoint(screenPos, out Vector3 worldPoint))
            {
                float dist = Vector3.Distance(
                    new Vector3(transform.position.x, 0f, transform.position.z),
                    new Vector3(worldPoint.x, 0f, worldPoint.z)
                );

                if (dist <= 1.85f)
                {
                    isDragging = true;
                    currentPower01 = 0f;
                    currentAimVector = Vector3.zero;
                }
            }
        }
        else if (pointerHeld && isDragging)
        {
            if (TryGetBoardPoint(screenPos, out Vector3 worldPoint))
            {
                Vector3 pullVector = new Vector3(transform.position.x - worldPoint.x, 0f, transform.position.z - worldPoint.z);
                float pullDist = pullVector.magnitude;

                if (pullDist >= minPowerToShoot)
                {
                    float clampedDist = Mathf.Min(pullDist, maxPullBackDistance);
                    currentPower01 = Mathf.InverseLerp(minPowerToShoot, maxPullBackDistance, clampedDist);
                    currentAimVector = pullVector.normalized;

                    if (aimLine != null)
                    {
                        aimLine.ShowAim(transform.position, currentAimVector, currentPower01);
                    }
                }
                else
                {
                    currentPower01 = 0f;
                    currentAimVector = Vector3.zero;
                    if (aimLine != null) aimLine.HideAim();
                }
            }
        }
        else if (pointerUp && isDragging)
        {
            isDragging = false;
            if (aimLine != null) aimLine.HideAim();

            if (currentPower01 > 0.01f && currentAimVector.sqrMagnitude > 0.01f && !isPlacementBlocked)
            {
                float curvedPower = Mathf.Lerp(0.18f, 1.0f, currentPower01 * currentPower01 * 0.65f + currentPower01 * 0.35f);
                Shoot(currentAimVector * (curvedPower * maxLaunchSpeed));
            }
        }
    }

    private bool TryGetBoardPoint(Vector2 screenPos, out Vector3 worldPoint)
    {
        Camera cam = Camera.main;
        if (cam == null)
        {
            worldPoint = Vector3.zero;
            return false;
        }
        Ray ray = cam.ScreenPointToRay(screenPos);
        if (boardPlane.Raycast(ray, out float enter))
        {
            worldPoint = ray.GetPoint(enter);
            return true;
        }
        worldPoint = Vector3.zero;
        return false;
    }

    private bool IsPointerOverUI(int fingerId)
    {
        if (EventSystem.current == null) return false;
        if (fingerId >= 0)
            return EventSystem.current.IsPointerOverGameObject(fingerId);
        return EventSystem.current.IsPointerOverGameObject();
    }

    private void Shoot(Vector3 launchVelocity)
    {
        isReadyToAim = false;
        stonePhysics.isPocketed = false;

        rb.isKinematic = false;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        rb.linearVelocity = new Vector3(launchVelocity.x, 0f, launchVelocity.z);
        rb.angularVelocity = Vector3.zero;

        SetSliderStates(false);

        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnShotFired();
        }
    }

    public void ResetStriker(bool forPlayerOne)
    {
        if (stonePhysics != null) stonePhysics.isPocketed = false;
        gameObject.SetActive(true);
        transform.localScale = Vector3.one;
        transform.rotation = Quaternion.identity;

        isPlayerOneActive = forPlayerOne;
        currentBaselineZ = forPlayerOne ? playerOneBaselineZ : playerTwoBaselineZ;
        isReadyToAim = true;
        isDragging = false;
        currentPower01 = 0f;
        currentAimVector = Vector3.zero;

        if (aimLine != null) aimLine.HideAim();

        rb.isKinematic = true;
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        rb.collisionDetectionMode = CollisionDetectionMode.Discrete;

        float startX = FindOpenBaselineX(0f);
        Vector3 resetPos = new Vector3(startX, 0.08f, currentBaselineZ);
        transform.position = resetPos;
        rb.position = resetPos;
        Physics.SyncTransforms();

        SyncSliders(startX);
        SetSliderStates(true);
        UpdatePlacementValidity();
    }

    private float FindOpenBaselineX(float preferredX)
    {
        float checkRadius = stonePhysics != null ? stonePhysics.Radius * 1.05f : 0.42f;
        float[] offsets = { 0f, 0.5f, -0.5f, 1.0f, -1.0f, 1.5f, -1.5f, 2.0f, -2.0f, 2.4f, -2.4f };
        for (int i = 0; i < offsets.Length; i++)
        {
            float candidateX = Mathf.Clamp(preferredX + offsets[i], minX, maxX);
            Vector3 testPos = new Vector3(candidateX, 0.08f, currentBaselineZ);
            Collider[] hits = Physics.OverlapSphere(testPos, checkRadius, ~0, QueryTriggerInteraction.Ignore);
            bool overlap = false;
            for (int j = 0; j < hits.Length; j++)
            {
                if (hits[j].transform == transform) continue;
                if (hits[j].GetComponent<StonePhysics>() != null)
                {
                    overlap = true;
                    break;
                }
            }
            if (!overlap) return candidateX;
        }
        return preferredX;
    }
}
