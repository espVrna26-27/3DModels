using UnityEngine;

[RequireComponent(typeof(Light))]
public class FireLightFlicker : MonoBehaviour
{
    [Header("Fire Intensity")]
    [Min(0f)]
    public float baseIntensity = 2f;

    [Range(0f, 1f)]
    public float flickerAmount = 0.25f;

    [Min(0f)]
    public float flickerSpeed = 4f;

    private Light fireLight;
    private float noiseOffset;

    private void Awake()
    {
        fireLight = GetComponent<Light>();

        noiseOffset = Random.Range(0f, 1000f);
    }

    private void Update()
    {
        float noise = Mathf.PerlinNoise(
            noiseOffset,
            Time.time * flickerSpeed
        );

        float variation = Mathf.Lerp(
            1f - flickerAmount,
            1f + flickerAmount,
            noise
        );

        fireLight.intensity =
            baseIntensity * variation;
    }
}
