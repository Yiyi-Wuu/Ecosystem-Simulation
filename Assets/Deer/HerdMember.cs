using UnityEngine;
using System.Collections.Generic;

[RequireComponent(typeof(Transform))]
public class HerdMember : MonoBehaviour
{
    // ---------------------------------------------------
    // Herd Identity
    // ---------------------------------------------------
    [Header("Herd Identity")]
    public int herdID = -1;
    public string speciesTag;


    [HideInInspector]
    public HerdManager myManager;

    // ---------------------------------------------------
    // Perception For Herding
    // ---------------------------------------------------
    [Header("Herd Perception")]
    public float neighborRadius = 20f;
    public float separationDistance = 12f;
    public bool disableHerding = false;

    // ---------------------------------------------------
    // Behavior Weights
    // ---------------------------------------------------
    [Header("Herd Behavior Weights")]
    [Range(0f, 3f)] public float alignmentWeight = 0.3f;
    [Range(0f, 3f)] public float cohesionWeight = 0.3f;
    [Range(0f, 3f)] public float separationWeight = 2.0f;

    // Smooth blending (helps avoid jitter)
    [Range(0f, 1f)] public float keepForwardWeight = 0.4f;
    [Range(0f, 1f)] public float herdFollowWeight = 0.6f;

    // ---------------------------------------------------
    // Debug
    // ---------------------------------------------------
    [HideInInspector]
    public List<HerdMember> nearbyMembers = new List<HerdMember>();


    // -------------------------- Start -----------------------------
    void Start()
    {
        speciesTag = gameObject.tag;

        foreach (var manager in HerdManager.AllManagers)
        {
            if (manager.speciesTag == speciesTag)
            {
                myManager = manager;
                manager.Register(this);
                break;
            }
        }

        if (myManager == null)
        {
            Debug.LogError($"HerdMember on {name} found NO HerdManager for species {speciesTag}");
        }
    }

    void OnDestroy()
    {
        if (myManager != null)
            myManager.Unregister(this);
    }

    // ---------------------- Main Herd Function ----------------------

    public Vector3 GetHerdDirection()
    {

        if (myManager == null) return Vector3.zero;
        if (!myManager.herds.ContainsKey(herdID)) return Vector3.zero;

        var herd = myManager.herds[herdID];
        if (herd == null || herd.Count == 0) return Vector3.zero;

        Vector3 pos = transform.position;
        Vector3 align = Vector3.zero;
        Vector3 cohere = Vector3.zero;
        Vector3 separate = Vector3.zero;
        int count = 0;

        foreach (var other in herd)
        {
            if (other == null) continue; // FIX for destroyed deer
            if (other == this) continue;

            float dist = Vector3.Distance(pos, other.transform.position);
            if (dist > neighborRadius) continue;

            align += other.transform.forward;
            cohere += other.transform.position;

            if (dist < separationDistance)
            {
                separate += (pos - other.transform.position).normalized *
                           (separationDistance - dist);
            }

            count++;
        }

        if (count == 0) return Vector3.zero;

        // Normalize behaviors
        cohere = ((cohere / count) - pos).normalized * cohesionWeight;
        align = align.normalized * alignmentWeight;
        separate *= separationWeight;

        Vector3 raw = cohere + align + separate;

        // ------------------------------------------------------------
        // TERRITORIAL AVOIDANCE — prevent herds merging
        // ------------------------------------------------------------
        raw += GetTerritorialAvoidance();

        raw.y = 0f;

        if (raw.sqrMagnitude < 0.001f)
            return Vector3.zero;

        raw.Normalize();

        // Smooth with forward vector
        Vector3 fwd = transform.forward;
        fwd.y = 0;

        return (fwd * keepForwardWeight + raw * herdFollowWeight).normalized;
    }


    // ------------------------- Territory Avoidance -------------------------

    private Vector3 GetTerritorialAvoidance()
    {
        Vector3 avoid = Vector3.zero;

        foreach (var kv in myManager.herds)
        {
            if (kv.Key == herdID) continue;

            Vector3 center = myManager.GetHerdCenter(kv.Key);
            float dist = Vector3.Distance(transform.position, center);
            float avoidRadius = neighborRadius * 4f;

            if (dist < avoidRadius)
                avoid += (transform.position - center).normalized * (avoidRadius - dist);
        }

        return avoid * 1.8f;
    }

    // ------------------------- Neighbor Tracking -------------------------

    public void UpdateNearby(List<HerdMember> herd)
    {
        if (disableHerding)
        {
            nearbyMembers.Clear();
            return;   //  no neighbors while fleeing
        }
        nearbyMembers.Clear();

        foreach (var other in herd)
        {
            if (other == null) continue;
            if (other == this) continue;

            if (Vector3.Distance(transform.position, other.transform.position) < neighborRadius)
                nearbyMembers.Add(other);
        }
    }

    // ------------------------- Debug Gizmos -------------------------

    void OnDrawGizmos()
    {
        if (herdID < 0) return;

        Color c = GetHerdColor(herdID);
        c.a = 0.35f;

        Gizmos.color = c;
        Gizmos.DrawSphere(transform.position, 1.3f);

#if UNITY_EDITOR
        UnityEditor.Handles.color = GetHerdColor(herdID);
        UnityEditor.Handles.Label(transform.position + Vector3.up * 2f, $"HERD {herdID}");
#endif
    }

    Color GetHerdColor(int id)
    {
        return id switch
        {
            0 => Color.red,
            1 => Color.blue,
            2 => Color.green,
            3 => Color.yellow,
            4 => Color.magenta,
            _ => Color.white,
        };
    }
}
