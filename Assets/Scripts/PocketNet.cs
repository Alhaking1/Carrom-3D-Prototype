using UnityEngine;
using System.Collections;

[RequireComponent(typeof(SphereCollider))]
public class PocketNet : MonoBehaviour
{
    [Header("Cotton Net Mesh")]
    public MeshFilter netMeshFilter;
    public Transform netVisual;

    [Header("Spring Deformation")]
    public float maxStretchDepth = 0.50f;
    public float springStiffness = 190f;
    public float springDamping = 9.5f;

    [Header("Pocket Capture")]
    public float captureRadius = 0.62f;

    private Mesh runtimeMesh;
    private Vector3[] baseVertices;
    private Vector3[] workingVertices;
    private float[] vertexWeights;

    private float springDisp = 0f;
    private float springVel = 0f;
    private Vector3 swayOffset = Vector3.zero;
    private Vector3 swayVel = Vector3.zero;
    private bool isDeforming = false;
    private int activeSinks = 0;

    public bool IsAnimatingSink => activeSinks > 0;

    private void Awake()
    {
        SetupRuntimeNetMesh();
    }

    private void SetupRuntimeNetMesh()
    {
        if (netMeshFilter == null && netVisual != null)
        {
            netMeshFilter = netVisual.GetComponent<MeshFilter>();
        }

        if (netMeshFilter == null) return;

        runtimeMesh = CreateCottonBasketMesh(0.54f, 0.46f, 24, 7);
        netMeshFilter.sharedMesh = runtimeMesh;

        baseVertices = runtimeMesh.vertices;
        workingVertices = new Vector3[baseVertices.Length];
        vertexWeights = new float[baseVertices.Length];

        for (int i = 0; i < baseVertices.Length; i++)
        {
            float depth01 = Mathf.Clamp01(-baseVertices[i].y / 0.46f);
            vertexWeights[i] = depth01 * depth01;
            workingVertices[i] = baseVertices[i];
        }
    }

    private static Mesh CreateCottonBasketMesh(float topRadius, float depth, int radialSegments, int heightSegments)
    {
        Mesh mesh = new Mesh { name = "CottonPocketNetMesh" };
        int ringVerts = radialSegments + 1;
        int vertCount = (heightSegments + 1) * ringVerts;

        Vector3[] verts = new Vector3[vertCount];
        Vector2[] uvs = new Vector2[vertCount];
        int[] tris = new int[heightSegments * radialSegments * 12];

        for (int y = 0; y <= heightSegments; y++)
        {
            float v = (float)y / heightSegments;
            float r = topRadius * Mathf.Cos(v * Mathf.PI * 0.48f);
            float py = -Mathf.Sin(v * Mathf.PI * 0.5f) * depth;

            for (int x = 0; x <= radialSegments; x++)
            {
                float u = (float)x / radialSegments;
                float angle = u * Mathf.PI * 2f;
                int idx = y * ringVerts + x;

                verts[idx] = new Vector3(Mathf.Cos(angle) * r, py, Mathf.Sin(angle) * r);
                uvs[idx] = new Vector2(u * 4f, v * 2.5f);
            }
        }

        int t = 0;
        for (int y = 0; y < heightSegments; y++)
        {
            for (int x = 0; x < radialSegments; x++)
            {
                int i0 = y * ringVerts + x;
                int i1 = i0 + 1;
                int i2 = i0 + ringVerts;
                int i3 = i2 + 1;

                tris[t++] = i0; tris[t++] = i1; tris[t++] = i2;
                tris[t++] = i1; tris[t++] = i3; tris[t++] = i2;

                tris[t++] = i0; tris[t++] = i2; tris[t++] = i1;
                tris[t++] = i1; tris[t++] = i2; tris[t++] = i3;
            }
        }

        mesh.vertices = verts;
        mesh.uv = uvs;
        mesh.triangles = tris;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    private void Update()
    {
        if (!isDeforming || runtimeMesh == null) return;

        float dt = Mathf.Min(Time.deltaTime, 0.033f);

        float accel = -springStiffness * springDisp - springDamping * springVel;
        springVel += accel * dt;
        springDisp += springVel * dt;

        Vector3 swayAccel = -springStiffness * 0.85f * swayOffset - springDamping * 0.9f * swayVel;
        swayVel += swayAccel * dt;
        swayOffset += swayVel * dt;

        for (int i = 0; i < baseVertices.Length; i++)
        {
            float w = vertexWeights[i];
            Vector3 bv = baseVertices[i];

            float radialBulge = 1f + Mathf.Clamp(springDisp * 0.35f, -0.15f, 0.25f) * Mathf.Sin(w * Mathf.PI);
            workingVertices[i] = new Vector3(
                bv.x * radialBulge + swayOffset.x * w,
                bv.y - springDisp * w,
                bv.z * radialBulge + swayOffset.z * w
            );
        }

        runtimeMesh.vertices = workingVertices;
        runtimeMesh.RecalculateNormals();

        if (Mathf.Abs(springDisp) < 0.001f && Mathf.Abs(springVel) < 0.005f &&
            swayOffset.sqrMagnitude < 0.00001f && swayVel.sqrMagnitude < 0.0001f)
        {
            springDisp = 0f;
            springVel = 0f;
            swayOffset = Vector3.zero;
            swayVel = Vector3.zero;
            runtimeMesh.vertices = baseVertices;
            runtimeMesh.RecalculateNormals();
            isDeforming = false;
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        TryCaptureStone(other);
    }

    private void OnTriggerStay(Collider other)
    {
        TryCaptureStone(other);
    }

    private void TryCaptureStone(Collider other)
    {
        StonePhysics stone = other.GetComponent<StonePhysics>();
        if (stone == null || stone.isPocketed) return;

        Rigidbody rb = stone.Rb;
        if (stone.stoneType == "Striker" && rb != null && rb.isKinematic) return;

        Vector3 delta = other.transform.position - transform.position;
        delta.y = 0f;
        if (delta.magnitude > captureRadius) return;

        Vector3 entryVel = (rb != null && !rb.isKinematic) ? rb.linearVelocity : Vector3.zero;

        stone.isPocketed = true;
        TriggerNetImpact(entryVel);

        if (GameManager.Instance != null)
        {
            GameManager.Instance.PlayPocketSound(entryVel.magnitude);
            if (stone.stoneType == "Striker")
            {
                GameManager.Instance.OnStrikerPocketed();
            }
            else
            {
                GameManager.Instance.StoneSunk(stone.stoneType);
            }
        }

        StartCoroutine(SinkStoneAnimation(stone));
    }

    public void CancelAllSinks()
    {
        StopAllCoroutines();
        activeSinks = 0;
    }

    public void TriggerNetImpact(Vector3 incomingVelocity)
    {
        float speed = incomingVelocity.magnitude;
        float impactStrength = Mathf.Clamp(speed * 0.45f, 1.4f, 6.5f);

        springVel += impactStrength * 2.2f;
        springDisp = Mathf.Clamp(springDisp + impactStrength * 0.04f, 0f, maxStretchDepth);

        Vector3 horizDir = new Vector3(incomingVelocity.x, 0f, incomingVelocity.z);
        if (horizDir.sqrMagnitude > 0.01f)
        {
            swayVel += horizDir.normalized * Mathf.Clamp(speed * 0.35f, 0.5f, 3.0f);
        }

        isDeforming = true;
    }

    private IEnumerator SinkStoneAnimation(StonePhysics stone)
    {
        activeSinks++;
        Rigidbody rb = stone.Rb;
        if (rb != null)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.isKinematic = true;
        }

        Transform tr = stone.transform;
        Vector3 startPos = tr.position;
        Vector3 pocketCenter = new Vector3(transform.position.x, -0.42f, transform.position.z);
        Vector3 startScale = tr.localScale;

        float elapsed = 0f;
        float duration = 0.25f;

        while (elapsed < duration)
        {
            // Abort immediately if the stone/striker was reset mid-animation!
            if (stone == null || !stone.isPocketed)
            {
                activeSinks = Mathf.Max(0, activeSinks - 1);
                yield break;
            }

            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float easeIn = t * t;

            Vector3 pos = Vector3.Lerp(startPos, pocketCenter, t);
            pos.y = Mathf.Lerp(startPos.y, -0.42f, easeIn);
            tr.position = pos;

            tr.localScale = Vector3.Lerp(startScale, startScale * 0.45f, easeIn);
            yield return null;
        }

        if (stone != null && stone.isPocketed)
        {
            tr.gameObject.SetActive(false);
            tr.localScale = Vector3.one;
        }
        activeSinks = Mathf.Max(0, activeSinks - 1);
    }
}
