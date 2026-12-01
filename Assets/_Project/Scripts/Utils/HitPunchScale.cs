using System.Collections;
using UnityEngine;

// Короткий Squash & Stretch (Punch Scale) при влучанні по ворогу зі збереженням знаку localScale.x (Flip)
public class HitPunchScale : MonoBehaviour
{
    private Vector3 _baseScaleMagnitude;
    private bool _hasCachedBaseScale;
    private Coroutine _punchCoroutine;

    private void Awake()
    {
        CacheBaseScale();
    }

    private void OnDisable()
    {
        if (_punchCoroutine != null)
        {
            StopCoroutine(_punchCoroutine);
            _punchCoroutine = null;
        }

        ApplyScaleMultiplier(1f, 1f);
    }

    public void TriggerPunch(float scaleX = 1.08f, float scaleY = 0.92f, float duration = 0.08f)
    {
        if (!gameObject.activeInHierarchy || duration <= 0f) return;

        CacheBaseScale();

        if (_punchCoroutine != null)
        {
            StopCoroutine(_punchCoroutine);
        }

        _punchCoroutine = StartCoroutine(PunchRoutine(scaleX, scaleY, duration));
    }

    private void CacheBaseScale()
    {
        if (_hasCachedBaseScale) return;

        Vector3 s = transform.localScale;
        _baseScaleMagnitude = new Vector3(Mathf.Abs(s.x), Mathf.Abs(s.y), s.z);
        _hasCachedBaseScale = true;
    }

    private IEnumerator PunchRoutine(float targetMultX, float targetMultY, float duration)
    {
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float multX = Mathf.Lerp(targetMultX, 1f, t);
            float multY = Mathf.Lerp(targetMultY, 1f, t);

            ApplyScaleMultiplier(multX, multY);
            yield return null;
        }

        ApplyScaleMultiplier(1f, 1f);
        _punchCoroutine = null;
    }

    private void ApplyScaleMultiplier(float multX, float multY)
    {
        if (!_hasCachedBaseScale) return;

        Vector3 current = transform.localScale;
        float signX = current.x < 0f ? -1f : 1f;
        float signY = current.y < 0f ? -1f : 1f;

        transform.localScale = new Vector3(
            signX * _baseScaleMagnitude.x * multX,
            signY * _baseScaleMagnitude.y * multY,
            _baseScaleMagnitude.z
        );
    }
}
