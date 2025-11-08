using UnityEngine;

public class FreeCameraController : MonoBehaviour
{
    public float moveSpeed = 10f;       // Movement speed
    public float lookSpeed = 2f;        // Mouse sensitivity
    public float fastMultiplier = 3f;   // Hold Shift to move faster

    void Update()
    {
        // Mouse Look (hold right mouse) 
        if (Input.GetMouseButton(1))
        {
            float mouseX = Input.GetAxis("Mouse X") * lookSpeed;
            float mouseY = -Input.GetAxis("Mouse Y") * lookSpeed;
            transform.eulerAngles += new Vector3(mouseY, mouseX, 0);
        }
        
        // Movement 
        float speed = moveSpeed * (Input.GetKey(KeyCode.LeftShift) ? fastMultiplier : 1f);
        float x = Input.GetAxis("Horizontal") * speed * Time.deltaTime; // A/D
        float z = Input.GetAxis("Vertical") * speed * Time.deltaTime;   // W/S
        float y = 0f;

        if (Input.GetKey(KeyCode.E)) y += speed * Time.deltaTime; // Up
        if (Input.GetKey(KeyCode.Q)) y -= speed * Time.deltaTime; // Down

        transform.Translate(x, y, z);
    }
}

