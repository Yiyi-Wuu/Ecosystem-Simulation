using System.Collections.Generic;
using UnityEngine;

public class HerdManager : MonoBehaviour
{
    public static HerdManager Instance { get; private set; }

    public List<DeerHerdMember> deer = new List<DeerHerdMember>();

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    public void Register(DeerHerdMember m)
    {
        if (!deer.Contains(m))
            deer.Add(m);
    }

    public void Unregister(DeerHerdMember m)
    {
        deer.Remove(m);
    }
    public void LateUpdate()
    {
        Debug.Log("HERD COUNT = " + deer.Count);
        foreach (var d in deer)
            d.UpdateNearby(deer);
    }
}
