using UnityEngine;
using System.Collections.Generic;

public class SingleLumberjack
{
    public GameObject obj;
    public LumberStates state;
    public float currTime;
    public float? totalTime; 
}
public class LumberjackSpawner: MonoBehaviour
{
    [SerializeField] protected LumberjackObject lumberjackObject;
    protected List<SingleLumberjack> lumberjacks = new List<SingleLumberjack>();
    public Terrain terrain;
    public int spawnCount = 100;
    public GameObject lumberjackPrefab;
    private float currTime = 0f;

    protected int level;
    // private float currTime;
    protected virtual void Start()
    {
        // StartCoroutine(SpawnLoop());
        SpawnLumberjacks();
    }

    protected virtual void SpawnLumberjacks()
    {
        TerrainData td = terrain.terrainData;
        Vector3 tpos = terrain.transform.position;


        for (int i = 0; i < spawnCount; i++)
        {
            float x = Random.Range(0f, td.size.x) * terrain.transform.lossyScale.x + tpos.x;
            float z = Random.Range(0f, td.size.z) * terrain.transform.lossyScale.z + tpos.z;
            float y = terrain.SampleHeight(new Vector3(x, 0f, z)) + tpos.y;

            Vector3 pos = new Vector3(x, y, z);
            float val = Random.value;
            GameObject obj = Instantiate(lumberjackPrefab, pos, Quaternion.identity, transform);
            lumberjacks.Add(new SingleLumberjack{ obj = obj, state=LumberStates.IDLE, currTime = 0f });
            Lumberjack lumberjack = obj.GetComponent<Lumberjack>(); 
            float height = 1.7f;
            float width = 1.3f;
            Vector3 scale = obj.transform.localScale;
            scale.y = height;
            scale.x = width;
            obj.transform.localScale = scale;
        }
    }
    public void Update()
    {
        currTime+=Time.deltaTime; 
        if (currTime > 4f){
            currTime = 0f;
            foreach (var lumberjackObj in lumberjacks)
            {
                Lumberjack lumberjack = lumberjackObj.obj.GetComponent<Lumberjack>(); 
                if (lumberjack.destination == null)
                {
                    SinglePlant best = null;
                    float minDist = float.MaxValue;
                    TreeSpawner[] treeList = FindObjectsOfType<TreeSpawner>();

                    foreach (TreeSpawner spawner in treeList)
                    {
                        foreach (SinglePlant tree in spawner.deadList){
                        
                            if (!tree.reserved && tree.stage == tree.maxStage - 2)
                            {
                                float dist = Vector3.Distance(lumberjack.transform.position, tree.obj.transform.position);
                                if (dist < minDist)
                                {
                                    minDist = dist;
                                    best = tree;
                                }
                            }
                        }
                    }

                    if (best != null)
                    {
                        best.reserved = true;
                        lumberjack.destination = best;
                    }
                }
            }
        }
    }
}
