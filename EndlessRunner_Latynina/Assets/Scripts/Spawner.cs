using System.Collections;
using UnityEngine;

/// <summary>
/// Спавнер препятствий и монет из ObjectPool с постепенным уменьшением интервала спавна.
/// </summary>
public class Spawner : MonoBehaviour
{
    [SerializeField] private GameConfig config;
    [SerializeField] private float spawnX = 12f;
    [SerializeField] private float groundY = -3f;

    private float currentInterval;

    private void Start()
    {
        currentInterval = config.spawnInterval;
        StartCoroutine(SpawnLoop());
        StartCoroutine(IncreaseDifficulty());
    }

    private IEnumerator SpawnLoop()
    {
        while (true)
        {
            yield return new WaitForSeconds(currentInterval);
            if (GameManager.Instance != null && GameManager.Instance.IsRunning)
            {
                Spawn();
            }
        }
    }

    private IEnumerator IncreaseDifficulty()
    {
        while (true)
        {
            yield return new WaitForSeconds(10f);
            currentInterval = Mathf.Max(currentInterval - 0.1f, config.minSpawnInterval);
        }
    }

    private void Spawn()
    {
        GameObject obs = ObjectPool.Instance.GetObstacle();
        obs.transform.position = new Vector3(spawnX, groundY, 0f);

        if (Random.value < config.coinSpawnChance)
        {
            GameObject coin = ObjectPool.Instance.GetCoin();
            coin.transform.position = new Vector3(spawnX, groundY + 2.5f, 0f);
        }
    }
}
