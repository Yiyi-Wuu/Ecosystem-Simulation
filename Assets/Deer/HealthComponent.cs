using UnityEngine;

public class HealthComponent : MonoBehaviour
{
    [Header("Health Settings")]
    public float maxHealth = 100f;
    public float currentHealth;
    public float healthDrainPerSecond = 1f;

    [Header("Hunger Settings")]
    public float hungryThreshold = 40f;   // below this = hungry
    public bool isHungry = false;

    public System.Action OnHungry;        // fired once when hunger begins

    private StatsDisplay statsDisplay;

    void Awake()
    {
        statsDisplay = GetComponentInChildren<StatsDisplay>();
    }

    void Start()
    {
        currentHealth = maxHealth;
    }

    void Update()
    {
        // Constant health drain
        currentHealth = Mathf.Clamp(currentHealth - healthDrainPerSecond * Time.deltaTime, 0f, maxHealth);

        // Check hunger state
        if (!isHungry && currentHealth <= hungryThreshold)
        {
            isHungry = true;
            OnHungry?.Invoke();   // other scripts can react if needed
        }

        if (currentHealth <= 0f)
        {
            Die();
        }

        float hunger = 1.0f - (currentHealth / maxHealth);
        statsDisplay.SetHunger(hunger);
    }

    public void AddHealth(float amount)
    {
        currentHealth = Mathf.Clamp(currentHealth + amount, 0, maxHealth);

        // Stop being hungry when above threshold
        if (currentHealth > hungryThreshold)
            isHungry = false;
    }

    public void TakeDamage(float amount)
    {
        currentHealth = Mathf.Clamp(currentHealth - amount, 0, maxHealth);

        if (currentHealth <= hungryThreshold)
            isHungry = true;

        if (currentHealth <= 0f)
            Die();
    }

    void Die()
    {
        Debug.Log($"{gameObject.name} died.");
        Destroy(gameObject);
    }
}
