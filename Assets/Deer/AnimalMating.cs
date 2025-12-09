using UnityEngine;
using System.Collections;

public class AnimalMating : MonoBehaviour
{
    [Header("Species Tag (must match other deer)")]
    //public string speciesTag = "Deer";

    [Header("Mating Settings")]
    public float matingRange = 2f;
    public float matingCooldown = 5f;
    public GameObject babyPrefab;

    private float matingTimer = 0f;
    private bool isMating = false;

    private AnimalGender gender;
    private AnimalGrowing growing;

    void Start()
    {
        gender = GetComponent<AnimalGender>();
        growing = GetComponent<AnimalGrowing>();
    }

    void Update()
    {
        var deer = GetComponent<DeerNPC>();
        if (deer != null && deer.isFleeing)
            return;
        matingTimer += Time.deltaTime;

        // Babies and males do NOT initiate mating
        if (!growing.isAdult) return;
        if (gender.gender == Gender.Male) return;

        // Females do mate scanning
        TryFindMate();
    }

    void TryFindMate()
    {


        // Not ready? Cooldown active.
        if (matingTimer < matingCooldown)
        {
            //Debug.Log($"{name}: ? Cooldown active ({matingTimer:F2}/{matingCooldown})");
            return;
        }

        // Already mating? Ignore until finished.
        if (isMating) return;

        AnimalMating[] all = FindObjectsOfType<AnimalMating>();

        foreach (var other in all)
        {
            if (other == this) continue;

            // Check species
            if (!other.CompareTag(tag)) continue;

            // Other must be adult
            if (!other.growing.isAdult) continue;

            // Other must be opposite gender
            if (other.gender.gender == this.gender.gender) continue;

            // Distance
            float dist = Vector3.Distance(transform.position, other.transform.position);
            // Debug.Log($"{name} sees {other.name} at distance {dist:F2}");
            // If either deer is fleeing skip mating
            var otherDeer = other.GetComponent<DeerNPC>();
            if (otherDeer != null && otherDeer.isFleeing)
                continue;
            var deer = GetComponent<DeerNPC>();
            if (deer != null && deer.isFleeing)
                return;

            if (dist <= matingRange)
            {
                // Debug.Log($"?? {name} FOUND MATE: {other.name}");
                StartCoroutine(MateRoutine(other));
                return;
            }
        }
    }

    IEnumerator MateRoutine(AnimalMating partner)
    {
        isMating = true;
        matingTimer = 0f;

        var deerA = GetComponent<DeerNPC>();
        var deerB = partner.GetComponent<DeerNPC>();

        if (deerA) deerA.enabled = false;
        if (deerB) deerB.enabled = false;

        // Debug.Log($"?? {name} mating with {partner.name} ...");

        yield return new WaitForSeconds(1f); // small pause for realism

        // Mom is THIS deer (because only females call MateRoutine)
        Vector3 spawnPos = transform.position + new Vector3(1f, 0, 1f);
        GameObject baby = Instantiate(babyPrefab, spawnPos, Quaternion.identity);
        var babyGender = baby.GetComponent<AnimalGender>();
        if (babyGender != null)
        {
            babyGender.gender = (Random.value < 0.5f) ? Gender.Male : Gender.Female;
        }

      

        // Setup baby growing
        var grow = baby.GetComponent<AnimalGrowing>();
        if (grow != null)
        {
            grow.isAdult = false;
        }

        // Debug.Log($"?? BABY SPAWNED at {spawnPos}");

        if (deerA) deerA.enabled = true;
        if (deerB) deerB.enabled = true;

        yield return new WaitForSeconds(0.5f);
        isMating = false;
    }

    void OnDrawGizmos()
    {
        Gizmos.color = Color.magenta;
        Gizmos.DrawWireSphere(transform.position, matingRange);
    }
}
