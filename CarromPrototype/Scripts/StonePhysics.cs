using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(SphereCollider))]
public class StonePhysics : MonoBehaviour
{
    public string stoneType = "White"; // White, Black, Queen, Striker
    private Rigidbody rb;
    private SphereCollider sphereCollider;

    [Header("Friction Materials")]
    public PhysicMaterial noneMaterial;
    public PhysicMaterial lightMaterial;
    public PhysicMaterial fullMaterial;

    private void Start()
    {
        rb = GetComponent<Rigidbody>();
        sphereCollider = GetComponent<SphereCollider>();

        // Ensure continuous collision detection for accurate fast movement
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        rb.interpolation = RigidbodyInterpolation.Interpolate;

        UpdateFriction();
    }

    public void UpdateFriction()
    {
        if (GameManager.Instance == null) return;

        GameManager.PowderLevel powder = GameManager.Instance.currentPowder;
        if (powder == GameManager.PowderLevel.None && noneMaterial != null)
            sphereCollider.material = noneMaterial;
        else if (powder == GameManager.PowderLevel.Light && lightMaterial != null)
            sphereCollider.material = lightMaterial;
        else if (powder == GameManager.PowderLevel.Full && fullMaterial != null)
            sphereCollider.material = fullMaterial;
    }

    private void OnCollisionEnter(Collision collision)
    {
        // Play subtle sound or particle impact if needed
    }
}
