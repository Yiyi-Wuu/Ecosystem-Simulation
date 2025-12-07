using UnityEngine;
using System.Collections.Generic;

public class SinglePlant
{
    public GameObject obj;
    public int stage;
    public float currTime;
    public float? totalTime; 
    public bool reserved = false;
    public int maxStage = 0;
}
public class PlantSpawner : MonoBehaviour
{
    [SerializeField] protected PlantObject plant;
    public List<SinglePlant> plants = new List<SinglePlant>();
    public Terrain terrain;
    public int plantSpawnCount = 10000;

    protected int level;
    // private float currTime;
    protected GameObject currPlant;
    protected virtual void Start()
    {
        // StartCoroutine(SpawnLoop());
        SpawnPlants();
    }

    // IEnumerator SpawnLoop()
    // {
    //     while (true)
    //     {
    //         SpawnFoodBatch();
    //         float waitTime = Random.Range(minSpawnTime, maxSpawnTime);
    //         yield return new WaitForSeconds(waitTime);
    //     }
    // }

    protected virtual void SpawnPlants()
    {
        TerrainData td = terrain.terrainData;
        Vector3 tpos = terrain.transform.position;

        // TimeManager.instance.RegisterPlant(this);
        // currPlant = Instantiate(plant.GetPlantByStage(level), transform);

        for (int i = 0; i < plantSpawnCount; i++)
        {
            float x = Random.Range(0f, td.size.x) * terrain.transform.lossyScale.x + tpos.x;
            float z = Random.Range(0f, td.size.z) * terrain.transform.lossyScale.z + tpos.z;
            float y = terrain.SampleHeight(new Vector3(x, 0f, z)) + tpos.y;

            Vector3 pos = new Vector3(x, y, z);
            float val = Random.value;
            int stage = 0;
            if (val <= 0.4)
            {
                stage = 0;
            }else if (val > 0.4 && val < 0.7)
            {
                stage = 1;
            }else if (val >=0.7 && val <= 0.9)
            {
                stage = 2;
            }
            else
            {
                stage = 3;
            }
            GameObject obj = Instantiate(plant.GetPlantByStage(stage), pos, Quaternion.identity, transform);
            if (stage == 3)
            {
                Vector3 scale = plant.GetPlantByStage(3).transform.localScale;
                float grow = Random.Range(1.0f, 2.0f);
                float growX = Random.Range(0.5f, 1.0f);
                scale.y+=grow;
                scale.x+=growX;
                obj.transform.localScale = scale;
            }
            plants.Add(new SinglePlant { obj = obj, stage = stage, currTime = 0f });
        }
    }

    protected virtual void Update()
    {
        float change = Time.deltaTime;
        for (int idx = plants.Count -1; idx>=0;idx--)
        {
            SinglePlant i = plants[idx];
            i.currTime += change;
            if (i.currTime >= plant.GrowTime && i.stage < plant.MaxStage)
            {
                Vector3 pos = i.obj.transform.position;
                if (i.stage == plant.MaxStage - 2)
                {
                    i.stage++;
                    Vector3 scale = plant.GetPlantByStage(i.stage).transform.localScale;
                    float grow = Random.Range(1.0f, 2.0f);
                    float growX = Random.Range(0.5f, 1.0f);
                    scale.y+=grow;
                    scale.x+=growX;
                    Destroy(i.obj);
                    i.obj = Instantiate(plant.GetPlantByStage(i.stage), pos, Quaternion.identity, transform);
                    i.obj.transform.localScale = scale;
                    i.currTime = 0f;
                    
                } else if (i.stage < plant.MaxStage - 1)
                {
                    i.stage++;
                    Destroy(i.obj);
                    i.obj = Instantiate(plant.GetPlantByStage(i.stage), pos, Quaternion.identity, transform);
                    i.currTime = 0f;
                }else if (i.stage == plant.MaxStage - 1 && i.currTime >= plant.GrowTime*4)
                {
                    Destroy(i.obj);
                    i.stage = 0;
                    i.currTime = 0f;
                    float offsetX = Random.Range(1f, 3f); 
                    float offsetZ = Random.Range(1f, 3f);
                    offsetX *= Random.value > 0.5f ? 1f : -1f;
                    offsetZ *= Random.value > 0.5f ? 1f : -1f;
                    Vector3 newPos = pos + new Vector3(offsetX, 0f, offsetZ);
                    i.obj = Instantiate(plant.GetPlantByStage(0), newPos, Quaternion.identity, transform);
                }
            }
        }
        // plants.RemoveAll(i => i.stage >= plant.MaxStage-1);
    }
}
