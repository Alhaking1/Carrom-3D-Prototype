using UnityEngine;

public class PowderSystem : MonoBehaviour
{
    public ParticleSystem powderParticleSystem;

    [Header("Emission Rates")]
    public float noneRate = 0f;
    public float lightRate = 15f;
    public float fullRate = 50f;

    public void SetPowderLevel(GameManager.PowderLevel level)
    {
        if (powderParticleSystem == null) return;

        var emission = powderParticleSystem.emission;
        switch (level)
        {
            case GameManager.PowderLevel.None:
                emission.rateOverTime = noneRate;
                if (powderParticleSystem.isPlaying) powderParticleSystem.Stop();
                break;
            case GameManager.PowderLevel.Light:
                emission.rateOverTime = lightRate;
                if (!powderParticleSystem.isPlaying) powderParticleSystem.Play();
                break;
            case GameManager.PowderLevel.Full:
                emission.rateOverTime = fullRate;
                if (!powderParticleSystem.isPlaying) powderParticleSystem.Play();
                break;
        }

        // Update all stones friction
        StonePhysics[] stones = FindObjectsOfType<StonePhysics>();
        foreach (var stone in stones)
        {
            stone.UpdateFriction();
        }
    }
}
