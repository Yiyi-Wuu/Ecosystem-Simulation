using UnityEngine;
using System.Collections.Generic;

[CreateAssetMenu(fileName = "PlantObject", menuName = "Scriptable Objects/PlantObject")]
public class PlantObject : ScriptableObject
{
    public string plantName;
    public List<GameObject> plantPrefabs = new List<GameObject>(); 
    public int MaxStage { get { return plantPrefabs.Count; } }

    public float GrowTime;
    public GameObject GetPlantByStage(int stage){
        if (stage>=MaxStage){
            return null;
        }
        return plantPrefabs[stage];
    }
}
