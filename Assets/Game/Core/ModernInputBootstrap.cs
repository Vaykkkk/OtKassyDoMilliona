using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;

namespace OtKassy.Game
{
    /// <summary>
    /// Replaces legacy StandaloneInputModule instances in scenes already generated
    /// by earlier prototype versions. This runs before normal gameplay updates.
    /// </summary>
    internal static class ModernInputBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void RegisterSceneCallback()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void UpgradeInitialScene()
        {
            UpgradeEventSystems();
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            UpgradeEventSystems();
        }

        private static void UpgradeEventSystems()
        {
            EventSystem[] systems = Object.FindObjectsByType<EventSystem>(
                FindObjectsInactive.Include, FindObjectsSortMode.None);

            int upgraded = 0;
            for (int i = 0; i < systems.Length; i++)
            {
                EventSystem eventSystem = systems[i];
                if (eventSystem == null) continue;

                StandaloneInputModule legacy = eventSystem.GetComponent<StandaloneInputModule>();
                InputSystemUIInputModule modern = eventSystem.GetComponent<InputSystemUIInputModule>();

                if (legacy != null)
                {
                    // Disable immediately so it cannot call UnityEngine.Input during this frame.
                    legacy.enabled = false;
                    Object.Destroy(legacy);
                    if (modern == null)
                        modern = eventSystem.gameObject.AddComponent<InputSystemUIInputModule>();
                    modern.enabled = true;
                    eventSystem.sendNavigationEvents = true;
                    upgraded++;
                }
                else if (modern == null && eventSystem.currentInputModule == null)
                {
                    modern = eventSystem.gameObject.AddComponent<InputSystemUIInputModule>();
                    modern.enabled = true;
                    eventSystem.sendNavigationEvents = true;
                    upgraded++;
                }
            }

            if (upgraded > 0)
                Debug.Log("[От кассы до миллиона] UI обновлён на современный Input System. Заменено EventSystem: " + upgraded);
        }
    }
}
