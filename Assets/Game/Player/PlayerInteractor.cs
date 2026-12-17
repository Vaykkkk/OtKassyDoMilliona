using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace OtKassy.Game
{
    [RequireComponent(typeof(PlayerController))]
    public sealed class PlayerInteractor : MonoBehaviour
    {
        [SerializeField] private float distance = 3.2f;
        [SerializeField] private LayerMask mask = ~0;
        [SerializeField] private float visualOverlapTolerance = 0.55f;

        private Camera playerCamera;
        private PlayerController controller;
        private InteractionTarget currentTarget;
        private readonly RaycastHit[] hitBuffer = new RaycastHit[48];

        private void Awake()
        {
            controller = GetComponent<PlayerController>();
        }

        private void Start()
        {
            // PlayerController creates the camera in Awake. Resolve it in Start so
            // this component does not depend on unspecified Awake ordering.
            playerCamera = GetComponentInChildren<Camera>();
            if (playerCamera == null)
                Debug.LogError("[От кассы до миллиона] У игрока не найдена камера. Проверь PlayerController.", this);
        }

        private void Update()
        {
            if (playerCamera == null || controller.InputBlocked || Cursor.lockState != CursorLockMode.Locked)
            {
                currentTarget = null;
                if (GameHud.Instance != null) GameHud.Instance.SetPrompt("");
                return;
            }

            currentTarget = FindTarget();
            if (GameHud.Instance != null)
                GameHud.Instance.SetPrompt(currentTarget != null ? "[E]  " + currentTarget.Prompt : "");

            Keyboard keyboard = Keyboard.current;
            Gamepad gamepad = Gamepad.current;
            bool interactPressed = keyboard != null && keyboard.eKey.wasPressedThisFrame;
            interactPressed |= gamepad != null && gamepad.buttonWest.wasPressedThisFrame;

            if (currentTarget != null && interactPressed)
                WorldActionRouter.Execute(currentTarget);
        }

        private InteractionTarget FindTarget()
        {
            Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);
            int hitCount = Physics.RaycastNonAlloc(ray, hitBuffer, distance, mask, QueryTriggerInteraction.Ignore);
            if (hitCount <= 0) return null;

            Array.Sort(hitBuffer, 0, hitCount, RaycastHitDistanceComparer.Instance);
            float nearestBlockingDistance = hitBuffer[0].distance;
            for (int i = 0; i < hitCount; i++)
            {
                RaycastHit hit = hitBuffer[i];
                if (hit.collider == null) continue;
                InteractionTarget target = hit.collider.GetComponentInParent<InteractionTarget>();
                if (target != null && hit.distance <= nearestBlockingDistance + visualOverlapTolerance)
                    return target;
                if (hit.distance > nearestBlockingDistance + visualOverlapTolerance)
                    break;
            }
            return null;
        }

        private sealed class RaycastHitDistanceComparer : System.Collections.Generic.IComparer<RaycastHit>
        {
            public static readonly RaycastHitDistanceComparer Instance = new RaycastHitDistanceComparer();
            public int Compare(RaycastHit a, RaycastHit b) => a.distance.CompareTo(b.distance);
        }
    }
}
