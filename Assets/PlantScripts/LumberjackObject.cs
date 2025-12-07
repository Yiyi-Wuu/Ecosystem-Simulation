
using UnityEngine;
using System.Collections.Generic;

public enum LumberStates{WALK,IDLE,LUMBER};

[CreateAssetMenu(fileName = "LumberjackObject", menuName = "Scriptable Objects/LumberjackObject")]
public class LumberjackObject : ScriptableObject
{
    public string lumberjackName;
    public GameObject walkPrefab;
    public GameObject idlePrefab;
    public GameObject lumberPrefab;
    
    public GameObject GetPrefab(LumberStates state)
    {
        if (state == LumberStates.WALK)
        {
            return walkPrefab;
        }else if (state == LumberStates.IDLE)
        {
            return idlePrefab;
        }else if (state == LumberStates.LUMBER)
        {
            return lumberPrefab;
        }
        return null;
    }
}
