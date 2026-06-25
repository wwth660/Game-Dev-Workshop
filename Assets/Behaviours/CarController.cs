using UnityEngine;
using UnityEngine.InputSystem;

public class CarController : MonoBehaviour
{
    public float moveSpeed = 10f;
    public float turnSpeed = 100f;

    private Rigidbody rb;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
    }

    void FixedUpdate()
    {
        var keyboard = Keyboard.current;
        if (keyboard == null) return;

        float move = 0f;
        if (keyboard.upArrowKey.isPressed)   move =  1f;
        if (keyboard.downArrowKey.isPressed) move = -1f;

        float turn = 0f;
        if (keyboard.rightArrowKey.isPressed) turn =  1f;
        if (keyboard.leftArrowKey.isPressed)  turn = -1f;

        rb.MovePosition(rb.position + transform.forward * move * moveSpeed * Time.fixedDeltaTime);
        rb.MoveRotation(rb.rotation * Quaternion.Euler(0f, turn * turnSpeed * Time.fixedDeltaTime, 0f));
    }
}
