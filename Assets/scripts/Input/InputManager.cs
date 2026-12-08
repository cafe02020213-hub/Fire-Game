using UnityEngine;
using UnityEngine.InputSystem;
public class InputManager : MonoBehaviour
{
    public static PlayerInput PlayerInput;

    public static Vector2 Movement;
    public static bool JumpWasPressed;
    public static bool isJumping;
    public static bool JumpWasReleased;
    public static bool isRuning;

    private InputAction move;
    private  InputAction jump;
    private InputAction run;

    private void Awake()
    {
        PlayerInput = GetComponent<PlayerInput>();

        move = PlayerInput.actions["Move"];
        jump = PlayerInput.actions["Jump"];
        run = PlayerInput.actions["Run"];
    }
    private void Update()
    {
        Movement = move.ReadValue<Vector2>();

        JumpWasPressed = jump.WasPressedThisFrame();
        isJumping = jump.IsPressed();
        JumpWasReleased = jump.WasReleasedThisFrame();

        isRuning = run.IsPressed() ;
    }
}
