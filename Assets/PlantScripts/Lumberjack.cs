using UnityEngine;
using System.Collections.Generic;
using UnityEngine.AI;
using System.Linq;

public class Lumberjack: MonoBehaviour
{
    [SerializeField] protected LumberjackObject lumberjack;
    public Terrain terrain;
    private LumberStates currState;
    public float moveSpeed = 3f;
    public SinglePlant destination;
    public Animator animator;
    private float currTime = 0f;

    public void Start()
    {
        animator.applyRootMotion = false;
        animator.Play("Walk");
        currState = LumberStates.WALK;
    }

    protected virtual void Update()
    {
        if (destination == null)
        {
            return;
        }
        else
        {
            destination.reserved = true;
            float distance = Vector3.Distance(transform.position, destination.obj.transform.position);
            if (distance >=0.4f){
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
            if (distance < 0.4f)
            {
                currTime+=Time.deltaTime;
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
                    currTime = 0;
                }
            }
        }
       
    }
}
