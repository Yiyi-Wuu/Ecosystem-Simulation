using UnityEngine;
using System.Collections.Generic;
using UnityEngine.AI;
using System.Linq;

public class Lumberjack: MonoBehaviour
{
    [SerializeField] protected LumberjackObject lumberjack;
    public Terrain terrain;
    private LumberStates currState;
    // private NavMeshAgent agent;
    public float moveSpeed = 3f;
    public SinglePlant destination;
    public Animator animator;
    // public GameObject walk;
    // public GameObject idle;
    // public GameObject lumber;
    private float currTime = 0f;

    public void Start()
    {
        // agent = GetComponent<NavMeshAgent>();
        // agent.speed = moveSpeed;
        animator.applyRootMotion = false;

        // animator.Play("Idle");
        // currState = LumberStates.IDLE;

        // walk.SetActive(false);
        // idle.SetActive(true);
        // lumber.SetActive(false);
        // Debug.Log("Walk"+walk==null);
        animator.Play("Walk");
        currState = LumberStates.WALK;
    }

    protected virtual void Update()
    {
        if (destination == null && currState!=LumberStates.IDLE)
        {
            animator.Play("Idle");
            currState = LumberStates.IDLE;
        }else if (destination == null)
        {
            return;
        }
        else
        {
            // agent.isStopped = false;
            destination.reserved = true;
            // agent.SetDestination(destination.obj.transform.position);
            float distance = Vector3.Distance(transform.position, destination.obj.transform.position);
            if (distance >=0.5f){
                Vector3 dir = (destination.obj.transform.position - transform.position).normalized;
                if (dir != Vector3.zero)
                {
                    Quaternion rot = Quaternion.LookRotation(dir);
                    transform.rotation = Quaternion.Slerp(transform.rotation, rot, 10f * Time.deltaTime);
                }
                transform.position += transform.forward * moveSpeed * Time.deltaTime;
                Vector3 pos = transform.position;
                pos.y = Terrain.activeTerrain.SampleHeight(pos);
                transform.position = pos;

                if (currState!=LumberStates.WALK)
                {
                    animator.Play("Walk");
                    currState = LumberStates.WALK;
                }
            }
            if (distance < 0.5f)
            {
                currTime+=Time.deltaTime;
                // agent.isStopped = true;
                if (currTime <= 2f){
                    if (currState != LumberStates.LUMBER)
                    {
                        animator.Play("Lumbering");
                        currState = LumberStates.LUMBER;
                    }
                }else if (currTime > 2f)
                {
                    destination.stage++;
                    destination = null; 
                    // walk.SetActive(false);
                    // idle.SetActive(true);
                    // lumber.SetActive(false);
                    currTime = 0;
                }
            }
        }
        // if (destination == null)
        // {
        //     TreeSpawner[] treeLists = FindObjectsOfType<TreeSpawner>();
        //     float minDist = 10000000000000f;
        //     int index = -1;
        //     for(int i = 0; i < treeLists.Length;i++){
        //         var treeList = treeLists[i];
        //         foreach (SinglePlant tree in treeList.deadList)
        //         {
        //             if (!tree.reserved && tree.stage == tree.maxStage -2)
        //             {
        //                 float distance = Vector3.Distance(transform.position, tree.obj.transform.position);
        //                 if (distance < minDist)
        //                 {
        //                     destination = tree; 
        //                     minDist = distance;
        //                     index = i;
        //                 }
        //             }
        //         }
        //     }
        //     if (destination != null)
        //     {
        //         agent.isStopped = false;
        //         destination.reserved = true;
        //         treeLists[index].deadList.Remove(destination);
        //         if (currState != LumberStates.WALK)
        //         {
        //             Debug.Log("HI");
        //             animator.Play("Walk");
        //             currState = LumberStates.WALK;
        //         }
        //     }
        //     else
        //     {
        //         if (currState != LumberStates.IDLE)
        //         {
        //             animator.Play("Idle");
        //             currState = LumberStates.IDLE;
        //         }
        //     }
        // }else
        // {
        //     agent.SetDestination(destination.obj.transform.position);

        //     float distance = Vector3.Distance(transform.position, destination.obj.transform.position);
        //     if (currState != LumberStates.WALK)
        //     {
        //         animator.Play("Walk");
        //         currState = LumberStates.WALK;
        //     }
        //     if(distance < 1f)
        //     {
        //         currTime+=Time.deltaTime;
        //         if (!agent.isStopped){
        //             agent.isStopped = true;
        //             if (currState != LumberStates.LUMBER)
        //             {
        //                 animator.Play("Lumbering");
        //                 currState = LumberStates.LUMBER;
        //             }
        //         }else if (currTime > 3f)
        //         {
        //             destination.stage++;
        //             destination = null; 
        //             // walk.SetActive(false);
        //             // idle.SetActive(true);
        //             // lumber.SetActive(false);
        //             currTime = 0;
        //         }
        //     }
        // }
    }
}
