using UnityEngine;
using Cinemachine;

public class CinemachineShake : MonoBehaviour
{
    public CinemachineVirtualCamera virtualCamera;
    public float shakeDuration = 0.5f;
    public float shakeIntensity = 2f;

    private CinemachineBasicMultiChannelPerlin perlinNoise;
    private float shakeTimer;
    private float originalAmplitude;

    void Start()
    {
        if (virtualCamera != null)
        {
            perlinNoise = virtualCamera.GetCinemachineComponent<CinemachineBasicMultiChannelPerlin>();
            originalAmplitude = perlinNoise.m_AmplitudeGain;
        }
    }

    public void ShakeCamera()
    {
        if (perlinNoise == null)
            return;

        perlinNoise.m_AmplitudeGain = shakeIntensity;
        shakeTimer = shakeDuration;
    }

    void Update()
    {
        if (shakeTimer > 0)
        {
            shakeTimer -= Time.deltaTime;
            if (shakeTimer <= 0)
            {
                perlinNoise.m_AmplitudeGain = originalAmplitude;
            }
        }
    }
}