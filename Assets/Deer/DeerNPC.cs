using UnityEngine;
using UnityEngine.AI;

public class DeerNPC : MonoBehaviour
{
    [Header("Wandering Settings")]
    public float wanderRadius = 25f;     // how far from its start point it can roam
    public float idleTime = 3f;          // seconds to wait before moving again
    public float walkSpeedMin = 0.6f;    // minimum walking speed
    public float walkSpeedMax = 1.2f;    // maximum walking speed

    [Header("Flee Settings")]
    public Transform predator;           // assign predator 
    public float fleeRadius = 10f;       // how close before deer flees
    public float runSpeed = 4f;          // fleeing speed
    public float fleeDuration = 3f;      // how long to run before calming down

    private NavMeshAgent agent;
    private Animator anim;
    private Vector3 origin;
    private float idleTimer;
    private bool isFleeing = false;
    private float fleeTimer = 0f;

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        anim = GetComponent<Animator>();
        origin = transform.position;
        idleTimer = Random.Range(0, idleTime);

        // start with calm walk
        agent.speed = Random.Range(walkSpeedMin, walkSpeedMax);
    }

    void Update()
    {
        // Update animation speed based on velocity
        float speed = agent.velocity.magnitude;
        anim.SetFloat("Speed", speed);

        // Flee logic
        if (predator != null)
        {
            float distToPredator = Vector3.Distance(transform.position, predator.position);

            // Start fleeing if too close
            if (!isFleeing && distToPredator < fleeRadius)
            {
                isFleeing = true;
                fleeTimer = 0f;
                agent.speed = runSpeed;  // switch to running speed

                // Run in opposite direction 
                Vector3 away = (transform.position - predator.position).normalized;
                Vector3 fleeTarget = transform.position + away * wanderRadius;
                NavMeshHit hit;
                if (NavMesh.SamplePosition(fleeTarget, out hit, wanderRadius, NavMesh.AllAreas))
                {
                    agent.SetDestination(hit.position);
                }
            }
        }

        // flee movement
        if (isFleeing)
        {
            fleeTimer += Time.deltaTime;

            // Calm down after flee
            if (fleeTimer >= fleeDuration)
            {
                isFleeing = false;
                agent.speed = Random.Range(walkSpeedMin, walkSpeedMax);
            }
            return; 
        }

        // wandering logic
        if (!agent.pathPending && agent.remainingDistance <= agent.stoppingDistance)
        {
            idleTimer += Time.deltaTime;

            if (idleTimer >= idleTime)
            {
                // 30% chance to move, 70% chance to keep idling
                if (Random.value < 0.3f)
                {
                    Vector3 newPos = RandomNavSphere(origin, wanderRadius, -1);
                    agent.SetDestination(newPos);
                }

                // Reset timers and randomize idle duration
                idleTimer = 0f;
                idleTime = Random.Range(2f, 6f);
            }
        }
    }

    // Picks a random valid position within radius
    public static Vector3 RandomNavSphere(Vector3 origin, float dist, int layermask)
    {
        Vector3 randomDirection = Random.insideUnitSphere * dist + origin;
        NavMeshHit navHit;
        NavMesh.SamplePosition(randomDirection, out navHit, dist, layermask);
        return navHit.position;
    }
}
