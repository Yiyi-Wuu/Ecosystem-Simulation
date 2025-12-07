using UnityEngine;
using System.Collections.Generic;

public class TreeSpawner:PlantSpawner
{
    private List<SinglePlant> germinatedPlants = new List<SinglePlant>();
    public List<SinglePlant> deadList = new List<SinglePlant>();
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
                stage = 2;
            }
            else
            {
                stage = 1;
            }
            GameObject obj = Instantiate(plant.GetPlantByStage(stage), pos, Quaternion.identity, transform);
            plants.Add(new SinglePlant { obj = obj, stage = stage, currTime = 0f, totalTime = 0f ,reserved=false,maxStage=plant.MaxStage});
            float randomHeight = Random.Range(0f,0.5f);
            float height = 0.5f+(stage+1)*randomHeight; 
            Vector3 scale = obj.transform.localScale;
            scale.y = height;
            obj.transform.localScale = scale;
        }
    }
    protected override void Update()
    {
        germinatedPlants.Clear();
        float change = Time.deltaTime;
        for (int idx = plants.Count -1; idx>=0;idx--)
        {
            SinglePlant i = plants[idx];
            i.currTime += change;
            if (i.currTime >= plant.GrowTime && i.stage < plant.MaxStage)
            {
                Vector3 pos = i.obj.transform.position;
                if (i.stage < plant.MaxStage - 3)
                {
                    i.stage++;
                    Vector3 scale = i.obj.transform.localScale;
                    float grow = Random.Range(0f, 0.25f);
                    scale.y+=grow;
                    Destroy(i.obj);
                    i.obj = Instantiate(plant.GetPlantByStage(i.stage), pos, Quaternion.identity, transform);
                    i.obj.transform.localScale = scale;
                    i.currTime = 0f;
                }else if (i.stage == plant.MaxStage - 3 && i.currTime >= plant.GrowTime*2)
                {
                    i.totalTime+=i.currTime;
                    float val = Random.value;
                    if (val < 1-i.totalTime/(plant.GrowTime*20))
                    {
                        Vector3 scale = i.obj.transform.localScale;
                        float grow = Random.Range(0f, 0.25f);
                        scale.y+=grow;
                        Destroy(i.obj);
                        i.obj = Instantiate(plant.GetPlantByStage(i.stage), pos, Quaternion.identity, transform);
                        i.obj.transform.localScale = scale;
                        float germinate = Random.value; 
                        i.currTime = 0f;
                        if (germinate > 0.4)
                        {
                            float radius = 2.5f;
                            Vector2 changePos = Random.insideUnitCircle * radius;
                            float offsetX = Random.Range(1f, 3.5f); 
                            float offsetZ = Random.Range(1f, 3.5f);
                            offsetX *= Random.value > 0.5f ? 1f : -1f;
                            offsetZ *= Random.value > 0.5f ? 1f : -1f;
                            Vector3 newPos = pos + new Vector3(offsetX, 0f, offsetZ);
                            newPos.y = Terrain.activeTerrain.SampleHeight(newPos);
                            GameObject obj = Instantiate(plant.GetPlantByStage(0), newPos, Quaternion.identity, transform);
                            germinatedPlants.Add(new SinglePlant { obj = obj, stage = 0, currTime = 0f ,totalTime = 0f,maxStage=plant.MaxStage});
                            float height = 0.5f; 
                            scale.y = height;
                            obj.transform.localScale = scale;
                        }
                    }
                    else 
                    {
                        Destroy(i.obj);
                        i.stage++;
                        i.obj = Instantiate(plant.GetPlantByStage(i.stage), pos, Quaternion.identity, transform);
                        i.currTime = 0f;
                        deadList.Add(i);
                    }
                }else if (i.stage == plant.MaxStage -1 && i.reserved == true)
                {
                    Destroy(i.obj);
                    i.obj = Instantiate(plant.GetPlantByStage(i.stage), pos, Quaternion.identity, transform);
                    i.currTime = 0f;
                    i.reserved = false;
                }else if (i.stage == plant.MaxStage - 1 && i.currTime > 3f)
                {
                    Destroy(i.obj);
                    plants.RemoveAt(idx);
                }
                // else if (i.stage == plant.MaxStage - 1 && i.currTime >= plant.GrowTime * 2)
                // {
                //     Destroy(i.obj);
                //     plants.RemoveAt(idx);
                // }
            }
        }
        plants.AddRange(germinatedPlants);
    }
}