using UnityEngine;
using System.Collections;
using ithappy.Animals_FREE;

[RequireComponent(typeof(CreatureMover))]
public class Chicken : MonoBehaviour
{
    // Genes
    [Tooltip("How fast the chicken gets hungry (seconds until starvation)")]
    [Range(60f, 300f)]
    public float metabolismRate = 120f;

    [Tooltip("How often the chicken changes wander direction")]
    [Range(2f, 10f)]
    public float wanderDirectionChangeTime = 4f;
    
    [Tooltip("How far the chicken can detect food")]
    [Range(5f, 30f)]
    public float foodDetectionRadius = 15f;
    
    [Tooltip("How close the chicken needs to be to eat food")]
    [Range(0.5f, 3f)]
    public float eatingDistance = 1.5f;

    // Status
    [Range(0f, 1f)]
    public float hunger = 0f;

    // Debug
    [SerializeField] private State currentState = State.Wandering;
    [SerializeField] private Food targetFood;
    [SerializeField] private Vector3 currentMoveDirection;
    [SerializeField] private float timeUntilNewDirection;

    private CreatureMover m_Mover;
    private float eatingTimer;

    private Vector2 moveAxis;
    private Vector3 lookTarget;
    private bool isRunning;

    private enum State
    {
        Wandering,
        SeekingFood,
        Eating,
        Dead
    }

    private void Awake()
    {
        m_Mover = GetComponent<CreatureMover>();
    }

    private void Start()
    {
        StartWandering();
    }

    void Update()
    {
        if (currentState == State.Dead) return;
        
        hunger += Time.deltaTime / metabolismRate;
        UpdateState();
        m_Mover.SetInput(moveAxis, lookTarget, isRunning, false);
        
        // Check for death
        if (hunger >= 1f)
        {
            EnterDeath();
        }
    }

    private void UpdateState()
    {
        switch (currentState)
        {
            case State.Wandering:
                HandleWanderingState();
                break;
            case State.SeekingFood:
                HandleSeekingFoodState();
                break;
            case State.Eating:
                HandleEatingState();
                break;
        }
    }

    private void HandleWanderingState()
    {
        Food nearestFood = FindNearestFood();
        if (nearestFood != null)
        {
            StartSeekingFood(nearestFood);
            return;
        }
        
        moveAxis = new Vector2(currentMoveDirection.x, currentMoveDirection.z).normalized;
        lookTarget = transform.position + currentMoveDirection;
        isRunning = false;
        
        timeUntilNewDirection -= Time.deltaTime;
        if (timeUntilNewDirection <= 0f)
        {
            ChooseNewWanderDirection();
        }
    }

    private void HandleSeekingFoodState()
    {
        if (targetFood == null)
        {
            StartWandering();
            return;
        }
        
        Vector3 foodPosition = targetFood.transform.position;
        float distanceToFood = Vector3.Distance(transform.position, foodPosition);
        
        if (distanceToFood <= eatingDistance)
        {
            StartEating(targetFood);
        }
        
        moveAxis = new Vector2(0, 1);
        lookTarget = foodPosition; // Look at the food
    }
    
    private void HandleEatingState()
    {
        if (targetFood == null)
        {
            StartWandering();
            return;
        }
        
        // Stop moving while eating
        moveAxis = Vector2.zero;
        lookTarget = targetFood.transform.position; // Look at the food while eating
        isRunning = false;
        
        // Eat after a delay
        eatingTimer -= Time.deltaTime;
        if (eatingTimer <= 0f)
        {
            ConsumeFood(targetFood);
            
            // Look for more food nearby or return to wandering
            Food nextFood = FindNearestFood();
            if (nextFood != null && hunger > 0.1f)
            {
                StartSeekingFood(nextFood);
            }
            else
            {
                StartWandering();
            }
        }
    }

    // State Transition Methods
    private void StartWandering()
    {
        currentState = State.Wandering;
        targetFood = null;
        ChooseNewWanderDirection();
    }

    private void StartSeekingFood(Food food)
    {
        currentState = State.SeekingFood;
        targetFood = food;
        // Could play alert animation or sound here
    }

    private void StartEating(Food food)
    {
        currentState = State.Eating;
        targetFood = food;
        eatingTimer = food.timeToEat;
        // Could trigger eating animation here
    }

    private void EnterDeath()
    {
        currentState = State.Dead;
        targetFood = null;
        moveAxis = Vector2.zero;
        isRunning = false;
        
        Debug.Log($"{gameObject.name} died of hunger!");
        
        // Could trigger death animation here
        StartCoroutine(DeathSequence());
    }

    // Helper Methods
    private Food FindNearestFood()
    {
        Collider[] colliders = Physics.OverlapSphere(transform.position, foodDetectionRadius);
        
        Food nearestFood = null;
        float nearestDistance = float.MaxValue;
        
        foreach (Collider col in colliders)
        {
            Food food = col.GetComponent<Food>();
            if (food != null)
            {
                float distance = Vector3.Distance(transform.position, col.transform.position);
                if (distance < nearestDistance)
                {
                    nearestDistance = distance;
                    nearestFood = food;
                }
            }
        }
        
        return nearestFood;
    }
    
    private void ConsumeFood(Food food)
    {

        hunger -= food.nutritionValue;
        hunger = Mathf.Clamp01(hunger);
        Destroy(food.gameObject);
    }
    
    private void ChooseNewWanderDirection()
    {
        // Pick a random direction on the horizontal plane
        float randomAngle = Random.Range(0f, 360f) * Mathf.Deg2Rad;
        currentMoveDirection = new Vector3(Mathf.Sin(randomAngle), 0f, Mathf.Cos(randomAngle));
        
        timeUntilNewDirection = wanderDirectionChangeTime + Random.Range(-1.5f, 1.5f);
    }
    
    private IEnumerator DeathSequence()
    {
        // Wait a bit for any death animation
        yield return new WaitForSeconds(2f);
        
        // Then destroy or disable
        gameObject.SetActive(false);
    }

    // Visual debugging
    private void OnDrawGizmosSelected()
    {   
        Vector3 position = transform.position;
        
        // Draw food detection radius
        Gizmos.color = new Color(1f, 1f, 0f, 0.3f);
        Gizmos.DrawWireSphere(position, foodDetectionRadius);
        
        // Draw eating radius
        Gizmos.color = new Color(0f, 1f, 0f, 0.5f);
        Gizmos.DrawWireSphere(position, eatingDistance);
        
        // Draw target food connection
        if (targetFood != null)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawLine(position, targetFood.transform.position);
        }
        
        // Draw current movement direction
        if (currentState == State.Wandering && Application.isPlaying)
        {
            Gizmos.color = Color.blue;
            Gizmos.DrawRay(position, currentMoveDirection * 3f);
        }
        
        // Draw hunger bar above chicken
        if (Application.isPlaying)
        {
            Vector3 barPos = position + Vector3.up * 2f;
            Gizmos.color = Color.Lerp(Color.green, Color.red, hunger);
            Gizmos.DrawCube(barPos, new Vector3(hunger, 0.1f, 0.1f));
        }
    }
}
