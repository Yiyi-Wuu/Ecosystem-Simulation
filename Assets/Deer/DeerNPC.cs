using UnityEngine;
using UnityEngine.AI;

public class DeerNPC : MonoBehaviour
{
    [Header("Wandering Settings")]
    public float wanderRadius = 25f;
    public float idleTime = 3f;
    public float walkSpeedMin = 0.3f;
    public float walkSpeedMax = 0.8f;

    [Header("Flee Settings")]
    public Transform predator;
    public float fleeRadius = 10f;
    public float runSpeed = 7f;
    public float fleeDuration = 3f;

    private NavMeshAgent agent;
    private Animator anim;
    private Vector3 origin;
    private float idleTimer;
    private bool isFleeing = false;
    private float fleeTimer = 0f;

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        agent.acceleration = 2f;
        agent.angularSpeed = 80f;

        anim = GetComponent<Animator>();
        origin = transform.position;
        idleTimer = Random.Range(0, idleTime);

        // Auto-detect predator using the Tiger tag
        if (predator == null)
        {
            GameObject t = GameObject.FindGameObjectWithTag("Tiger");
            if (t != null) predator = t.transform;
        }

        // Start walking slowly
        agent.speed = Random.Range(walkSpeedMin, walkSpeedMax);
    }

    void Update()
    {
        // Driving BlendTree (normalized)
        float speed = agent.velocity.magnitude;
        anim.SetFloat("Speed", speed / agent.speed);

        // Sync animation playback to movement speed (fixes sliding)
        float animFootSpeed = 0.8f;
        if (isFleeing)
        {
            anim.speed = 1f;    // run animation plays at normal pace
        }
        else
        {
            anim.speed = Mathf.Max(0.1f, speed / animFootSpeed);
        }

        // -------------------------------------
        //           FLEEING LOGIC
        // -------------------------------------
        if (predator != null)
        {
            float dist = Vector3.Distance(transform.position, predator.position);

            if (dist < fleeRadius)
            {
                isFleeing = true;
                fleeTimer = 0f;

                // Instant reaction settings
                agent.acceleration = 25f;    // fast acceleration
                agent.angularSpeed = 600f;   // turn instantly
                agent.speed = runSpeed;      // max run speed

                anim.SetBool("IsRunning", true);

                // Compute flee direction
                Vector3 away = (transform.position - predator.position).normalized;
                Vector3 fleeTarget = transform.position + away * wanderRadius;

                NavMeshHit hit;
                if (NavMesh.SamplePosition(fleeTarget, out hit, wanderRadius, NavMesh.AllAreas))
                {
                    agent.SetDestination(hit.position);

                    // FORCE immediate movement to match run animation
                    agent.velocity = away * runSpeed;
                }
            }
        }


        if (isFleeing)
        {
            fleeTimer += Time.deltaTime;

            float dist = predator != null ? Vector3.Distance(transform.position, predator.position) : 999f;

            // Calm down ONLY when safe
            if (dist > fleeRadius * 1.5f && fleeTimer >= fleeDuration)
            {
                isFleeing = false;

                // Reset movement speeds back to walking
                agent.speed = Random.Range(walkSpeedMin, walkSpeedMax);
                agent.acceleration = 2f;
                agent.angularSpeed = 80f;

                // Stop run animation
                anim.SetBool("IsRunning", false);
            }

            return;
        }

        // -------------------------------------
        //        WANDERING LOGIC
        // -------------------------------------
        if (!agent.pathPending && agent.remainingDistance <= agent.stoppingDistance)
        {
            idleTimer += Time.deltaTime;

            if (idleTimer >= idleTime)
            {
                if (Random.value < 0.8f)
                {
                    Vector3 newPos = RandomNavSphere(origin, wanderRadius, -1);
                    agent.SetDestination(newPos);
                }

                idleTimer = 0f;
                idleTime = Random.Range(0.5f, 2f);
            }
        }
    }

    // Picks a random valid point within radius
    public static Vector3 RandomNavSphere(Vector3 origin, float dist, int layermask)
    {
        Vector3 randomDirection = Random.insideUnitSphere * dist + origin;
        NavMeshHit navHit;
        NavMesh.SamplePosition(randomDirection, out navHit, dist, layermask);
        return navHit.position;
    }
}
