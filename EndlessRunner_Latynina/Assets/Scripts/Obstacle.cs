using UnityEngine;

/// <summary>
/// Препятствие: движется влево со скоростью мира, обрабатывает столкновение с игроком и возвращается в пул.
/// </summary>
public class Obstacle : MonoBehaviour
{
    private bool scored = false;

    private void OnEnable()
    {
        // Сброс флагов при повторной активации из пула
        scored = false;
    }

    private void Update()
    {
        if (GameManager.Instance == null || !GameManager.Instance.IsRunning) return;

        transform.position += Vector3.left * GameManager.Instance.WorldSpeed * Time.deltaTime;

        if (transform.position.x < -14f)
        {
            ObjectPool.Instance.ReturnObstacle(gameObject);
        }
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("Player"))
        {
            GameManager.Instance.GameOver();
        }
    }
}
