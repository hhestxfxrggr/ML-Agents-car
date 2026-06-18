using System.Collections.Generic;
using UnityEngine;

public class ObstacleSpawner : MonoBehaviour
{
    [Header("References")]
    public CarAgent agent;
    public ObstacleCar obstaclePrefab;
    public Transform obstacleParent;

    [Header("Lane")]
    public float laneWidth = 3f;
    public int laneCount = 4;

    [Header("Spawn")]
    public float spawnZ = 25f;
    public float spawnInterval = 1.5f;
    public float obstacleSpeed = 8f;

    private float spawnTimer;
    private List<ObstacleCar> spawnedObstacles = new List<ObstacleCar>();

    private void FixedUpdate()
    {
        spawnTimer += Time.fixedDeltaTime;

        if (spawnTimer >= spawnInterval)
        {
            spawnTimer = 0f;
            SpawnObstacle();
        }
    }

    private void SpawnObstacle()
    {
        int lane = Random.Range(0, laneCount);
        float x = GetLaneX(lane);

        Vector3 localPos = new Vector3(x, 0f, spawnZ);

        ObstacleCar obstacle = Instantiate(obstaclePrefab, transform.TransformPoint(localPos), transform.rotation, obstacleParent);

        obstacle.transform.localPosition = localPos;
        obstacle.Initialize(agent, obstacleSpeed);

        spawnedObstacles.Add(obstacle);
    }

    private float GetLaneX(int lane)
    {
        float center = (laneCount - 1) / 2f;
        float x = (lane - center) * laneWidth;
        return x;
    }

    public void ResetSpawner()
    {
        spawnTimer = 0f;

        for (int i = spawnedObstacles.Count - 1; i >= 0; i--)
        {
            if (spawnedObstacles[i] != null)
                Destroy(spawnedObstacles[i].gameObject);
        }

        spawnedObstacles.Clear();
    }
}
