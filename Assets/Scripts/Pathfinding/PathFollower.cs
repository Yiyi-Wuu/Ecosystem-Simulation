using UnityEngine;
using System.Collections;

public class PathFollower : MonoBehaviour
{
    public Vector3[] path;
    public int targetIndex;
    public bool hasPath = false;

    public void RequestPath(Vector3 start, Vector3 target)
    {
        if (Pathfinding.instance != null)
        {
            Pathfinding.instance.FindPath(start, target, OnPathFound);
        }
    }

    public void OnPathFound(Vector3[] newPath, bool pathSuccessful)
    {
        if (pathSuccessful && newPath.Length > 0)
        {
            path = newPath;
            targetIndex = 0;
            hasPath = true;
        }
        else
        {
            hasPath = false;
            path = new Vector3[0];
        }
    }

    public Vector3 GetCurrentWaypoint()
    {
        if (!hasPath || path.Length == 0 || targetIndex >= path.Length)
        {
            return transform.position;
        }
        return path[targetIndex];
    }

    public bool MoveTowardsWaypoint(float stoppingDistance)
    {
        if (!hasPath || path.Length == 0)
            return false;

        if (targetIndex >= path.Length)
        {
            hasPath = false;
            return false;
        }

        float distance = Vector3.Distance(transform.position, path[targetIndex]);
        if (distance < stoppingDistance)
        {
            targetIndex++;
            if (targetIndex >= path.Length)
            {
                hasPath = false;
                return false;
            }
        }

        return true;
    }

    public void ClearPath()
    {
        hasPath = false;
        path = new Vector3[0];
        targetIndex = 0;
    }

    void OnDrawGizmos()
    {
        if (path != null && path.Length > 0)
        {
            for (int i = targetIndex; i < path.Length; i++)
            {
                Gizmos.color = Color.green;
                Gizmos.DrawCube(path[i], Vector3.one * 0.5f);

                if (i == targetIndex)
                {
                    Gizmos.DrawLine(transform.position, path[i]);
                }
                else
                {
                    Gizmos.DrawLine(path[i - 1], path[i]);
                }
            }
        }
    }
}
