using System.Collections.Generic;
using Unity.Cinemachine;
using UnityEngine;

public class CinemachineShake : MonoBehaviour
{
    public static CinemachineShake Instance { get; private set; }

    private static readonly List<CinemachineShake> _instances = new List<CinemachineShake>();

    private CinemachineBasicMultiChannelPerlin _perlin;
    private float _shakeTimer;          // Таймер тряски
    private float _startingIntensity;   // Початкова інтенсивність тряски
    private float _shakeTimerTotal;     // Повний час тряски

    private void Awake()
    {
        _perlin = GetComponent<CinemachineBasicMultiChannelPerlin>();

        if (_perlin == null)
        {
            Debug.LogWarning($"[CinemachineShake] Не знайдено компонент 'CinemachineBasicMultiChannelPerlin' на камері '{name}'.");
        }

        if (!_instances.Contains(this))
        {
            _instances.Add(this);
        }

        if (Instance == null)
        {
            Instance = this;
        }
    }

    private void OnDisable()
    {
        _shakeTimer = 0f;
        if (_perlin != null)
        {
            _perlin.AmplitudeGain = 0f;
        }
    }

    private void OnDestroy()
    {
        _instances.Remove(this);

        if (Instance == this)
        {
            Instance = _instances.Count > 0 ? _instances[0] : null;
        }
    }

    // Запускає тряску на всіх зареєстрованих активних камерах сцени
    public void ShakeCamera(float intensity, float time)
    {
        for (int i = _instances.Count - 1; i >= 0; i--)
        {
            CinemachineShake shaker = _instances[i];
            if (shaker == null)
            {
                _instances.RemoveAt(i);
                continue;
            }

            shaker.ApplyLocalShake(intensity, time);
        }
    }

    private void ApplyLocalShake(float intensity, float time)
    {
        if (!isActiveAndEnabled || _perlin == null) return;

        // Не даємо слабшому удару перебити сильнішу активну тряску
        if (_shakeTimer > 0f && _perlin.AmplitudeGain > intensity) return;

        _startingIntensity = intensity;
        _shakeTimerTotal = time;
        _shakeTimer = time;
        _perlin.AmplitudeGain = intensity;
    }

    private void Update()
    {
        if (_shakeTimer <= 0f) return;

        _shakeTimer -= Time.deltaTime;

        if (_perlin != null)
        {
            if (_shakeTimer <= 0f || _shakeTimerTotal <= 0f)
            {
                _shakeTimer = 0f;
                _perlin.AmplitudeGain = 0f;
            }
            else
            {
                _perlin.AmplitudeGain = Mathf.Lerp(_startingIntensity, 0f, 1f - (_shakeTimer / _shakeTimerTotal));
            }
        }
        else if (_shakeTimer <= 0f)
        {
            _shakeTimer = 0f;
        }
    }
}