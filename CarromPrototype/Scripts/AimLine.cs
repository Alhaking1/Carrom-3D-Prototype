using UnityEngine;

[RequireComponent(typeof(LineRenderer))]
public class AimLine : MonoBehaviour
{
    private LineRenderer lineRenderer;
    public Color tealCyanColor = new Color(0f, 0.8f, 0.8f, 1f);
    public float maxLength = 5.0f;

    private void Awake()
    {
        lineRenderer = GetComponent<LineRenderer>();
        lineRenderer.positionCount = 2;
        lineRenderer.startColor = tealCyanColor;
        lineRenderer.endColor = new Color(0f, 0.8f, 0.8f, 0.2f);
        lineRenderer.startWidth = 0.08f;
        lineRenderer.endWidth = 0.02f;
        lineRenderer.enabled = false;
    }

    public void ShowAim(Vector3 startPos, Vector3 direction)
    {
        lineRenderer.enabled = true;
        lineRenderer.SetPosition(0, startPos + Vector3.up * 0.1f);

        Vector3 clampedDir = direction.normalized * Mathf.Min(direction.magnitude * 1.5f, maxLength);
        Vector3 endPos = startPos + clampedDir;
        endPos.y = startPos.y;

        // Raycast to check for obstacle reflection / prediction
        RaycastHit hit;
        if (Physics.Raycast(startPos, direction.normalized, out hit, maxLength))
        {
            lineRenderer.SetPosition(1, hit.point + Vector3.up * 0.1f);
        }
        else
        {
            lineRenderer.SetPosition(1, endPos + Vector3.up * 0.1f);
        }
    }

    public void HideAim()
    {
        lineRenderer.enabled = false;
    }
}
