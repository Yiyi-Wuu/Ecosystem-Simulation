using UnityEngine;

public class AnimalGrowing : MonoBehaviour
{
    [Header("Growth Settings")]
    public bool isAdult = true;
    public float growthDuration = 30f;
    public float babyScaleMultiplier = 0.4f;

    private float growthTimer = 0f;
    private Vector3 adultScale;
    private Vector3 babyScale;

    void Start()
    {
        adultScale = transform.localScale;
        babyScale = adultScale * babyScaleMultiplier;

        if (!isAdult)
        {
            // Baby starts small
            transform.localScale = babyScale;
        }
    }

    void Update()
    {
        if (isAdult) return;

        growthTimer += Time.deltaTime;
        float t = Mathf.Clamp01(growthTimer / growthDuration);

        transform.localScale = Vector3.Lerp(babyScale, adultScale, t);

        if (t >= 1f)
        {
            // Fully grown
            isAdult = true;
        }
    }
}
