using UnityEngine;

public class Food : MonoBehaviour
{
    [Tooltip("How much hunger this food reduces")]
    [Range(0.1f, 1f)]
    public float nutritionValue = 0.5f;

    [Tooltip("How long it takes to eat this food")]
    [Range(0.1f, 10f)]
    public float timeToEat = 1f;
}