using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Пул объектов (Object Pool) для переиспользования препятствий и монет без аллокаций в рантайме.
/// </summary>
public class ObjectPool : MonoBehaviour
{
    public static ObjectPool Instance;

    [SerializeField] private GameObject obstaclePrefab;
    [SerializeField] private GameObject coinPrefab;
    [SerializeField] private int obstaclePoolSize = 15;
    [SerializeField] private int coinPoolSize = 20;

    private readonly Queue<GameObject> obstacles = new Queue<GameObject>();
    private readonly Queue<GameObject> coins = new Queue<GameObject>();

    private void Awake()
    {
        Instance = this;
        Prewarm(obstacles, obstaclePrefab, obstaclePoolSize);
        Prewarm(coins, coinPrefab, coinPoolSize);
    }

    // Предварительное создание объектов (prewarm) при старте сцены
    private void Prewarm(Queue<GameObject> pool, GameObject prefab, int count)
    {
        for (int i = 0; i < count; i++)
        {
            GameObject go = Instantiate(prefab, transform);
            go.SetActive(false);
            pool.Enqueue(go);
        }
    }

    public GameObject GetObstacle() => GetFromPool(obstacles, obstaclePrefab);
    public GameObject GetCoin() => GetFromPool(coins, coinPrefab);

    private GameObject GetFromPool(Queue<GameObject> pool, GameObject prefab)
    {
        GameObject go = pool.Count > 0 ? pool.Dequeue() : Instantiate(prefab, transform);
        go.SetActive(true);
        return go;
    }

    public void ReturnObstacle(GameObject go) => ReturnToPool(obstacles, go);
    public void ReturnCoin(GameObject go) => ReturnToPool(coins, go);

    private void ReturnToPool(Queue<GameObject> pool, GameObject go)
    {
        go.SetActive(false);
        pool.Enqueue(go);
    }
}
