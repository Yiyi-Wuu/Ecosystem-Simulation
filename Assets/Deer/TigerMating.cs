using UnityEngine;
using System.Collections;

public class TigerMating : MonoBehaviour
{
    [Header("Gender (0 = Female, 1 = Male)")]
    public float gender = 0f;

    [Header("Mating Settings")]
    public float matingRange = 2f;
    public float matingCooldown = 5f;
    public GameObject babyTigerPrefab;

    private float matingTimer = 0f;
    private bool isMating = false;
    private AnimalGrowing growing;

    void Start()
    {
        growing = GetComponent<AnimalGrowing>();
    }

    void Update()
    {
        matingTimer += Time.deltaTime;

        if (!growing.isAdult) return;
        if (gender >= 0.5f) return; // Males don't initiate mating

        TryFindMate();
    }

    void TryFindMate()
    {
        if (matingTimer < matingCooldown || isMating) return;

        TigerMating[] all = FindObjectsOfType<TigerMating>();

        foreach (var other in all)
        {
            if (other == this) continue;
            if (!other.CompareTag(tag)) continue;
            if (!other.growing.isAdult) continue;

            // Check for opposite gender (one < 0.5, one >= 0.5)
            bool thisIsFemale = gender < 0.5f;
            bool otherIsFemale = other.gender < 0.5f;
            if (thisIsFemale == otherIsFemale) continue;

            float dist = Vector3.Distance(transform.position, other.transform.position);
            if (dist <= matingRange)
            {
                StartCoroutine(MateRoutine(other));
                return;
            }
        }
    }

    IEnumerator MateRoutine(TigerMating partner)
    {
        isMating = true;
        matingTimer = 0f;

        var agentA = GetComponent<UnityEngine.AI.NavMeshAgent>();
        var agentB = partner.GetComponent<UnityEngine.AI.NavMeshAgent>();

        if (agentA) agentA.isStopped = true;
        if (agentB) agentB.isStopped = true;

        yield return new WaitForSeconds(1f);

        Vector3 spawnPos = transform.position + new Vector3(1f, 0, 1f);
        GameObject babyTiger = Instantiate(babyTigerPrefab, spawnPos, Quaternion.identity);

        // Set baby gender randomly
        var babyMating = babyTiger.GetComponent<TigerMating>();
        if (babyMating) babyMating.gender = (Random.value < 0.5f) ? 0f : 1f;

        // Set baby as not adult
        var babyGrowing = babyTiger.GetComponent<AnimalGrowing>();
        if (babyGrowing) babyGrowing.isAdult = false;

        if (agentA) agentA.isStopped = false;
        if (agentB) agentB.isStopped = false;

        yield return new WaitForSeconds(0.5f);
        isMating = false;
    }

    void OnDrawGizmos()
    {
        Gizmos.color = Color.magenta;
        Gizmos.DrawWireSphere(transform.position, matingRange);
    }
}
