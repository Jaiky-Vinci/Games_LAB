using UnityEngine;

/// <summary>
/// Монета: движется влево, начисляет очки при сборе триггером и возвращается в пул.
/// </summary>
public class Coin : MonoBehaviour
{
    [SerializeField] private int scoreValue = 5;

    private void Update()
    {
        if (GameManager.Instance == null || !GameManager.Instance.IsRunning) return;

        transform.position += Vector3.left * GameManager.Instance.WorldSpeed * Time.deltaTime;

        if (transform.position.x < -14f)
        {
            ObjectPool.Instance.ReturnCoin(gameObject);
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            GameManager.Instance.AddScore(scoreValue);
            ObjectPool.Instance.ReturnCoin(gameObject);
        }
    }
}
