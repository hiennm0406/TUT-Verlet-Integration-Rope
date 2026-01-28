using UnityEngine;
using UnityEngine.InputSystem;

public class InputManager : MonoBehaviour
{
    public static PlayerInput PlayerInput { get; set; }

    public static Vector2 Movement { get; set; }

    private InputAction _movementAction;

    private void Awake()
    {
        PlayerInput = GetComponent<PlayerInput>();

        _movementAction = PlayerInput.actions["Move"];
    }

    private void Update()
    {
        Movement = _movementAction.ReadValue<Vector2>();
    }
}
