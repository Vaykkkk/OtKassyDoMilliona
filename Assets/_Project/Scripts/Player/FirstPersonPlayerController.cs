using UnityEngine;
using UnityEngine.SceneManagement;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

[RequireComponent(typeof(CharacterController))]
public class FirstPersonPlayerController : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float walkSpeed = 3.2f;
    [SerializeField] private float sprintSpeed = 5.2f;
    [SerializeField] private float gravity = -22f;
    [SerializeField] private float jumpHeight = 1.0f;

    [Header("Camera")]
    [SerializeField] private float mouseSensitivity = 0.075f;
    [SerializeField] private float gamepadSensitivity = 115f;
    [SerializeField] private float maximumLookAngle = 84f;
    [SerializeField] private float interactionDistance = 3.2f;

    private CharacterController characterController;
    private Transform playerCamera;
    private PrototypeGameManager gameManager;
    private float verticalVelocity;
    private float cameraPitch;
    private bool cursorLocked;

    private void Awake()
    {
        characterController = GetComponent<CharacterController>();
        Camera childCamera = GetComponentInChildren<Camera>();
        if (childCamera != null)
            playerCamera = childCamera.transform;
    }

    private void Start()
    {
        gameManager = FindAnyObjectByType<PrototypeGameManager>();
        GameSaveData saved = GameSession.GetData();
        string activeScene = SceneManager.GetActiveScene().name;
        if (saved != null && saved.currentScene == activeScene && saved.hasPlayerPosition)
        {
            transform.position = new Vector3(saved.playerPositionX, saved.playerPositionY, saved.playerPositionZ);
            transform.rotation = Quaternion.Euler(0f, saved.playerYaw, 0f);
        }
        SetCursorLocked(true);
    }

    private void Update()
    {
        if (gameManager == null)
            gameManager = FindAnyObjectByType<PrototypeGameManager>();

        if (EscapePressed())
        {
            if (gameManager != null && gameManager.HasOpenPanel)
                gameManager.ClosePanel();
            else
                SetCursorLocked(!cursorLocked);
            return;
        }

        bool panelOpen = gameManager != null && gameManager.HasOpenPanel;
        if (panelOpen)
        {
            SetCursorLocked(false);
            return;
        }

        if (!cursorLocked && PrimaryClickPressed())
            SetCursorLocked(true);

        if (!cursorLocked)
            return;

        HandleMovement();
        if (InteractPressed())
            TryInteract();
    }

    private void HandleMovement()
    {
        Vector2 move = ReadMoveInput();
        Vector2 look = ReadLookInput();

        if (playerCamera != null)
        {
            transform.Rotate(Vector3.up, look.x, Space.Self);
            cameraPitch = Mathf.Clamp(cameraPitch - look.y, -maximumLookAngle, maximumLookAngle);
            playerCamera.localRotation = Quaternion.Euler(cameraPitch, 0f, 0f);
        }

        float speed = SprintHeld() ? sprintSpeed : walkSpeed;
        GameSaveData sessionData = GameSession.GetData();
        bool usingBike = sessionData != null && sessionData.courierBikeRented &&
                         SceneManager.GetActiveScene().name == "MoscowStreet";
        if (usingBike) speed *= SprintHeld() ? 1.65f : 1.55f;
        Vector3 horizontal = (transform.right * move.x + transform.forward * move.y);
        horizontal = Vector3.ClampMagnitude(horizontal, 1f) * speed;

        if (characterController.isGrounded && verticalVelocity < 0f)
            verticalVelocity = -2f;

        if (characterController.isGrounded && JumpPressed())
            verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);

        verticalVelocity += gravity * Time.deltaTime;
        Vector3 velocity = horizontal;
        velocity.y = verticalVelocity;
        characterController.Move(velocity * Time.deltaTime);
    }

    private void TryInteract()
    {
        if (playerCamera == null || gameManager == null)
            return;

        Ray ray = new Ray(playerCamera.position, playerCamera.forward);
        RaycastHit hit;
        if (Physics.Raycast(ray, out hit, interactionDistance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            WorldInteractable interactable = hit.collider.GetComponentInParent<WorldInteractable>();
            if (interactable != null)
                gameManager.Interact(interactable);
        }
    }

    public string GetTargetPrompt()
    {
        if (playerCamera == null || (gameManager != null && gameManager.HasOpenPanel))
            return "";

        RaycastHit hit;
        if (Physics.Raycast(playerCamera.position, playerCamera.forward, out hit, interactionDistance,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            WorldInteractable interactable = hit.collider.GetComponentInParent<WorldInteractable>();
            if (interactable != null)
                return interactable.Prompt;
        }
        return "";
    }

    private void SetCursorLocked(bool locked)
    {
        cursorLocked = locked;
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }

    private Vector2 ReadMoveInput()
    {
        Vector2 value = Vector2.zero;
#if ENABLE_INPUT_SYSTEM
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null)
        {
            if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed) value.y += 1f;
            if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed) value.y -= 1f;
            if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) value.x += 1f;
            if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) value.x -= 1f;
        }
        Gamepad pad = Gamepad.current;
        if (pad != null) value += pad.leftStick.ReadValue();
#elif ENABLE_LEGACY_INPUT_MANAGER
        value = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
#endif
        return Vector2.ClampMagnitude(value, 1f);
    }

    private Vector2 ReadLookInput()
    {
        Vector2 value = Vector2.zero;
#if ENABLE_INPUT_SYSTEM
        Mouse mouse = Mouse.current;
        if (mouse != null) value += mouse.delta.ReadValue() * mouseSensitivity;
        Gamepad pad = Gamepad.current;
        if (pad != null) value += pad.rightStick.ReadValue() * gamepadSensitivity * Time.deltaTime;
#elif ENABLE_LEGACY_INPUT_MANAGER
        value = new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y")) * 3f;
#endif
        return value;
    }

    private bool SprintHeld()
    {
#if ENABLE_INPUT_SYSTEM
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && (keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed)) return true;
        Gamepad pad = Gamepad.current;
        return pad != null && pad.leftStickButton.isPressed;
#elif ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetKey(KeyCode.LeftShift);
#else
        return false;
#endif
    }

    private bool JumpPressed()
    {
#if ENABLE_INPUT_SYSTEM
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard.spaceKey.wasPressedThisFrame) return true;
        Gamepad pad = Gamepad.current;
        return pad != null && pad.buttonSouth.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetKeyDown(KeyCode.Space);
#else
        return false;
#endif
    }

    private bool InteractPressed()
    {
#if ENABLE_INPUT_SYSTEM
        Keyboard keyboard = Keyboard.current;
        return keyboard != null && keyboard.eKey.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetKeyDown(KeyCode.E);
#else
        return false;
#endif
    }

    private bool EscapePressed()
    {
#if ENABLE_INPUT_SYSTEM
        Keyboard keyboard = Keyboard.current;
        return keyboard != null && keyboard.escapeKey.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetKeyDown(KeyCode.Escape);
#else
        return false;
#endif
    }

    private bool PrimaryClickPressed()
    {
#if ENABLE_INPUT_SYSTEM
        Mouse mouse = Mouse.current;
        return mouse != null && mouse.leftButton.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetMouseButtonDown(0);
#else
        return false;
#endif
    }
}
