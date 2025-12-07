using UnityEngine;
using System.Collections;

public class FoodSpawner : MonoBehaviour
{
    public GameObject[] foodPrefabs;
    public Terrain terrain;

    public float minSpawnTime = 2f;
    public float maxSpawnTime = 6f;
    public int foodSpawnCount = 100;

    void Start()
    {
        StartCoroutine(SpawnLoop());
    }

    IEnumerator SpawnLoop()
    {
        while (true)
        {
            SpawnFoodBatch();
            float waitTime = Random.Range(minSpawnTime, maxSpawnTime);
            yield return new WaitForSeconds(waitTime);
        }
    }

    void SpawnFoodBatch()
    {
        TerrainData td = terrain.terrainData;
        Vector3 tpos = terrain.transform.position;

        for (int i = 0; i < foodSpawnCount; i++)
        {
            // random X/Z in world space
            float x = Random.Range(0f, td.size.x) + tpos.x;
            float z = Random.Range(0f, td.size.z) + tpos.z;
            // terrain height at this point
            float y = terrain.SampleHeight(new Vector3(x, 0f, z)) + tpos.y;
            Vector3 pos = new Vector3(x, y, z);

            GameObject randomFood = foodPrefabs[Random.Range(0, foodPrefabs.Length)];
            Instantiate(randomFood, pos, Quaternion.identity, transform);
        }
    }
}
