using UnityEngine;
using System.Collections;

public class WaterHazard : MonoBehaviour
{
    [Header("Налаштування")]
    public int waterDamage = 20;
    public float teleportDelay = 0.3f;

    private bool _isHandlingFall = false;

    private void OnDisable()
    {
        _isHandlingFall = false;
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (_isHandlingFall) return;

        if (collision.CompareTag(GameConstants.Tags.Player))
        {
            StartCoroutine(HandleWaterFall(collision.gameObject));
        }
    }

    private IEnumerator HandleWaterFall(GameObject player)
    {
        _isHandlingFall = true;

        PlayerController controller = player.GetComponent<PlayerController>();
        EntityHealth health = player.GetComponent<EntityHealth>();

        if (controller != null)
        {
            Rigidbody2D rb = controller.GetComponent<Rigidbody2D>();
            if (rb != null) rb.linearVelocity = Vector2.zero;
        }

        if (health != null)
        {
            health.TakeDamage(waterDamage);

            // Перевіряємо смерть ПІСЛЯ TakeDamage, щоб i-frames не спричинили софтлок у воді
            if (health.currentHealth <= 0)
            {
                Debug.Log("Вода забрала останні сили Айвена...");
                _isHandlingFall = false;
                yield break;
            }
        }

        yield return new WaitForSeconds(teleportDelay);

        if (controller != null && (health == null || health.currentHealth > 0))
        {
            player.transform.position = controller.lastSafePosition;
            Debug.Log("Айвен вибрався з токсичної води!");
        }

        _isHandlingFall = false;
    }
}