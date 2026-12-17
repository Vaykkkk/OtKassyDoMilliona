using UnityEngine;
using UnityEngine.InputSystem;

namespace OtKassy.Game
{
    /// <summary>
    /// Контроллер игрока от первого лица на Unity Input System.
    /// Поддерживает клавиатуру/мышь и базовое управление геймпадом.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CharacterController))]
    public sealed class PlayerController : MonoBehaviour
    {
        [Header("Движение")]
        [SerializeField] private float walkSpeed = 3.2f;
        [SerializeField] private float sprintSpeed = 5.2f;
        [SerializeField] private float jumpHeight = 1.0f;
        [SerializeField] private float gravity = -22f;

        [Header("Камера")]
        [SerializeField] private float mouseSensitivity = 2.0f;
        [SerializeField] private float gamepadLookSensitivity = 150f;
        [SerializeField] private float maxPitch = 82f;
        [SerializeField] private float eyeHeight = 1.62f;
        [SerializeField] private float fieldOfView = 76f;
        [SerializeField] private float mouseDeltaScale = 0.08f;

        private CharacterController controller;
        private Transform cameraPivot;
        private Camera playerCamera;
        private float verticalSpeed;
        private float pitch;
        private bool cameraReady;

        public bool InputBlocked { get; set; }
        public Camera PlayerCamera => playerCamera;

        public float MouseSensitivity
        {
            get => mouseSensitivity;
            set => mouseSensitivity = Mathf.Clamp(value, 0.3f, 5f);
        }

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            EnsureCameraRig();
        }

        /// <summary>Безопасно создаёт или восстанавливает дочернюю камеру игрока.</summary>
        public void EnsureCameraRig()
        {
            cameraPivot = transform.Find("CameraPivot");
            if (cameraPivot == null)
            {
                GameObject pivotObject = new GameObject("CameraPivot");
                cameraPivot = pivotObject.transform;
                cameraPivot.SetParent(transform, false);
                cameraPivot.localPosition = new Vector3(0f, eyeHeight, 0f);
                cameraPivot.localRotation = Quaternion.identity;
            }
            else if (cameraPivot.localPosition.y < 0.25f)
            {
                cameraPivot.localPosition = new Vector3(0f, eyeHeight, 0f);
            }
            cameraPivot.gameObject.SetActive(true);

            playerCamera = cameraPivot.GetComponentInChildren<Camera>(true);
            if (playerCamera == null)
            {
                Camera[] playerCameras = GetComponentsInChildren<Camera>(true);
                if (playerCameras.Length > 0)
                {
                    playerCamera = playerCameras[0];
                    playerCamera.transform.SetParent(cameraPivot, false);
                }
            }

            if (playerCamera == null)
            {
                GameObject cameraObject = new GameObject("MainCamera");
                cameraObject.transform.SetParent(cameraPivot, false);
                playerCamera = cameraObject.AddComponent<Camera>();
            }

            playerCamera.gameObject.name = "MainCamera";
            playerCamera.gameObject.SetActive(true);
            playerCamera.gameObject.tag = "MainCamera";
            playerCamera.transform.localPosition = Vector3.zero;
            playerCamera.transform.localRotation = Quaternion.identity;
            playerCamera.enabled = true;
            playerCamera.targetDisplay = 0;
            playerCamera.rect = new Rect(0f, 0f, 1f, 1f);
            playerCamera.depth = 0f;
            playerCamera.nearClipPlane = 0.05f;
            playerCamera.farClipPlane = 450f;
            playerCamera.fieldOfView = fieldOfView;
            playerCamera.clearFlags = CameraClearFlags.SolidColor;
            playerCamera.backgroundColor = new Color(0.34f, 0.42f, 0.48f, 1f);
            playerCamera.cullingMask = ~0;
            playerCamera.allowHDR = true;

            AudioListener listener = playerCamera.GetComponent<AudioListener>();
            if (listener == null) listener = playerCamera.gameObject.AddComponent<AudioListener>();
            listener.enabled = true;

            Camera[] allPlayerCameras = GetComponentsInChildren<Camera>(true);
            for (int i = 0; i < allPlayerCameras.Length; i++)
            {
                if (allPlayerCameras[i] == playerCamera) continue;
                allPlayerCameras[i].enabled = false;
                AudioListener extraListener = allPlayerCameras[i].GetComponent<AudioListener>();
                if (extraListener != null) extraListener.enabled = false;
            }

            cameraReady = playerCamera != null && playerCamera.enabled && playerCamera.gameObject.activeInHierarchy;
            if (!cameraReady)
                Debug.LogError("[От кассы до миллиона] Не удалось активировать MainCamera игрока.", this);
        }

        private void Start()
        {
            GameRuntime.EnsureRuntime();
            GameData data = GameRuntime.Instance.Data;
            if (data != null)
            {
                if (data.hasPlayerPosition && data.lastScene == UnityEngine.SceneManagement.SceneManager.GetActiveScene().name)
                {
                    transform.position = new Vector3(data.playerX, data.playerY, data.playerZ);
                    transform.rotation = Quaternion.Euler(0f, data.playerYaw, 0f);
                }
                else
                {
                    SceneSpawnPoint[] points = FindObjectsByType<SceneSpawnPoint>(FindObjectsSortMode.None);
                    for (int i = 0; i < points.Length; i++)
                    {
                        if (points[i].SpawnId == data.nextSpawnPoint)
                        {
                            transform.SetPositionAndRotation(points[i].transform.position, points[i].transform.rotation);
                            break;
                        }
                    }
                }
            }
            LockCursor(true);
        }

        private void Update()
        {
            if (!cameraReady || playerCamera == null) return;

            Keyboard keyboard = Keyboard.current;
            Gamepad gamepad = Gamepad.current;
            bool escapePressed = keyboard != null && keyboard.escapeKey.wasPressedThisFrame;
            escapePressed |= gamepad != null && gamepad.startButton.wasPressedThisFrame;

            if (escapePressed)
            {
                if (GameHud.Instance != null && GameHud.Instance.IsPanelOpen)
                {
                    GameHud.Instance.ClosePanel();
                    return;
                }
                LockCursor(Cursor.lockState != CursorLockMode.Locked);
            }

            bool panelOpen = GameHud.Instance != null && GameHud.Instance.IsPanelOpen;
            InputBlocked = panelOpen;
            if (panelOpen)
            {
                LockCursor(false);
                return;
            }

            if (Cursor.lockState != CursorLockMode.Locked)
            {
                Mouse mouse = Mouse.current;
                if (mouse != null && mouse.leftButton.wasPressedThisFrame)
                    LockCursor(true);
                return;
            }

            Look();
            Move();
        }

        private void Look()
        {
            Vector2 lookDelta = Vector2.zero;
            Mouse mouse = Mouse.current;
            if (mouse != null)
                lookDelta += mouse.delta.ReadValue() * (mouseSensitivity * mouseDeltaScale);

            Gamepad gamepad = Gamepad.current;
            if (gamepad != null)
                lookDelta += gamepad.rightStick.ReadValue() * (gamepadLookSensitivity * Time.deltaTime);

            transform.Rotate(Vector3.up * lookDelta.x);
            pitch = Mathf.Clamp(pitch - lookDelta.y, -maxPitch, maxPitch);
            cameraPivot.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        private void Move()
        {
            Vector2 moveInput = Vector2.zero;
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null)
            {
                moveInput.x += (keyboard.dKey.isPressed ? 1f : 0f) - (keyboard.aKey.isPressed ? 1f : 0f);
                moveInput.y += (keyboard.wKey.isPressed ? 1f : 0f) - (keyboard.sKey.isPressed ? 1f : 0f);
            }

            Gamepad gamepad = Gamepad.current;
            if (gamepad != null)
                moveInput += gamepad.leftStick.ReadValue();

            moveInput = Vector2.ClampMagnitude(moveInput, 1f);
            Vector3 direction = transform.right * moveInput.x + transform.forward * moveInput.y;
            if (direction.sqrMagnitude > 1f) direction.Normalize();

            bool sprinting = keyboard != null && (keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed);
            sprinting |= gamepad != null && gamepad.leftStickButton.isPressed;
            float speed = sprinting ? sprintSpeed : walkSpeed;

            bool jumpPressed = keyboard != null && keyboard.spaceKey.wasPressedThisFrame;
            jumpPressed |= gamepad != null && gamepad.buttonSouth.wasPressedThisFrame;

            if (controller.isGrounded)
            {
                verticalSpeed = -2f;
                if (jumpPressed)
                    verticalSpeed = Mathf.Sqrt(jumpHeight * -2f * gravity);
            }

            verticalSpeed += gravity * Time.deltaTime;
            controller.Move((direction * speed + Vector3.up * verticalSpeed) * Time.deltaTime);

            if (GameRuntime.Instance != null && sprinting && direction.sqrMagnitude > 0.05f)
                GameRuntime.Instance.Data.energy = Mathf.Max(0f, GameRuntime.Instance.Data.energy - Time.deltaTime * 0.9f);
        }

        public void LockCursor(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }
    }
}
