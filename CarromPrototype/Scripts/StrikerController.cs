using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class StrikerController : MonoBehaviour
{
    [Header("Movement Bounds")]
    public float minX = -3.5f;
    public float maxX = 3.5f;
    public float fixedZ = -4.0f; // Position at the bottom baseline

    [Header("Shot Parameters")]
    public float maxPullBack = 4.0f;
    public float powerMultiplier = 12.0f;
    public float minPowerToShoot = 0.3f;

    [Header("References")]
    public AimLine aimLine;

    private Rigidbody rb;
    private Vector3 initialPosition;
    private bool isDragging = false;
    private Vector3 dragStartScreenPos;
    private Vector3 currentPullBackVector;

    private void Start()
    {
        rb = GetComponent<Rigidbody>();
        rb.isKinematic = true; // Kinematic while positioning/aiming
        initialPosition = new Vector3(0, transform.position.y, fixedZ);
        transform.position = initialPosition;
    }

    private void Update()
    {
        HandleInput();
    }

    private void HandleInput()
    {
        if (!rb.isKinematic) return; // Already shot or moving

        // Mouse or Touch Input
        if (Input.GetMouseButtonDown(0))
        {
            Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
            RaycastHit hit;
            if (Physics.Raycast(ray, out hit))
            {
                // Check if hit the striker or close to it
                if (hit.transform == transform || Vector3.Distance(transform.position, hit.point) < 2.5f)
                {
                    isDragging = true;
                    dragStartScreenPos = Input.mousePosition;
                }
            }
        }
        else if (Input.GetMouseButton(0) && isDragging)
        {
            Vector3 currentScreenPos = Input.mousePosition;
            Vector3 screenDelta = currentScreenPos - dragStartScreenPos;

            // Calculate pull back based on mouse drag direction (inverted for pull back)
            float pullX = -screenDelta.x * 0.015f;
            float pullZ = -screenDelta.y * 0.015f;

            // Clamp pull Z backwards (negative Z direction)
            pullZ = Mathf.Clamp(pullZ, -maxPullBack, 0f);
            float targetX = Mathf.Clamp(initialPosition.x + pullX, minX, maxX);

            currentPullBackVector = new Vector3(targetX - transform.position.x, 0, pullZ);

            // Update Aim Line
            if (aimLine != null)
            {
                aimLine.ShowAim(transform.position, -new Vector3(pullX, 0, pullZ));
            }
        }
        else if (Input.GetMouseButtonUp(0) && isDragging)
        {
            isDragging = false;

            if (aimLine != null)
            {
                aimLine.HideAim();
            }

            // Shoot if pull back is significant
            float pullMagnitude = currentPullBackVector.magnitude;
            if (pullMagnitude >= minPowerToShoot)
            {
                Shoot(-new Vector3(currentPullBackVector.x, 0, currentPullBackVector.z) * powerMultiplier);
            }
        }
        else if (!isDragging && rb.isKinematic)
        {
            // Allow horizontal positioning along baseline when not dragging using A/D or Arrow keys
            float horizontalInput = Input.GetAxis("Horizontal");
            if (Mathf.Abs(horizontalInput) > 0.01f)
            {
                float newX = transform.position.x + horizontalInput * Time.deltaTime * 6f;
                newX = Mathf.Clamp(newX, minX, maxX);
                transform.position = new Vector3(newX, transform.position.y, fixedZ);
                initialPosition = transform.position;
            }
        }
    }

    private void Shoot(Vector3 force)
    {
        rb.isKinematic = false;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        rb.AddForce(force, ForceMode.Impulse);
    }

    public void ResetStriker()
    {
        rb.isKinematic = true;
        rb.velocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        transform.position = new Vector3(0, transform.position.y, fixedZ);
        initialPosition = transform.position;
        rb.collisionDetectionMode = CollisionDetectionMode.Discrete;
    }
}
