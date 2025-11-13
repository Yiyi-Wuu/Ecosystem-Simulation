using UnityEngine;
using System.Collections.Generic;

public class TreeSpawner:PlantSpawner
{
    protected override void SpawnPlants()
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
            }
            else if (val > 0.4 && val < 0.7)
            {
                stage = 1;
            }
            else if (val >= 0.7 && val <= 0.9)
            {
                stage = 1;
            }
            else
            {
                stage = 1;
            }
            GameObject obj = Instantiate(plant.GetPlantByStage(stage), pos, Quaternion.identity, transform);
            plants.Add(new SinglePlant { obj = obj, stage = stage, currTime = 0f });
            float height = 0.5f; 
            Vector3 scale = obj.transform.localScale;
            scale.y = height;
            obj.transform.localScale = scale;
        }
    }
    protected override void Update()
    {
        float change = Time.deltaTime;
        for (int idx = plants.Count -1; idx>=0;idx--)
        {
            SinglePlant i = plants[idx];
            i.currTime += change;
            if (i.currTime >= plant.GrowTime && i.stage < plant.MaxStage)
            {
                Vector3 pos = i.obj.transform.position;
                if (i.stage < plant.MaxStage - 1)
                {
                    i.stage++;
                    Vector3 scale = i.obj.transform.localScale;
                    float grow = Random.Range(0f, 0.25f);
                    float height = i.obj.transform.localScale.y + grow;
                    Destroy(i.obj);
                    i.obj = Instantiate(plant.GetPlantByStage(i.stage), pos, Quaternion.identity, transform);
                    scale.y = height;
                    i.obj.transform.localScale = scale;
                    i.currTime = 0f;
                }
                // else if (i.stage == plant.MaxStage - 1 && i.currTime >= plant.GrowTime * 4)
                // {
                //     Destroy(i.obj);
                //     i.stage = 0;
                //     i.currTime = 0f;
                //     i.obj = Instantiate(plant.GetPlantByStage(0), pos, Quaternion.identity, transform);
                // }
            }
        }
    }
}