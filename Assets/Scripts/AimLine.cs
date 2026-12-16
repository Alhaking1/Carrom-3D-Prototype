using UnityEngine;

[RequireComponent(typeof(LineRenderer))]
public class AimLine : MonoBehaviour
{
    [Header("Colors")]
    public Color lowPowerColor = new Color(0.0f, 0.92f, 0.85f, 0.95f);
    public Color highPowerColor = new Color(1.0f, 0.84f, 0.25f, 1.0f);

    [Header("Compact Sleek Dimensions")]
    public float minLength = 0.85f;
    public float maxLength = 2.45f; // Short, clean pointer that does NOT reach distant stones
    public float lineHeight = 0.14f;

    private LineRenderer shaftLine;
    private LineRenderer arrowHeadLine;
    private LineRenderer powerRing;

    private void Awake()
    {
        shaftLine = GetComponent<LineRenderer>();
        ConfigureLine(shaftLine, 0.085f, 0.065f, lowPowerColor, lowPowerColor);

        // Crisp V-shaped arrowhead at the tip
        GameObject headObj = new GameObject("AimArrowHead");
        headObj.transform.SetParent(transform, false);
        arrowHeadLine = headObj.AddComponent<LineRenderer>();
        ConfigureLine(arrowHeadLine, 0.065f, 0.065f, lowPowerColor, lowPowerColor);
        arrowHeadLine.positionCount = 3;

        // Compact power ring snugly around the striker
        GameObject ringObj = new GameObject("AimPowerRing");
        ringObj.transform.SetParent(transform, false);
        powerRing = ringObj.AddComponent<LineRenderer>();
        ConfigureLine(powerRing, 0.055f, 0.055f, lowPowerColor, lowPowerColor);
        powerRing.loop = true;
        powerRing.positionCount = 36;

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
        lr.numCornerVertices = 4;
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

    public void ShowAim(Vector3 startPos, Vector3 aimDir, float power01)
    {
        if (aimDir.sqrMagnitude < 0.0001f)
        {
            HideAim();
            return;
        }

        Vector3 dir = new Vector3(aimDir.x, 0f, aimDir.z).normalized;
        Vector3 perp = new Vector3(-dir.z, 0f, dir.x);
        float len = Mathf.Lerp(minLength, maxLength, power01);

        Color activeColor = Color.Lerp(lowPowerColor, highPowerColor, power01);

        // Compact power ring hugging the striker (radius 0.46 -> 0.68)
        Vector3 center = new Vector3(startPos.x, lineHeight, startPos.z);
        DrawCircle(powerRing, center, Mathf.Lerp(0.47f, 0.68f, power01), activeColor);

        // Short sleek shaft starting just outside the striker rim
        Vector3 shaftStart = center + dir * 0.42f;
        Vector3 tip = center + dir * (0.42f + len);

        shaftLine.enabled = true;
        shaftLine.startColor = activeColor;
        shaftLine.endColor = activeColor;
        shaftLine.startWidth = Mathf.Lerp(0.06f, 0.10f, power01);
        shaftLine.endWidth = Mathf.Lerp(0.045f, 0.075f, power01);
        shaftLine.SetPosition(0, shaftStart);
        shaftLine.SetPosition(1, tip);

        // Crisp arrowhead
        float headSize = Mathf.Lerp(0.18f, 0.28f, power01);
        Vector3 leftWing = tip - dir * headSize + perp * (headSize * 0.72f);
        Vector3 rightWing = tip - dir * headSize - perp * (headSize * 0.72f);

        arrowHeadLine.enabled = true;
        arrowHeadLine.startColor = activeColor;
        arrowHeadLine.endColor = activeColor;
        arrowHeadLine.startWidth = shaftLine.endWidth;
        arrowHeadLine.endWidth = shaftLine.endWidth;
        arrowHeadLine.SetPosition(0, leftWing);
        arrowHeadLine.SetPosition(1, tip);
        arrowHeadLine.SetPosition(2, rightWing);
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
        if (shaftLine != null) shaftLine.enabled = false;
        if (arrowHeadLine != null) arrowHeadLine.enabled = false;
        if (powerRing != null) powerRing.enabled = false;
    }
}
