using UnityEngine;
using System.Collections.Generic;


[RequireComponent(typeof(DeerNPC))]
public class DeerHerdMember : MonoBehaviour
{
    public List<DeerHerdMember> nearbyHerdMembers = new List<DeerHerdMember>();
    [Header("Herd Settings")]
    public float neighborRadius = 18f;     
    public float separationDistance = 5f;  

    public float alignmentWeight = 0.5f;  
    public float cohesionWeight = 0.7f;    
    public float separationWeight = 1.2f;

    public Transform predator;

    void Start()
    {
        if (HerdManager.Instance != null)
            HerdManager.Instance.Register(this);
    }

    void OnDestroy()
    {
        if (HerdManager.Instance != null)
            HerdManager.Instance.Unregister(this);
    }

    public Vector3 GetHerdDirection()
    {
        if (HerdManager.Instance == null) return Vector3.zero;

        List<DeerHerdMember> all = HerdManager.Instance.deer;
        if (all == null || all.Count == 0) return Vector3.zero;

        Vector3 pos = transform.position;
        Vector3 cohesion = Vector3.zero;
        Vector3 alignment = Vector3.zero;
        Vector3 separation = Vector3.zero;

        int count = 0;

        foreach (var other in all)
        {
            if (other == this) continue;

            Vector3 toOther = other.transform.position - pos;
            float dist = toOther.magnitude;
            if (dist > neighborRadius) continue;

            // Cohesion
            cohesion += other.transform.position;

            // Alignment (how much we face the same direction)
            alignment += other.transform.forward;

            // Separation (avoid bumping)
            if (dist < separationDistance)
                separation -= toOther.normalized * (separationDistance - dist);

            count++;
        }

        if (count == 0)
            return Vector3.zero;

        // Compute each component
        cohesion = (cohesion / count - pos).normalized * cohesionWeight;
        alignment = alignment.normalized * alignmentWeight;
        separation = separation * separationWeight;

        // Combine — this is the raw herd direction
        Vector3 raw = cohesion + alignment + separation;

        if (raw.sqrMagnitude < 0.001f)
            return Vector3.zero;

        raw.y = 0f; // flatten
        raw.Normalize();

        // ---- NEW: Natural turning behavior ----
        // Deer usually keep going straight but turn sometimes
        Vector3 forward = transform.forward;
        forward.y = 0f;

        // 55% keep heading, 45% follow herd → feels natural
        Vector3 blended = (forward * 0.55f + raw * 0.45f).normalized;

        return blended;
    }

    public void UpdateNearby(List<DeerHerdMember> all)
    {
        nearbyHerdMembers.Clear();

        foreach (var other in all)
        {
            if (other == this) continue;

            float dist = Vector3.Distance(transform.position, other.transform.position);
            if (dist < neighborRadius)
                nearbyHerdMembers.Add(other);
        }
    }
}
