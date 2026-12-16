using UnityEngine;

public class PowderSystem : MonoBehaviour
{
    [Header("Particle Systems")]
    public ParticleSystem ambientPowderPS;
    public ParticleSystem wakePowderPS;

    [Header("Board Powder Overlay (Optional)")]
    public Renderer powderOverlayRenderer;

    [Header("Ambient Emission Rates")]
    public float noneRate = 0f;
    public float lightRate = 18f;
    public float fullRate = 55f;

    private GameManager.PowderLevel currentLevel = GameManager.PowderLevel.Light;
    private Material overlayMatInstance;

    private void Awake()
    {
        if (powderOverlayRenderer != null)
        {
            overlayMatInstance = powderOverlayRenderer.material;
        }
    }

    public void SetPowderLevel(GameManager.PowderLevel level)
    {
        currentLevel = level;

        if (ambientPowderPS != null)
        {
            var emission = ambientPowderPS.emission;
            switch (level)
            {
                case GameManager.PowderLevel.None:
                    emission.rateOverTime = noneRate;
                    ambientPowderPS.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                    break;
                case GameManager.PowderLevel.Light:
                    emission.rateOverTime = lightRate;
                    if (!ambientPowderPS.isPlaying) ambientPowderPS.Play();
                    break;
                case GameManager.PowderLevel.Full:
                    emission.rateOverTime = fullRate;
                    if (!ambientPowderPS.isPlaying) ambientPowderPS.Play();
                    break;
            }
        }

        if (wakePowderPS != null && level == GameManager.PowderLevel.None)
        {
            wakePowderPS.Clear();
        }

        // Update visual dusting overlay on board surface
        if (overlayMatInstance != null)
        {
            float alpha = level == GameManager.PowderLevel.None ? 0f :
                          level == GameManager.PowderLevel.Light ? 0.14f : 0.32f;
            Color c = new Color(0.95f, 0.94f, 0.90f, alpha);
            if (overlayMatInstance.HasProperty("_BaseColor"))
                overlayMatInstance.SetColor("_BaseColor", c);
            if (overlayMatInstance.HasProperty("_Color"))
                overlayMatInstance.SetColor("_Color", c);
        }

        // Update all stones & striker friction immediately
        StonePhysics[] stones = FindObjectsByType<StonePhysics>();
        for (int i = 0; i < stones.Length; i++)
        {
            stones[i].UpdateFriction();
        }
    }

    /// <summary>
    /// Emits fine powder trail particles behind a moving stone; gathers & fades smoothly.
    /// </summary>
    public void EmitStoneWake(Vector3 stonePos, Vector3 velocity, float radius)
    {
        if (wakePowderPS == null || currentLevel == GameManager.PowderLevel.None) return;

        int count = currentLevel == GameManager.PowderLevel.Full ? 3 : 1;
        float speed = velocity.magnitude;
        Vector3 backDir = -velocity.normalized;
        Vector3 perpDir = new Vector3(-backDir.z, 0f, backDir.x);

        for (int i = 0; i < count; i++)
        {
            float side = Random.Range(-radius * 0.85f, radius * 0.85f);
            Vector3 spawnPos = stonePos + backDir * (radius * 0.65f) + perpDir * side;
            spawnPos.y = 0.02f;

            Vector3 swirlVel = (backDir * 0.25f + perpDir * (side * 1.4f)) * Mathf.Clamp(speed * 0.12f, 0.05f, 0.6f);
            swirlVel.y = Random.Range(0.01f, 0.06f);

            var emitParams = new ParticleSystem.EmitParams
            {
                position = spawnPos,
                velocity = swirlVel,
                startSize = currentLevel == GameManager.PowderLevel.Full
                    ? Random.Range(0.06f, 0.14f)
                    : Random.Range(0.04f, 0.09f),
                startLifetime = currentLevel == GameManager.PowderLevel.Full
                    ? Random.Range(1.8f, 3.2f)
                    : Random.Range(1.0f, 2.0f),
                startColor = new Color(0.96f, 0.95f, 0.90f, currentLevel == GameManager.PowderLevel.Full ? 0.34f : 0.20f)
            };

            wakePowderPS.Emit(emitParams, 1);
        }
    }

    /// <summary>
    /// Emits a soft burst of powder when stones collide at speed.
    /// </summary>
    public void EmitImpactPuff(Vector3 point, float impactSpeed)
    {
        if (wakePowderPS == null || currentLevel == GameManager.PowderLevel.None) return;

        int count = currentLevel == GameManager.PowderLevel.Full ? 7 : 3;
        float spread = Mathf.Clamp(impactSpeed * 0.08f, 0.15f, 0.8f);

        for (int i = 0; i < count; i++)
        {
            float angle = Random.Range(0f, Mathf.PI * 2f);
            Vector3 dir = new Vector3(Mathf.Cos(angle), 0.15f, Mathf.Sin(angle));

            var emitParams = new ParticleSystem.EmitParams
            {
                position = new Vector3(point.x, 0.04f, point.z),
                velocity = dir * Random.Range(spread * 0.4f, spread),
                startSize = Random.Range(0.05f, 0.13f),
                startLifetime = Random.Range(0.7f, 1.5f),
                startColor = new Color(0.98f, 0.96f, 0.90f, currentLevel == GameManager.PowderLevel.Full ? 0.42f : 0.25f)
            };

            wakePowderPS.Emit(emitParams, 1);
        }
    }
}
