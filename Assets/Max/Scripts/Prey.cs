using UnityEngine;
using System.Collections;
using ithappy.Animals_FREE;

[RequireComponent(typeof(CreatureMover))]
public class Prey : MonoBehaviour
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

    [Tooltip("How much hunger this prey reduces")]
    [Range(0.1f, 1f)]
    public float nutritionValue = 0.2f;

    [Header("Mating")]
    [Tooltip("How far the chicken can detect potential mates")]
    [Range(5f, 30f)]
    public float mateDetectionRadius = 20f;

    [Tooltip("How close chickens need to be to mate")]
    [Range(0.5f, 3f)]
    public float matingDistance = 2f;

    [Tooltip("How long chickens need to stand together to mate (seconds)")]
    [Range(2f, 10f)]
    public float matingDuration = 3f;

    [Tooltip("Time to wait before mating again (seconds)")]
    [Range(10f, 60f)]
    public float mateCooldown = 30f;

    [Tooltip("Hunger threshold below which chicken will seek mates")]
    [Range(0f, 0.5f)]
    public float matingHungerThreshold = 0.3f;

    [Tooltip("Prefab to spawn as offspring")]
    public GameObject preyPrefab;

    // Status
    [Range(0f, 1f)]
    public float hunger = 0f;

    // Mating Status
    private float timeSinceLastMate = 0f;
    private bool canMate = true;

    // Debug
    [SerializeField] private State currentState = State.Wandering;
    [SerializeField] private Food targetFood;
    [SerializeField] private Prey targetMate;
    [SerializeField] private Vector3 currentMoveDirection;
    [SerializeField] private float timeUntilNewDirection;
    [SerializeField] private float seekingMateTimer;
    
    public Gender gender = Gender.Male;

    private StatsDisplay statsDisplay;
    private CreatureMover m_Mover;
    private PathFollower pathFollower;
    private float eatingTimer;
    private float matingTimer;

    private Vector2 moveAxis;
    private Vector3 lookTarget;
    private bool isRunning;

    [Header("Pathfinding")]
    [Tooltip("How often to recalculate path (seconds)")]
    [Range(0.5f, 5f)]
    public float pathUpdateRate = 1f;
    private float pathUpdateTimer = 0f;

    private enum State
    {
        Wandering,
        SeekingFood,
        Eating,
        SeekingMate,
        Mating,
        Dead
    }

    public enum Gender
    {
        Male,
        Female
    }

    void Awake()
    {
        m_Mover = GetComponent<CreatureMover>();
        statsDisplay = GetComponentInChildren<StatsDisplay>();
        pathFollower = gameObject.AddComponent<PathFollower>();
    }

    void Start()
    {
        statsDisplay.SetGender(gender);
        // Gender is set manually in the Inspector or assigned when spawned as offspring
        StartWandering();
    }

    void Update()
    {
        if (currentState == State.Dead) return;

        hunger += Time.deltaTime / metabolismRate;
        timeSinceLastMate += Time.deltaTime;

        // Update mate availability
        if (!canMate && timeSinceLastMate >= mateCooldown)
        {
            canMate = true;
        }

        UpdateState();
        m_Mover.SetInput(moveAxis, lookTarget, isRunning, false);

        // Check for death
        if (hunger >= 1f)
        {
            EnterDeath();
        }

        statsDisplay.SetHunger(hunger);
        statsDisplay.SetState(currentState.ToString());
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
            case State.SeekingMate:
                HandleSeekingMateState();
                break;
            case State.Mating:
                HandleMatingState();
                break;
        }
    }

    private void HandleWanderingState()
    {
        // Prioritize food if hungry
        if (hunger > matingHungerThreshold)
        {
            Food nearestFood = FindNearestFood();
            if (nearestFood != null)
            {
                StartSeekingFood(nearestFood);
                return;
            }
        }
        // Look for mates if well-fed and able to mate
        else if (canMate)
        {
            Prey targetMate = FindNearestMate();
            if (targetMate != null )
            {
                StartSeekingMate(targetMate);
                return;
            }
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
            return;
        }

        // Use pathfinding to move toward food
        pathUpdateTimer += Time.deltaTime;
        if (pathUpdateTimer >= pathUpdateRate || !pathFollower.hasPath)
        {
            pathUpdateTimer = 0f;
            pathFollower.RequestPath(transform.position, foodPosition);
        }

        if (pathFollower.hasPath && pathFollower.MoveTowardsWaypoint(0.5f))
        {
            Vector3 waypoint = pathFollower.GetCurrentWaypoint();
            Vector3 direction = (waypoint - transform.position).normalized;
            moveAxis = new Vector2(direction.x, direction.z).normalized;
            lookTarget = waypoint;
            isRunning = false;
        }
        else
        {
            // Fallback to direct movement if no path
            moveAxis = new Vector2(0, 1);
            lookTarget = foodPosition;
        }
    }
    
    private void HandleEatingState()
    {
        if (targetFood == null)
        {
            StartWandering();
            return;
        }

        moveAxis = Vector2.zero;
        lookTarget = targetFood.transform.position;
        isRunning = false;

        eatingTimer -= Time.deltaTime;
        if (eatingTimer <= 0f)
        {
            ConsumeFood(targetFood);

            // Look for more food if still hungry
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

    private void HandleSeekingMateState()
    {
        if (!IsMateValid(targetMate))
        {
            StartWandering();
            return;
        }

        // Check if mate is interested in someone else
        if (IsMateInterestedInSomeoneElse(targetMate))
        {
            StartWandering();
            return;
        }

        // Timeout if we've been seeking too long without success
        seekingMateTimer -= Time.deltaTime;
        if (seekingMateTimer <= 0f)
        {
            StartWandering();
            return;
        }

        Vector3 matePosition = targetMate.transform.position;
        float distanceToMate = Vector3.Distance(transform.position, matePosition);

        if (distanceToMate <= matingDistance && IsMutualInterest(targetMate))
        {
            StartMating(targetMate);
            return;
        }

        // Use pathfinding to move toward mate
        pathUpdateTimer += Time.deltaTime;
        if (pathUpdateTimer >= pathUpdateRate || !pathFollower.hasPath)
        {
            pathUpdateTimer = 0f;
            pathFollower.RequestPath(transform.position, matePosition);
        }

        if (pathFollower.hasPath && pathFollower.MoveTowardsWaypoint(0.5f))
        {
            Vector3 waypoint = pathFollower.GetCurrentWaypoint();
            Vector3 direction = (waypoint - transform.position).normalized;
            moveAxis = new Vector2(direction.x, direction.z).normalized;
            lookTarget = waypoint;
            isRunning = false;
        }
        else
        {
            // Fallback to direct movement if no path
            moveAxis = new Vector2(0, 1);
            lookTarget = matePosition;
        }
    }

    private void HandleMatingState()
    {
        if (targetMate == null || targetMate.currentState == State.Dead)
        {
            StartWandering();
            return;
        }

        moveAxis = Vector2.zero;
        lookTarget = targetMate.transform.position;
        isRunning = false;

        matingTimer -= Time.deltaTime;
        if (matingTimer <= 0f)
        {
            // Only one prey spawns offspring to avoid duplicates
            if (GetInstanceID() < targetMate.GetInstanceID())
            {
                SpawnOffspring();
            }

            targetMate = null;
            StartWandering();
        }
    }

    // State Transition Methods
    private void StartWandering()
    {
        currentState = State.Wandering;
        targetFood = null;
        pathFollower.ClearPath();
        ChooseNewWanderDirection();
    }

    private void StartSeekingFood(Food food)
    {
        currentState = State.SeekingFood;
        targetFood = food;
    }

    private void StartEating(Food food)
    {
        currentState = State.Eating;
        targetFood = food;
        eatingTimer = food.timeToEat;
    }

    private void StartSeekingMate(Prey mate)
    {
        currentState = State.SeekingMate;
        targetMate = mate;
        seekingMateTimer = 10f;
    }

    private void StartMating(Prey mate)
    {
        currentState = State.Mating;
        targetMate = mate;
        matingTimer = matingDuration;

        // Mark both as unavailable immediately
        canMate = false;
        timeSinceLastMate = 0f;

        if (mate != null)
        {
            mate.canMate = false;
            mate.timeSinceLastMate = 0f;
        }
    }

    private void EnterDeath()
    {
        currentState = State.Dead;
        targetFood = null;
        targetMate = null;
        moveAxis = Vector2.zero;
        isRunning = false;

        // Debug.Log($"{gameObject.name} died of hunger!");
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
        float randomAngle = Random.Range(0f, 360f) * Mathf.Deg2Rad;
        currentMoveDirection = new Vector3(Mathf.Sin(randomAngle), 0f, Mathf.Cos(randomAngle));
        timeUntilNewDirection = wanderDirectionChangeTime + Random.Range(-1.5f, 1.5f);
    }

    private Prey FindNearestMate()
    {
        Collider[] colliders = Physics.OverlapSphere(transform.position, mateDetectionRadius);

        Prey nearestMate = null;
        float nearestDistance = float.MaxValue;

        foreach (Collider col in colliders)
        {
            Prey otherPrey = col.GetComponent<Prey>();
            if (otherPrey != null && otherPrey != this && otherPrey.canMate &&
                otherPrey.currentState != State.Dead && otherPrey.gender != gender)
            {
                float distance = Vector3.Distance(transform.position, col.transform.position);
                if (distance < nearestDistance)
                {
                    nearestDistance = distance;
                    nearestMate = otherPrey;
                }
            }
        }

        return nearestMate;
    }

    private bool IsMateValid(Prey mate)
    {
        if (mate == null || mate.gender == gender || mate.currentState == State.Dead)
        {
            return false;
        }

        // Allow targeting if mate can mate, OR if they're actively seeking/mating with us
        bool isActivelyEngaged = mate.currentState == State.Mating || mate.currentState == State.SeekingMate;
        return mate.canMate || isActivelyEngaged;
    }

    private bool IsMateInterestedInSomeoneElse(Prey mate)
    {
        return mate.targetMate != null && mate.targetMate != this;
    }

    private bool IsMutualInterest(Prey mate)
    {
        return (mate.currentState == State.SeekingMate || mate.currentState == State.Mating)
               && mate.targetMate == this;
    }

    private void SpawnOffspring()
    {
        if (preyPrefab == null)
        {
            // Debug.LogWarning("No prey prefab assigned for spawning offspring!");
            return;
        }

        // Spawn between the two parents
        Vector3 spawnPosition = (transform.position + targetMate.transform.position) / 2f;
        GameObject offspring = Instantiate(preyPrefab, spawnPosition, Quaternion.identity);

        // Assign random gender to offspring
        Prey offspringPrey = offspring.GetComponent<Prey>();
        if (offspringPrey != null)
        {
            offspringPrey.gender = Random.value > 0.5f ? Gender.Male : Gender.Female;
        }

        // Debug.Log($"{gameObject.name} and {targetMate.gameObject.name} produced offspring!");
    }

    private IEnumerator DeathSequence()
    {
        yield return new WaitForSeconds(2f);
        gameObject.SetActive(false);
    }

    // Visual debugging
    private void OnDrawGizmosSelected()
    {
        Vector3 position = transform.position;

        // Draw food detection radius
        Gizmos.color = new Color(1f, 1f, 0f, 0.3f);
        Gizmos.DrawWireSphere(position, foodDetectionRadius);

        // Draw mate detection radius
        Gizmos.color = new Color(1f, 0f, 1f, 0.3f);
        Gizmos.DrawWireSphere(position, mateDetectionRadius);

        // Draw eating radius
        Gizmos.color = new Color(0f, 1f, 0f, 0.5f);
        Gizmos.DrawWireSphere(position, eatingDistance);

        // Draw mating radius
        Gizmos.color = new Color(1f, 0f, 1f, 0.5f);
        Gizmos.DrawWireSphere(position, matingDistance);

        // Draw target food connection
        if (targetFood != null)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawLine(position, targetFood.transform.position);
        }

        // Draw target mate connection
        if (targetMate != null)
        {
            Gizmos.color = Color.magenta;
            Gizmos.DrawLine(position, targetMate.transform.position);
        }

        // Draw current movement direction
        if (currentState == State.Wandering && Application.isPlaying)
        {
            Gizmos.color = Color.blue;
            Gizmos.DrawRay(position, currentMoveDirection * 3f);
        }
    }
}
