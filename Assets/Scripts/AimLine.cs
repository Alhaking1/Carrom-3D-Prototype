using UnityEngine;

[RequireComponent(typeof(LineRenderer))]
public class AimLine : MonoBehaviour
{
    [Header("Colors")]
    public Color lowPowerColor = new Color(0.0f, 0.85f, 0.78f, 0.95f);   // Soft Teal/Cyan
    public Color highPowerColor = new Color(0.15f, 1.0f, 0.92f, 1.0f);   // Bright Glowing Cyan
    public Color deflectionColor = new Color(0.83f, 0.68f, 0.21f, 0.75f); // Luxury Gold hint

    [Header("Dimensions")]
    public float maxLength = 7.5f;
    public float strikerCastRadius = 0.41f;
    public float lineHeight = 0.14f;

    private LineRenderer mainLine;
    private LineRenderer deflectionLine;
    private LineRenderer powerRing;
    private LineRenderer ghostCircle;

    private void Awake()
    {
        mainLine = GetComponent<LineRenderer>();
        ConfigureLine(mainLine, 0.09f, 0.03f, lowPowerColor, new Color(0f, 0.85f, 0.8f, 0.25f));

        // Secondary prediction line (wall bounce or stone impact direction)
        GameObject deflObj = new GameObject("AimDeflectionLine");
        deflObj.transform.SetParent(transform, false);
        deflectionLine = deflObj.AddComponent<LineRenderer>();
        ConfigureLine(deflectionLine, 0.055f, 0.015f, deflectionColor, new Color(0.83f, 0.68f, 0.21f, 0.1f));

        // Ghost impact circle at target contact point
        GameObject ghostObj = new GameObject("AimGhostCircle");
        ghostObj.transform.SetParent(transform, false);
        ghostCircle = ghostObj.AddComponent<LineRenderer>();
        ConfigureCircleLine(ghostCircle, 28, 0.045f, new Color(0f, 0.95f, 0.88f, 0.85f));

        // Power ring around striker
        GameObject ringObj = new GameObject("AimPowerRing");
        ringObj.transform.SetParent(transform, false);
        powerRing = ringObj.AddComponent<LineRenderer>();
        ConfigureCircleLine(powerRing, 36, 0.055f, lowPowerColor);

        HideAim();
    }

    private void ConfigureLine(LineRenderer lr, float startW, float endW, Color startC, Color endC)
    {
        lr.useWorldSpace = true;
        lr.positionCount = 2;
        lr.startWidth = startW;
        lr.endWidth = endW;
        lr.startColor = startC;
        lr.endColor = endC;
        lr.numCapVertices = 4;
        lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        lr.receiveShadows = false;

        Shader s = Shader.Find("Sprites/Default");
        if (s == null) s = Shader.Find("Unlit/Color");
        if (s != null)
        {
            Material m = new Material(s);
            m.color = Color.white;
            lr.material = m;
        }
        lr.enabled = false;
    }

    private void ConfigureCircleLine(LineRenderer lr, int segments, float width, Color color)
    {
        ConfigureLine(lr, width, width, color, color);
        lr.loop = true;
        lr.positionCount = segments;
    }

    public void ShowAim(Vector3 startPos, Vector3 aimDir, float power01)
    {
        if (aimDir.sqrMagnitude < 0.0001f)
        {
            HideAim();
            return;
        }

        Vector3 dir = new Vector3(aimDir.x, 0f, aimDir.z).normalized;
        float desiredLen = Mathf.Lerp(1.1f, maxLength, power01);

        Color activeColor = Color.Lerp(lowPowerColor, highPowerColor, power01);
        mainLine.startColor = activeColor;
        mainLine.endColor = new Color(activeColor.r, activeColor.g, activeColor.b, 0.25f);
        mainLine.startWidth = Mathf.Lerp(0.065f, 0.115f, power01);
        mainLine.endWidth = 0.025f;

        Vector3 origin = new Vector3(startPos.x, lineHeight, startPos.z);
        mainLine.enabled = true;
        mainLine.SetPosition(0, origin);

        // Draw dynamic power ring around the striker
        DrawCircle(powerRing, origin, Mathf.Lerp(0.55f, 1.35f, power01), activeColor);

        // Accurate SphereCast matching striker radius (ignoring trigger colliders like pockets)
        Vector3 castOrigin = new Vector3(startPos.x, 0.08f, startPos.z);
        RaycastHit[] hits = Physics.SphereCastAll(castOrigin, strikerCastRadius * 0.94f, dir, desiredLen, ~0, QueryTriggerInteraction.Ignore);

        bool foundHit = false;
        RaycastHit closestHit = default;
        float closestDist = float.MaxValue;

        for (int i = 0; i < hits.Length; i++)
        {
            if (hits[i].transform == transform) continue;
            if (hits[i].collider.name == "CarromTable") continue;
            if (hits[i].distance < closestDist && hits[i].distance > 0.01f)
            {
                closestDist = hits[i].distance;
                closestHit = hits[i];
                foundHit = true;
            }
        }

        if (foundHit)
        {
            Vector3 ghostCenter = castOrigin + dir * closestHit.distance;
            ghostCenter.y = lineHeight;
            mainLine.SetPosition(1, ghostCenter);

            DrawCircle(ghostCircle, ghostCenter, strikerCastRadius * 0.92f, activeColor);

            // Show predicted deflection: target stone direction OR wall reflection
            StonePhysics hitStone = closestHit.collider.GetComponent<StonePhysics>();
            Vector3 predStart = ghostCenter;
            Vector3 predDir;
            float predLen = Mathf.Lerp(0.8f, 2.2f, power01);

            if (hitStone != null)
            {
                predStart = new Vector3(hitStone.transform.position.x, lineHeight, hitStone.transform.position.z);
                predDir = (hitStone.transform.position - (castOrigin + dir * closestHit.distance));
                predDir.y = 0f;
                predDir = predDir.sqrMagnitude > 0.0001f ? predDir.normalized : dir;
            }
            else
            {
                Vector3 normal = new Vector3(closestHit.normal.x, 0f, closestHit.normal.z).normalized;
                predDir = Vector3.Reflect(dir, normal).normalized;
            }

            deflectionLine.enabled = true;
            deflectionLine.SetPosition(0, predStart);
            deflectionLine.SetPosition(1, predStart + predDir * predLen);
        }
        else
        {
            Vector3 endPos = origin + dir * desiredLen;
            mainLine.SetPosition(1, endPos);
            ghostCircle.enabled = false;
            deflectionLine.enabled = false;
        }
    }

    private void DrawCircle(LineRenderer lr, Vector3 center, float radius, Color color)
    {
        if (lr == null) return;
        lr.enabled = true;
        lr.startColor = color;
        lr.endColor = color;
        int count = lr.positionCount;
        for (int i = 0; i < count; i++)
        {
            float angle = (float)i / count * Mathf.PI * 2f;
            lr.SetPosition(i, new Vector3(
                center.x + Mathf.Cos(angle) * radius,
                center.y,
                center.z + Mathf.Sin(angle) * radius
            ));
        }
    }

    public void HideAim()
    {
        if (mainLine != null) mainLine.enabled = false;
        if (deflectionLine != null) deflectionLine.enabled = false;
        if (ghostCircle != null) ghostCircle.enabled = false;
        if (powerRing != null) powerRing.enabled = false;
    }
}
