using UnityEngine;
using System.Collections;

[RequireComponent(typeof(Collider))]
public class PocketNet : MonoBehaviour
{
    [Header("Visual Net Mesh/Sprite")]
    public Transform netVisual;
    public float maxDeformation = 0.3f;
    public float springSpeed = 10f;

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Stone") || other.CompareTag("Striker"))
        {
            StonePhysics stone = other.GetComponent<StonePhysics>();
            Rigidbody rb = other.GetComponent<Rigidbody>();

            if (rb != null)
            {
                // Deactivate physics / trigger sink effect
                StartCoroutine(SinkStoneAnimation(other.transform, rb));

                if (stone != null && stone.stoneType != "Striker")
                {
                    if (GameManager.Instance != null)
                    {
                        GameManager.Instance.StoneSunk(stone.stoneType);
                    }
                }
                else if (stone != null && stone.stoneType == "Striker")
                {
                    // Striker penalty or reset
                    if (GameManager.Instance != null)
                    {
                        GameManager.Instance.SwitchTurn();
                    }
                }
            }
        }
    }

    private IEnumerator SinkStoneAnimation(Transform stoneTransform, Rigidbody rb)
    {
        rb.isKinematic = true;
        Vector3 initialPos = stoneTransform.position;
        Vector3 targetPos = transform.position - Vector3.up * 0.2f;

        // Net deformation animation trigger
        if (netVisual != null)
        {
            StartCoroutine(DeformNetVisual());
        }

        float elapsed = 0f;
        float duration = 0.3f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
            stoneTransform.position = Vector3.Lerp(initialPos, targetPos, t);
            stoneTransform.localScale = Vector3.Lerp(Vector3.one, Vector3.zero, t);
            yield return null;
        }

        stoneTransform.gameObject.SetActive(false);
        stoneTransform.localScale = Vector3.one; // Reset for pooling if used
    }

    private IEnumerator DeformNetVisual()
    {
        if (netVisual == null) yield break;

        Vector3 originalScale = netVisual.localScale;
        Vector3 stretchedScale = new Vector3(originalScale.x * 1.2f, originalScale.y * 0.7f, originalScale.z * 1.2f);

        float elapsed = 0f;
        while (elapsed < 0.15f)
        {
            elapsed += Time.deltaTime;
            netVisual.localScale = Vector3.Lerp(originalScale, stretchedScale, elapsed / 0.15f);
            yield return null;
        }

        elapsed = 0f;
        while (elapsed < 0.25f)
        {
            elapsed += Time.deltaTime;
            netVisual.localScale = Vector3.Lerp(stretchedScale, originalScale, elapsed / 0.25f);
            yield return null;
        }

        netVisual.localScale = originalScale;
    }
}
