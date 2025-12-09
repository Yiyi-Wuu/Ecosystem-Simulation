using UnityEngine;
using UnityEngine.UI;

public class HealthBarUI : MonoBehaviour
{
    public HealthComponent health;   
    public Image fill;              
    private Camera cam;         

    void Start()
    {
        cam = Camera.main;
    }

    void Update()
    {
        if (health == null || fill == null) return;

        fill.fillAmount = health.currentHealth / health.maxHealth;


        transform.LookAt(
            transform.position + cam.transform.rotation * Vector3.forward,
            cam.transform.rotation * Vector3.up
        );
    }
}
