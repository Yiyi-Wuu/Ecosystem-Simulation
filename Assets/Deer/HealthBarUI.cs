using UnityEngine;
using UnityEngine.UI;

public class HealthBarUI : MonoBehaviour
{
    public HealthComponent health;   // Reference to the deer’s health
    public Image fill;               // The green bar image
    private Camera cam;              // Camera to face

    void Start()
    {
        cam = Camera.main;
    }

    void Update()
    {
        if (health == null || fill == null) return;

        // Update bar fill based on current health
        fill.fillAmount = health.currentHealth / health.maxHealth;

        // Make health bar always face the camera
        transform.LookAt(
            transform.position + cam.transform.rotation * Vector3.forward,
            cam.transform.rotation * Vector3.up
        );
    }
}
