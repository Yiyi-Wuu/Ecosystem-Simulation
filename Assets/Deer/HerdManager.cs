using System.Collections.Generic;
using UnityEngine;

public class HerdManager : MonoBehaviour
{

    [Header("Species Tag This Manager Controls")]
    public string speciesTag = "Deer";

    [Header("How many herds you want max (Option 1)")]
    public int maxHerdCount = 3;

    [Header("Natural herd clustering distance (Option 2)")]
    public float autoClusterDistance = 20f;

    // herdID → members
    public Dictionary<int, List<HerdMember>> herds =
        new Dictionary<int, List<HerdMember>>();

    private List<HerdMember> allAnimals = new List<HerdMember>();

    public static List<HerdManager> AllManagers = new List<HerdManager>();


    void Awake()
    {
        AllManagers.Add(this);
    }


    public void Register(HerdMember member)
    {
        // Only herd animals with this manager's species tag
        if (member.speciesTag != speciesTag)
            return;

        allAnimals.Add(member);
    }


    public void Unregister(HerdMember member)
    {
        if (member == null) return;

        // Remove from master list
        if (allAnimals.Contains(member))
            allAnimals.Remove(member);

        // Remove from herd list
        if (herds.ContainsKey(member.herdID))
            herds[member.herdID].Remove(member);
    }


    void Start()
    {
        AutoAssignHerds();
    }


    // ----------------------------------------------------------
    // OPTION 2 — NATURAL CLUSTER-BASED HERD FORMATION
    // ----------------------------------------------------------
    void AutoAssignHerds()
    {
        herds.Clear();

        int herdID = 0;

        // Mark all animals as unassigned
        foreach (var a in allAnimals)
            a.herdID = -1;

        // Build groups
        foreach (var a in allAnimals)
        {
            if (a.herdID != -1)
                continue;

            // Start a new herd
            a.herdID = herdID;
            herds.Add(herdID, new List<HerdMember>());
            herds[herdID].Add(a);

            // Fill it with nearby animals
            Queue<HerdMember> queue = new Queue<HerdMember>();
            queue.Enqueue(a);

            while (queue.Count > 0)
            {
                var current = queue.Dequeue();

                foreach (var b in allAnimals)
                {
                    if (b.herdID == -1 &&
                        Vector3.Distance(current.transform.position, b.transform.position) < autoClusterDistance)
                    {
                        b.herdID = herdID;
                        herds[herdID].Add(b);
                        queue.Enqueue(b);
                    }
                }
            }


            herdID++;

            // Stop if we reached the max number of herds
            if (herdID >= maxHerdCount)
                break;
        }

        // Assign remaining animals evenly
        foreach (var a in allAnimals)
        {
            if (a.herdID == -1)
            {
                int closest = Random.Range(0, maxHerdCount);
                a.herdID = closest;
                herds[closest].Add(a);
            }
        }
    }


    void LateUpdate()
    {
        foreach (var kv in herds)
        {
            List<HerdMember> group = kv.Value;

            // Clean null/destroyed entries
            group.RemoveAll(m => m == null);

            foreach (var m in group)
            {
                if (m == null) continue;  // extra safety
                m.UpdateNearby(group);
            }
        }

        // Also clean global list
        allAnimals.RemoveAll(a => a == null);
    }

    public Vector3 GetHerdCenter(int herdID)
    {
        if (!herds.ContainsKey(herdID)) return Vector3.zero;

        Vector3 sum = Vector3.zero;
        var group = herds[herdID];

        foreach (var m in group)
            sum += m.transform.position;

        return sum / group.Count;
    }
}
