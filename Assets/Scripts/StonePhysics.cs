using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(SphereCollider))]
public class StonePhysics : MonoBehaviour
{
    public string stoneType = "White"; // White, Black, Queen, Striker

    [Header("Friction Materials")]
    public PhysicsMaterial noneMaterial;
    public PhysicsMaterial lightMaterial;
    public PhysicsMaterial fullMaterial;

    [Header("Powder Sliding Tuning")]
    [Tooltip("Coulomb kinetic deceleration (units/s^2) per powder level")]
    public float noneKineticDecel = 2.65f;
    public float lightKineticDecel = 1.45f;
    public float fullKineticDecel = 0.65f;

    public float noneLinearDamping = 0.72f;
    public float lightLinearDamping = 0.42f;
    public float fullLinearDamping = 0.18f;

    public float stopSpeedThreshold = 0.08f;

    [HideInInspector] public bool isPocketed = false;
    [HideInInspector] public Vector3 initialSpawnPos;

    private Rigidbody rb;
    private SphereCollider sphereCollider;
    private float currentKineticDecel = 1.85f;
    private float powderTrailTimer = 0f;
    private float lastSoundTime = -1f;

    public Rigidbody Rb => rb;
    public float Radius => sphereCollider != null ? sphereCollider.radius : 0.33f;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        sphereCollider = GetComponent<SphereCollider>();
        initialSpawnPos = transform.position;
        ConfigureRigidbody();
    }

    private void Start()
    {
        UpdateFriction();
    }

    public void ConfigureRigidbody()
    {
        if (rb == null) rb = GetComponent<Rigidbody>();
        rb.useGravity = false;
        rb.constraints = RigidbodyConstraints.FreezePositionY
                       | RigidbodyConstraints.FreezeRotationX
                       | RigidbodyConstraints.FreezeRotationZ;
        rb.angularDamping = 2.5f;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        if (!rb.isKinematic)
        {
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        }
    }

    public void UpdateFriction()
    {
        if (sphereCollider == null) sphereCollider = GetComponent<SphereCollider>();
        if (rb == null) rb = GetComponent<Rigidbody>();

        GameManager.PowderLevel powder = GameManager.Instance != null
            ? GameManager.Instance.currentPowder
            : GameManager.PowderLevel.Light;

        switch (powder)
        {
            case GameManager.PowderLevel.None:
                if (noneMaterial != null) sphereCollider.material = noneMaterial;
                rb.linearDamping = noneLinearDamping;
                currentKineticDecel = noneKineticDecel;
                break;

            case GameManager.PowderLevel.Light:
                if (lightMaterial != null) sphereCollider.material = lightMaterial;
                rb.linearDamping = lightLinearDamping;
                currentKineticDecel = lightKineticDecel;
                break;

            case GameManager.PowderLevel.Full:
                if (fullMaterial != null) sphereCollider.material = fullMaterial;
                rb.linearDamping = fullLinearDamping;
                currentKineticDecel = fullKineticDecel;
                break;
        }
    }

    private void FixedUpdate()
    {
        if (isPocketed || rb == null || rb.isKinematic) return;

        // Keep strictly planar on the board surface
        Vector3 vel = rb.linearVelocity;
        vel.y = 0f;
        float speed = vel.magnitude;

        if (speed <= stopSpeedThreshold)
        {
            if (speed > 0f)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }
            return;
        }

        // Apply authentic Coulomb kinetic sliding friction
        float drop = currentKineticDecel * Time.fixedDeltaTime;
        float newSpeed = Mathf.Max(0f, speed - drop);
        rb.linearVelocity = vel * (newSpeed / speed);

        // Emit dynamic powder wake trails proportional to speed & powder level
        if (speed > 0.35f && GameManager.Instance != null && GameManager.Instance.powderSystem != null)
        {
            powderTrailTimer += Time.fixedDeltaTime * Mathf.Clamp(speed, 1f, 12f);
            if (powderTrailTimer >= 0.22f)
            {
                powderTrailTimer = 0f;
                GameManager.Instance.powderSystem.EmitStoneWake(transform.position, vel, Radius);
            }
        }
    }

    public bool IsMoving()
    {
        if (isPocketed || !gameObject.activeInHierarchy || rb == null || rb.isKinematic)
            return false;
        return rb.linearVelocity.sqrMagnitude > (stopSpeedThreshold * stopSpeedThreshold);
    }

    public void ResetToInitial()
    {
        StopAllCoroutines();
        isPocketed = false;
        gameObject.SetActive(true);
        transform.localScale = Vector3.one;
        transform.rotation = Quaternion.identity;

        if (rb == null) rb = GetComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        transform.position = initialSpawnPos;
        rb.position = initialSpawnPos;
        Physics.SyncTransforms();

        rb.isKinematic = false;
        ConfigureRigidbody();
        UpdateFriction();
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (isPocketed || GameManager.Instance == null) return;
        if (Time.time - lastSoundTime < 0.03f) return;

        float impactSpeed = collision.relativeVelocity.magnitude;
        if (impactSpeed < 0.35f) return;

        lastSoundTime = Time.time;

        bool hitStone = collision.gameObject.GetComponent<StonePhysics>() != null;
        if (hitStone)
        {
            // Only let one of the two colliding stones trigger the clack sound
            if (string.CompareOrdinal(name, collision.gameObject.name) < 0)
            {
                GameManager.Instance.PlayStoneHitSound(impactSpeed);
            }
        }
        else
        {
            GameManager.Instance.PlayWallHitSound(impactSpeed);
        }

        // Subtle powder puff on hard impacts
        if (impactSpeed > 2.2f && GameManager.Instance.powderSystem != null)
        {
            Vector3 hitPoint = collision.contactCount > 0 ? collision.GetContact(0).point : transform.position;
            GameManager.Instance.powderSystem.EmitImpactPuff(hitPoint, impactSpeed);
        }
    }
}
