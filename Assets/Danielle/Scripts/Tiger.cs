using UnityEngine;
using ithappy.Animals_FREE;

[RequireComponent(typeof(CreatureMover))]
public class Tiger : MonoBehaviour
{
    [Header("Hunting")]
    [Tooltip("Base detection radius when not hungry")]
    [Range(5f, 50f)]
    public float baseDetectionRadius = 20f;

    [Tooltip("Maximum detection radius multiplier when very hungry")]
    [Range(1f, 5f)]
    public float hungerDetectionMultiplier = 2.5f;

    [Tooltip("How close the tiger needs to be to attack")]
    [Range(0.5f, 5f)]
    public float attackRange = 1.5f;  // Reduced from 2f - must get closer to attack

    [Tooltip("How often the tiger picks a new random wander direction")]
    [Range(2f, 10f)]
    [SerializeField] public float wanderDirectionChangeTime = 20f;

    [Tooltip("How fast the tiger gets hungry (seconds until starvation)")]
    [Range(60f, 300f)]
    public float metabolismRate = 100f;  // Reduced from 120f - gets hungry faster
    
    [Tooltip("How far the tiger can detect food")]
    [Range(5f, 30f)]
    public float foodDetectionRadius = 15f;
    
    [Tooltip("How close the tiger needs to be to eat food")]
    [Range(0.5f, 3f)]
    //same as attack range
    public float eatingDistance = 1.5f;

    [Tooltip("Hunger threshold below which tiger will seek mates (higher = prioritize mating over hunting)")]
    [Range(0f, 0.5f)]
    public float matingHungerThreshold = 0.3f;

    [Tooltip("Hunger threshold above which tiger becomes desperate and hunts more aggressively")]
    [Range(0.5f, 1f)]
    public float desperateHungerThreshold = 0.7f;

    [Header("Mating")]
    [Tooltip("Gender (false = Female, true = Male)")]
    public bool gender = false;

    [Tooltip("How far the tiger can detect potential mates")]
    [Range(5f, 30f)]
    public float mateDetectionRadius = 20f;

    [Tooltip("How close tigers need to be to mate")]
    [Range(0.5f, 10f)]
    public float matingDistance = 4f;

    [Tooltip("How long tigers need to stand together to mate (seconds)")]
    [Range(2f, 10f)]
    public float matingDuration = 3f;

    [Tooltip("Time to wait before mating again (seconds)")]
    [Range(10f, 60f)]
    public float mateCooldown = 30f;

    [Tooltip("Prefab to spawn as offspring")]
    public GameObject tigerPrefab;

    [SerializeField] private State currentState = State.Wandering;
    [SerializeField] private Transform targetPrey;
    [SerializeField] private Tiger targetMate;
    [SerializeField] private Vector3 currentMoveDirection;
    [SerializeField] private float timeUntilNewDirection;
    [SerializeField] private float seekingMateTimer;
    [SerializeField] private float closestMateDistance = float.MaxValue;

    private StatsDisplay statsDisplay;
    private CreatureMover m_Mover;
    private PathFollower pathFollower;
    private Vector2 moveAxis;
    private Vector3 lookTarget;
    private bool isRunning;

    private float baseWalkSpeed = 0.8f;  // Reduced from 1f
    private float baseRunSpeed = 3.2f;  // Reduced from 4f

    [Header("Pathfinding")]
    [Tooltip("How often to recalculate path (seconds)")]
    [Range(0.5f, 5f)]
    public float pathUpdateRate = 1f;
    private float pathUpdateTimer = 0f;

    private float currentRunMultiplier = 0f;
    public float chaseAcceleration = 1.5f;


    private bool isIdle;
    [SerializeField] private float idleTimer = 0f;

    [Range(0f, 1f)]
    public float hunger = 0f;
    private float attackDelay = 1f;
    private float attackTimer = 0f;

    private float timeSinceLastMate = 0f;
    private bool canMate = true;
    private float matingTimer = 0f;
    private float statusLogTimer = 0f;

    private enum State
    {
        Wandering,
        Hunting,
        Chasing,
        Attacking,
        SeekingMate,
        Mating
    }

    private void Awake()
    {
        m_Mover = GetComponent<CreatureMover>();
        statsDisplay = GetComponentInChildren<StatsDisplay>();
        pathFollower = gameObject.AddComponent<PathFollower>();
    }

    private void Start()
    {
        Prey.Gender g = gender ? Prey.Gender.Male : Prey.Gender.Female;
        statsDisplay.SetGender(g);

        float geneticVariation = Random.Range(0.8f, 1.25f);
        baseWalkSpeed *= geneticVariation;
        baseRunSpeed *= geneticVariation;

        m_Mover.SetMoveSpeeds(baseWalkSpeed, baseRunSpeed);
        StartWandering();
    }

    private void Update()
    {
        hunger += Time.deltaTime / metabolismRate;
        timeSinceLastMate += Time.deltaTime;

        // Update mate availability
        if (!canMate && timeSinceLastMate >= mateCooldown)
        {
            canMate = true;
            // Debug.Log($"[{name}] Mate cooldown complete, now available to mate");
        }

        // Periodic status log every 5 seconds
        statusLogTimer += Time.deltaTime;
        if (statusLogTimer >= 5f)
        {
            statusLogTimer = 0f;
            string genderStr = gender ? "Male" : "Female";
            // Debug.Log($"[{name}] STATUS - State: {currentState}, Gender: {genderStr}, Hunger: {hunger:F2}, CanMate: {canMate}");
        }

        switch (currentState)
        {
            case State.Wandering: HandleWandering(); break;
            case State.Hunting: HandleHunting(); break;
            case State.Chasing: HandleChasing(); break;
            case State.Attacking: HandleAttacking(); break;
            case State.SeekingMate: HandleSeekingMate(); break;
            case State.Mating: HandleMating(); break;
        }

        m_Mover.SetInput(moveAxis, lookTarget, isRunning, false);

        statsDisplay.SetHunger(hunger);
        statsDisplay.SetState(currentState.ToString());
    }

    private void HandleWandering()
    {
        if (isIdle)
        {
            moveAxis = Vector2.zero;
            lookTarget = transform.position;
            isRunning = false;

            idleTimer -= Time.deltaTime;
            if (idleTimer <= 0f)
                isIdle = false;

            return;
        }

        // Always look for prey first, prioritizing it more when hungry
        Transform prey = FindClosestPrey();

        // If hungry (above mating threshold) or found prey nearby, hunt
        if (hunger > matingHungerThreshold)
        {
            if (prey != null)
            {
                StartHunting(prey);
                return;
            }
        }
        // Even when not very hungry, if prey is very close, hunt it
        else if (prey != null && Vector3.Distance(transform.position, prey.position) < baseDetectionRadius * 0.5f)
        {
            StartHunting(prey);
            return;
        }

        // Look for mates if well-fed and able to mate
        if (hunger <= matingHungerThreshold && canMate && !gender) // Only females initiate mating
        {
            // Debug.Log($"[{name}] Female tiger looking for mate. Hunger: {hunger:F2}, CanMate: {canMate}");
            Tiger mate = FindNearestMate();
            if (mate != null)
            {
                // Debug.Log($"[{name}] Found mate: {mate.name}");
                StartSeekingMate(mate);
                return;
            }
            else
            {
                // Debug.Log($"[{name}] No mate found within range {mateDetectionRadius}");
            }
        }
        else if (!gender && !canMate)
        {
            // Debug.Log($"[{name}] Female on mating cooldown. Time since last mate: {timeSinceLastMate:F2}/{mateCooldown}");
        }

        // Vector3 rayOrigin = transform.position + Vector3.up * 0.5f;

        // if (Physics.Raycast(rayOrigin, currentMoveDirection, out RaycastHit hit, 2f))
        // {
        //     bool isTerrain = hit.collider is TerrainCollider;

        //     // If terrain is too steep or we hit an obstacle, turn away
        //     if (isTerrain && Vector3.Dot(hit.normal, Vector3.up) < 0.3f || !isTerrain)
        //     {
        //         // Vector3 avoidDir = Vector3.Cross(hit.normal, Vector3.up).normalized;
        //         // float turnSign = Random.value < 0.5f ? -1f : 1f;
        //         // currentMoveDirection = Quaternion.Euler(0, 120f * turnSign * Time.deltaTime, 0) * currentMoveDirection;
        //         // // Debug.Log("obstacle hit");
        //         ChooseNewWanderDirection();
        //     }
        // }

        Vector3 eye = transform.position + Vector3.up * 0.8f;
        Vector3 forward = currentMoveDirection.normalized;

        // checking for obstacles (forward ray)
        if (Physics.Raycast(eye, forward, out RaycastHit obstacleHit, 1.5f))
        {
            if (!obstacleHit.collider.CompareTag("Player")) // ignore player
            {
                ChooseNewWanderDirection();
                return;
            }
        }


        moveAxis = new Vector2(currentMoveDirection.x, currentMoveDirection.z).normalized;
        lookTarget = transform.position + currentMoveDirection;
        isRunning = false;

        timeUntilNewDirection -= Time.deltaTime;
        if (timeUntilNewDirection <= 0f)
            ChooseNewWanderDirection();
    }

    private void HandleHunting()
    {
        if (targetPrey == null)
        {
            StartWandering();
            return;
        }

        Vector3 preyPos = targetPrey.position;
        float distance = Vector3.Distance(transform.position, preyPos);

        if (distance <= attackRange)
        {
            StartAttacking(targetPrey);
            return;
        }

        // More aggressive chasing when desperate
        float chaseThreshold = hunger > desperateHungerThreshold ? GetCurrentDetectionRadius() * 0.75f : GetCurrentDetectionRadius() * 0.5f;
        if (distance < chaseThreshold)
        {
            StartChasing(targetPrey);
            return;
        }

        // Use pathfinding to walk toward prey
        pathUpdateTimer += Time.deltaTime;
        if (pathUpdateTimer >= pathUpdateRate || !pathFollower.hasPath)
        {
            pathUpdateTimer = 0f;
            pathFollower.RequestPath(transform.position, preyPos);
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
            if (distance > attackRange * 1.5f)
            {
                moveAxis = new Vector2(0, 1);
                lookTarget = preyPos;
                isRunning = false;
            }
            else
            {
                moveAxis = Vector2.zero;
                lookTarget = preyPos;
                isRunning = false;
            }
        }
    }

    private void HandleChasing()
    {
        if (targetPrey == null)
        {
            StartWandering();
            return;
        }

        Vector3 preyPos = targetPrey.position;
        float distance = Vector3.Distance(transform.position, preyPos);

        if (distance <= attackRange)
        {
            StartAttacking(targetPrey);
            return;
        }

        currentRunMultiplier = Mathf.MoveTowards(
            currentRunMultiplier,
            1f,
            chaseAcceleration * Time.deltaTime
        );

        float modifiedRunSpeed = baseRunSpeed * (1f + currentRunMultiplier);
        m_Mover.SetMoveSpeeds(baseWalkSpeed, modifiedRunSpeed);

        // Use pathfinding to chase prey
        pathUpdateTimer += Time.deltaTime;
        if (pathUpdateTimer >= pathUpdateRate || !pathFollower.hasPath)
        {
            pathUpdateTimer = 0f;
            pathFollower.RequestPath(transform.position, preyPos);
        }

        if (pathFollower.hasPath && pathFollower.MoveTowardsWaypoint(0.5f))
        {
            Vector3 waypoint = pathFollower.GetCurrentWaypoint();
            Vector3 direction = (waypoint - transform.position).normalized;
            moveAxis = new Vector2(direction.x, direction.z).normalized;
            lookTarget = waypoint;
            isRunning = true;
        }
        else
        {
            // Fallback to direct movement if no path
            moveAxis = new Vector2(0, 1);
            lookTarget = preyPos;
            isRunning = true;
        }
    }

    private void HandleAttacking()
    {
        if (targetPrey == null)
        {
            StartWandering();
            return;
        }

        moveAxis = Vector2.zero;
        lookTarget = targetPrey.position;
        isRunning = false;

         attackTimer += Time.deltaTime;
        if (attackTimer < attackDelay)
            return;

        attackTimer = 0f;

        // Simple "attack" effect: destroy prey
        Prey prey = targetPrey.GetComponent<Prey>();
        if (prey != null)
        {
            // Tigers get less nutrition from prey (70% of original value)
            hunger -= prey.nutritionValue * 0.7f;
        }
        hunger = Mathf.Clamp01(hunger);
        Destroy(targetPrey.gameObject);
        targetPrey = null;

        // Resume wandering
        StartWandering();
    }

    private void StartWandering()
    {
        currentState = State.Wandering;
        targetPrey = null;
        targetMate = null;
        pathFollower.ClearPath();
        ChooseNewWanderDirection();
    }

    private void StartHunting(Transform prey)
    {
        currentState = State.Hunting;
        targetPrey = prey;
    }

    private void StartChasing(Transform prey)
    {
        currentState = State.Chasing;
        targetPrey = prey;
    }

    private void StartAttacking(Transform prey)
    {
        currentState = State.Attacking;
        targetPrey = prey;
    }


    private void ChooseNewWanderDirection()
    {

        if (Random.value < 0.25f)
        {
            isIdle = true;
            idleTimer = Random.Range(2f, 5f);
            currentMoveDirection = Vector3.zero;
            return;
        }

        float randomAngle = Random.Range(0f, 360f) * Mathf.Deg2Rad;
        currentMoveDirection = new Vector3(Mathf.Sin(randomAngle), 0f, Mathf.Cos(randomAngle));
        timeUntilNewDirection = wanderDirectionChangeTime + Random.Range(-1.5f, 1.5f);
    }

    private Transform FindClosestPrey()
    {
        // Calculate detection radius based on hunger
        // Hungrier tigers search farther
        float currentDetectionRadius = baseDetectionRadius;
        if (hunger > matingHungerThreshold)
        {
            // Scale from base to max based on hunger level
            float hungerFactor = (hunger - matingHungerThreshold) / (1f - matingHungerThreshold);
            currentDetectionRadius = baseDetectionRadius * Mathf.Lerp(1f, hungerDetectionMultiplier, hungerFactor);
        }

        Collider[] hits = Physics.OverlapSphere(transform.position, currentDetectionRadius);
        Transform closest = null;
        float closestDist = float.MaxValue;

        foreach (var hit in hits)
        {
            if (hit.CompareTag("Prey") || hit.CompareTag("Deer"))
            {
                float dist = Vector3.Distance(transform.position, hit.transform.position);
                if (dist < closestDist)
                {
                    closestDist = dist;
                    closest = hit.transform;
                }
            }
        }

        return closest;
    }

    private float GetCurrentDetectionRadius()
    {
        if (hunger > matingHungerThreshold)
        {
            float hungerFactor = (hunger - matingHungerThreshold) / (1f - matingHungerThreshold);
            return baseDetectionRadius * Mathf.Lerp(1f, hungerDetectionMultiplier, hungerFactor);
        }
        return baseDetectionRadius;
    }

    private void HandleSeekingMate()
    {
        // Debug.Log($"[{name}] HandleSeekingMate - Target: {(targetMate != null ? targetMate.name : "null")}");

        if (!IsMateValid(targetMate))
        {
            // Debug.Log($"[{name}] Mate no longer valid, returning to wandering");
            StartWandering();
            return;
        }

        // Check if mate is interested in someone else
        if (IsMateInterestedInSomeoneElse(targetMate))
        {
            // Debug.Log($"[{name}] Mate interested in someone else, returning to wandering");
            StartWandering();
            return;
        }

        // Timeout if we've been seeking too long without success
        seekingMateTimer -= Time.deltaTime;
        if (seekingMateTimer <= 0f)
        {
            // Debug.LogWarning($"[{name}] SEEKING MATE TIMED OUT! Closest distance achieved: {closestMateDistance:F2}, Needed: {matingDistance}. Consider increasing matingDistance in Inspector!");
            StartWandering();
            return;
        }

        Vector3 matePosition = targetMate.transform.position;
        float distanceToMate = Vector3.Distance(transform.position, matePosition);

        // Track closest distance achieved
        if (distanceToMate < closestMateDistance)
        {
            closestMateDistance = distanceToMate;
            // Debug.Log($"[{name}] NEW CLOSEST DISTANCE TO MATE: {closestMateDistance:F2} units");
        }

        // For tigers: female seeks, male accepts when approached
        // Check if mate is available and close enough
        bool mateCanMate = targetMate.canMate;
        bool mateNotMating = targetMate.currentState != State.Mating;
        bool mateIsAvailable = mateCanMate && mateNotMating;
        bool closeEnough = distanceToMate <= matingDistance;

        // Debug.Log($"[{name}] Distance: {distanceToMate:F2}/{matingDistance} (close enough: {closeEnough}), Closest ever: {closestMateDistance:F2}, Mate.canMate: {mateCanMate}, Mate.state: {targetMate.currentState} (not mating: {mateNotMating}), Available: {mateIsAvailable}, Timer: {seekingMateTimer:F1}s");

        if (closeEnough && mateIsAvailable)
        {
            // Debug.Log($"[{name}] Close enough to mate! Initiating mating with {targetMate.name}");

            // Both tigers need to enter Mating state
            // Female (this) enters mating
            StartMating(targetMate);

            // Male (targetMate) also enters mating - call StartMating on them too
            if (targetMate.currentState != State.Mating)
            {
                // Debug.Log($"[{name}] Also calling StartMating for {targetMate.name}");
                targetMate.StartMating(this);
            }
        }
        else if (distanceToMate > matingDistance * 1.2f) // Move toward mate if far enough
        {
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
                // Fallback to direct movement
                moveAxis = new Vector2(0, 1);
                lookTarget = matePosition;
                isRunning = false;
            }
        }
        else // Close but not quite at mating distance - stop and wait
        {
            // Debug.Log($"[{name}] WAITING for mate (within buffer zone)");
            moveAxis = Vector2.zero;
            lookTarget = matePosition;
            isRunning = false;
        }
    }

    private void HandleMating()
    {
        // Debug.Log($"[{name}] HandleMating - Timer: {matingTimer:F2}/{matingDuration}");

        if (targetMate == null)
        {
            // Debug.Log($"[{name}] Mate is null during mating, returning to wandering");
            StartWandering();
            return;
        }

        moveAxis = Vector2.zero;
        lookTarget = targetMate.transform.position;
        isRunning = false;

        matingTimer -= Time.deltaTime;
        if (matingTimer <= 0f)
        {
            // Debug.Log($"[{name}] Mating complete! My ID: {GetInstanceID()}, Partner ID: {targetMate.GetInstanceID()}");

            // Only one tiger spawns offspring to avoid duplicates
            if (GetInstanceID() < targetMate.GetInstanceID())
            {
                // Debug.Log($"[{name}] I will spawn the offspring");
                SpawnOffspring();
            }
            else
            {
                // Debug.Log($"[{name}] Partner will spawn the offspring");
            }

            targetMate = null;
            StartWandering();
        }
    }

    private void StartSeekingMate(Tiger mate)
    {
        // Debug.Log($"[{name}] STARTING TO SEEK MATE: {mate.name}, Distance: {Vector3.Distance(transform.position, mate.transform.position):F2}");
        currentState = State.SeekingMate;
        targetMate = mate;
        seekingMateTimer = 20f; // Increased from 10 to give more time
        closestMateDistance = float.MaxValue; // Reset closest distance tracker
    }

    public void StartMating(Tiger mate)
    {
        // Debug.Log($"[{name}] STARTING MATING WITH: {mate.name}");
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

    private Tiger FindNearestMate()
    {
        Collider[] colliders = Physics.OverlapSphere(transform.position, mateDetectionRadius);
        // Debug.Log($"[{name}] FindNearestMate: Found {colliders.Length} colliders in range");

        Tiger nearestMate = null;
        float nearestDistance = float.MaxValue;
        int tigersFound = 0;
        int sameGenderCount = 0;
        int unavailableCount = 0;

        foreach (Collider col in colliders)
        {
            Tiger otherTiger = col.GetComponent<Tiger>();
            if (otherTiger != null && otherTiger != this)
            {
                tigersFound++;
                // Debug.Log($"[{name}] Found tiger: {otherTiger.name}, Gender: {otherTiger.gender}, CanMate: {otherTiger.canMate}");

                if (!otherTiger.canMate)
                {
                    unavailableCount++;
                    // Debug.Log($"[{name}] Tiger {otherTiger.name} is not available to mate");
                    continue;
                }

                // Check for opposite gender (one < 0.5, one >= 0.5)
                bool thisIsFemale = !gender;
                bool otherIsFemale = !otherTiger.gender;
                if (thisIsFemale == otherIsFemale)
                {
                    sameGenderCount++;
                    // Debug.Log($"[{name}] Tiger {otherTiger.name} is same gender (this: {gender}, other: {otherTiger.gender})");
                    continue;
                }

                float distance = Vector3.Distance(transform.position, col.transform.position);
                // Debug.Log($"[{name}] Tiger {otherTiger.name} is opposite gender and available! Distance: {distance:F2}");
                if (distance < nearestDistance)
                {
                    nearestDistance = distance;
                    nearestMate = otherTiger;
                }
            }
        }

        // Debug.Log($"[{name}] Mate search summary - Total tigers: {tigersFound}, Same gender: {sameGenderCount}, Unavailable: {unavailableCount}, Result: {(nearestMate != null ? nearestMate.name : "None")}");
        return nearestMate;
    }

    private bool IsMateValid(Tiger mate)
    {
        if (mate == null) return false;

        // Check for opposite gender
        bool thisIsFemale = !gender;
        bool otherIsFemale = !mate.gender;
        if (thisIsFemale == otherIsFemale) return false;

        // Allow targeting if mate can mate, OR if they're actively seeking/mating with us
        bool isActivelyEngaged = mate.currentState == State.Mating || mate.currentState == State.SeekingMate;
        return mate.canMate || isActivelyEngaged;
    }

    private bool IsMateInterestedInSomeoneElse(Tiger mate)
    {
        return mate.targetMate != null && mate.targetMate != this;
    }

    private bool IsMutualInterest(Tiger mate)
    {
        return (mate.currentState == State.SeekingMate || mate.currentState == State.Mating)
               && mate.targetMate == this;
    }

    private void SpawnOffspring()
    {
        // Debug.Log($"[{name}] SpawnOffspring() called!");

        if (tigerPrefab == null)
        {
            // Debug.LogError($"[{name}] CANNOT SPAWN OFFSPRING - tigerPrefab is NULL! Please assign a tiger prefab in the Inspector.");
            return;
        }

        // Spawn between the two parents
        Vector3 spawnPosition = (transform.position + targetMate.transform.position) / 2f;
        // Debug.Log($"[{name}] Spawning baby at position: {spawnPosition}");

        GameObject offspring = Instantiate(tigerPrefab, spawnPosition, Quaternion.identity);
        // Debug.Log($"[{name}] Baby instantiated: {offspring.name}");

        // Assign random gender to offspring
        Tiger offspringTiger = offspring.GetComponent<Tiger>();
        if (offspringTiger != null)
        {
            offspringTiger.gender = Random.value > 0.5f ? true : false;
            // Debug.Log($"[{name}] Baby gender set to: {(offspringTiger.gender ? "Male" : "Female")} ({offspringTiger.gender})");
        }
        else
        {
            // Debug.LogWarning($"[{name}] Baby doesn't have Tiger component!");
        }

        // Set baby as not adult
        var babyGrowing = offspring.GetComponent<AnimalGrowing>();
        if (babyGrowing)
        {
            babyGrowing.isAdult = false;
            // Debug.Log($"[{name}] Baby set to not adult");
        }
        else
        {
            // Debug.LogWarning($"[{name}] Baby doesn't have AnimalGrowing component!");
        }

        // Debug.Log($"[{name}] SUCCESS! {gameObject.name} and {targetMate.gameObject.name} produced offspring at {spawnPosition}!");
    }

    private void OnDrawGizmosSelected()
    {
        Vector3 pos = transform.position;

        // Draw current detection radius based on hunger
        float currentRadius = Application.isPlaying ? GetCurrentDetectionRadius() : baseDetectionRadius;
        Gizmos.color = hunger > desperateHungerThreshold ? Color.red : Color.yellow;
        Gizmos.DrawWireSphere(pos, currentRadius);

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(pos, attackRange);

        // Draw mate detection radius
        Gizmos.color = new Color(1f, 0f, 1f, 0.3f);
        Gizmos.DrawWireSphere(pos, mateDetectionRadius);

        // Draw mating distance
        Gizmos.color = new Color(1f, 0.4f, 0.8f, 0.5f);
        Gizmos.DrawWireSphere(pos, matingDistance);

        if (targetPrey != null)
        {
            Gizmos.color = Color.magenta;
            Gizmos.DrawLine(pos, targetPrey.position);
        }

        // Draw target mate connection
        if (targetMate != null)
        {
            Gizmos.color = Color.magenta;
            Gizmos.DrawLine(pos, targetMate.transform.position);
        }

        if (currentState == State.Wandering)
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawRay(pos, currentMoveDirection * 3f);
        }
    }
}