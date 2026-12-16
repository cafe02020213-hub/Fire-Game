using UnityEngine;
using UnityEngine.InputSystem;
public class InputManager : MonoBehaviour
{
    public static PlayerInput PlayerInput;

    private static float transformValue;
    public static Vector2 Movement;
    public static bool JumpWasPressed;
    public static bool isJumping;
    public static bool JumpWasReleased;
    public static bool isRuning;


    public  bool isUp;
    public  bool isDown;
    private InputAction move;
    private  InputAction jump;
    private InputAction run;

    private InputAction transform;

    private void Awake()
    {
        PlayerInput = GetComponent<PlayerInput>();

        move = PlayerInput.actions["Move"];
        jump = PlayerInput.actions["Jump"];
        run = PlayerInput.actions["Run"];
        transform = PlayerInput.actions["transform"];

    }
    private void Update()
    {
        transformValue = transform.ReadValue<float>();

        Movement = move.ReadValue<Vector2>();

        JumpWasPressed = jump.WasPressedThisFrame();
        isJumping = jump.IsPressed();
        JumpWasReleased = jump.WasReleasedThisFrame();

        isRuning = run.IsPressed();


        if(transformValue >= 1)
        {
            isUp = true;
            isDown = false;
        }
        else  if(transformValue <= -1)
        {
            isDown = true;
            isUp = false;
        }
    }
}
    

