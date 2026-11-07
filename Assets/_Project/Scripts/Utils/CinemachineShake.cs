using UnityEngine;
using Unity.Cinemachine;

public class CinemachineShake : MonoBehaviour
{
    public static CinemachineShake Instance { get; private set; }

    private CinemachineBasicMultiChannelPerlin _perlin;
    private float _shakeTimer;          // Таймер тряски
    private float _startingIntensity;   // Початкова інтенсивність тряски
    private float _shakeTimerTotal;     // Повний час тряски

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        _perlin = GetComponent<CinemachineBasicMultiChannelPerlin>();

        if (_perlin == null)
        {
            Debug.LogWarning("[CinemachineShake] Не знайдено компонент 'CinemachineBasicMultiChannelPerlin' на цьому об'єкті камери.");
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    // Метод для виклику тряски камери
    public void ShakeCamera(float intensity, float time)
    {
        if (_perlin == null)
        {
            Debug.LogWarning("[CinemachineShake] Спроба викликати струс камери, але компонент Perlin відсутній!");
            return;
        }

        _perlin.AmplitudeGain = intensity;

        _startingIntensity = intensity;
        _shakeTimerTotal = time;
        _shakeTimer = time;

        Debug.Log($"[CinemachineShake] Тряска запущена! Сила: {intensity}, Час: {time}");
    }

    private void Update()
    {
        if (_shakeTimer > 0)
        {
            _shakeTimer -= Time.deltaTime;

            if (_shakeTimer <= 0f)
            {
                if (_perlin != null)
                {
                    _perlin.AmplitudeGain = 0f;
                }
            }
        }
    }
}