using UnityEngine;
using UnityEngine.AI;

public class HungerAI : MonoBehaviour
{
    [Header("Dependencies")]
    public HealthComponent health;
    public NavMeshAgent agent;
    public HerdMember herdMember;
    public DeerNPC deerNPC;   // only checked for fleeing

    [Header("Food Search")]
    public string foodTag = "Food";   // ← tag your mushrooms with this
    public float seekRadius = 30f;
    public float eatDistance = 3f;
    public float healthGainOnEat = 50f;

    [Header("Hunger Settings")]
    public float hungerThreshold = 40f;

    private GameObject targetFood = null;

    void Update()
    {
        if (!health || !agent) return;

        // ---------------------------------------
        // 1. FLEEING OVERRIDES EVERYTHING
        // ---------------------------------------
        if (deerNPC != null && deerNPC.isFleeing)
        {
            targetFood = null;
            return;
        }

        // ---------------------------------------
        // 2. If NOT hungry → normal behavior
        // ---------------------------------------
        if (health.currentHealth > hungerThreshold)
        {
            if (herdMember != null)
                herdMember.disableHerding = false;

            targetFood = null;
            return;
        }

        // ---------------------------------------
        // 3. Hungry → disable herding
        // ---------------------------------------
        if (herdMember != null)
            herdMember.disableHerding = true;

        // ---------------------------------------
        // 4. Acquire target food
        // ---------------------------------------
        if (targetFood == null)
            targetFood = FindClosestFood();

        if (targetFood == null)
            return;

        // ---------------------------------------
        // 5. Move toward food
        // ---------------------------------------
        agent.SetDestination(targetFood.transform.position);

        // ---------------------------------------
        // 6. When close → eat food
        // ---------------------------------------
        float dist = Vector3.Distance(transform.position, targetFood.transform.position);
        if (dist < eatDistance)
        {
            EatFood(targetFood);
        }
    }

    // -------------------------------------------------------
    // FINDS ANY FOOD OBJECT IN THE WORLD WITH TAG "Food"
    // -------------------------------------------------------
    GameObject FindClosestFood()
    {
        GameObject[] foods = GameObject.FindGameObjectsWithTag(foodTag);
        if (foods.Length == 0) return null;

        GameObject closest = null;
        float bestDist = Mathf.Infinity;

        foreach (GameObject food in foods)
        {
            if (!food.activeSelf) continue; // skip eaten items

            float d = Vector3.Distance(transform.position, food.transform.position);
            if (d < bestDist && d <= seekRadius)
            {
                bestDist = d;
                closest = food;
            }
        }

        return closest;
    }

    // -------------------------------------------------------
    // EAT FUNCTION
    // -------------------------------------------------------
    void EatFood(GameObject food)
    {
        health.AddHealth(healthGainOnEat);

        // No longer hungry?
        if (health.currentHealth > hungerThreshold)
        {
            if (herdMember != null)
                herdMember.disableHerding = false;
        }

        // Remove food
        food.SetActive(false);

        targetFood = null;
    }
}
