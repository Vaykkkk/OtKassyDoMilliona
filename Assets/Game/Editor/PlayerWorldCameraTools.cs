#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace OtKassy.Game.Editor
{
    /// <summary>
    /// Диагностика и восстановление комплекта Player + Camera в открытой сцене.
    /// Файл находится в Editor и не попадает в собранный runtime как инструмент редактора.
    /// </summary>
    public static class PlayerWorldCameraTools
    {
        [MenuItem("Tools/От кассы до миллиона/Проверить Player + World + Camera в открытой сцене", priority = 24)]
        public static void ValidateActiveScene()
        {
            Scene scene = SceneManager.GetActiveScene();
            List<string> errors = new List<string>();
            List<string> warnings = new List<string>();

            PlayerController player = Object.FindAnyObjectByType<PlayerController>(FindObjectsInactive.Include);
            Camera[] allCameras = Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            AudioListener[] allListeners = Object.FindObjectsByType<AudioListener>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            int activeCameras = 0;
            int activeListeners = 0;
            int sceneRenderers = 0;
            int sceneColliders = 0;

            for (int i = 0; i < allCameras.Length; i++)
            {
                Camera camera = allCameras[i];
                if (camera == null || camera.gameObject.scene != scene) continue;
                if (camera.enabled && camera.gameObject.activeInHierarchy && camera.targetDisplay == 0) activeCameras++;
            }
            for (int i = 0; i < allListeners.Length; i++)
            {
                AudioListener listener = allListeners[i];
                if (listener == null || listener.gameObject.scene != scene) continue;
                if (listener.enabled && listener.gameObject.activeInHierarchy) activeListeners++;
            }

            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                sceneRenderers += roots[i].GetComponentsInChildren<Renderer>(true).Length;
                sceneColliders += roots[i].GetComponentsInChildren<Collider>(true).Length;
            }

            if (activeCameras == 0) errors.Add("В сцене нет активной камеры для Display 1.");
            if (activeCameras > 1) warnings.Add("Активных камер Display 1: " + activeCameras + ". Оставь только одну игровую MainCamera.");
            if (activeListeners == 0) warnings.Add("Нет активного AudioListener.");
            if (activeListeners > 1) warnings.Add("Активных AudioListener: " + activeListeners + ". Это может вызывать предупреждения аудио.");
            if (sceneRenderers == 0) errors.Add("В сцене не найдено ни одного Renderer — мир может быть пустым.");
            if (sceneColliders == 0) warnings.Add("В сцене не найдены Collider — физическое взаимодействие может отсутствовать.");

            if (scene.name != "MainMenu")
            {
                if (player == null || player.gameObject.scene != scene)
                {
                    errors.Add("В игровой сцене отсутствует PlayerController.");
                }
                else
                {
                    CharacterController character = player.GetComponent<CharacterController>();
                    if (character == null) errors.Add("У Player отсутствует CharacterController.");
                    Transform pivot = player.transform.Find("CameraPivot");
                    if (pivot == null) errors.Add("У Player отсутствует CameraPivot.");
                    Camera playerCamera = player.GetComponentInChildren<Camera>(true);
                    if (playerCamera == null) errors.Add("У Player отсутствует дочерняя Camera.");
                    else
                    {
                        if (!playerCamera.enabled || !playerCamera.gameObject.activeInHierarchy) errors.Add("Камера Player выключена.");
                        if (playerCamera.gameObject.tag != "MainCamera") errors.Add("У камеры Player должен быть Tag MainCamera.");
                        if (playerCamera.targetDisplay != 0) errors.Add("Камера Player должна выводить изображение на Display 1.");
                        AudioListener listener = playerCamera.GetComponent<AudioListener>();
                        if (listener == null || !listener.enabled) errors.Add("На камере Player отсутствует активный AudioListener.");
                    }
                    if (player.GetComponent<PlayerInteractor>() == null) warnings.Add("У Player отсутствует PlayerInteractor — клавиша E не будет работать.");
                }
            }

            string report = "ПРОВЕРКА СЦЕНЫ: " + scene.name + "\n" +
                            "Камеры Display 1: " + activeCameras + "\n" +
                            "AudioListener: " + activeListeners + "\n" +
                            "Renderer: " + sceneRenderers + "\n" +
                            "Collider: " + sceneColliders + "\n\n" +
                            "Ошибки: " + errors.Count + "\nПредупреждения: " + warnings.Count + "\n";
            for (int i = 0; i < errors.Count; i++) report += "\nОШИБКА: " + errors[i];
            for (int i = 0; i < warnings.Count; i++) report += "\nВНИМАНИЕ: " + warnings[i];

            if (errors.Count == 0) Debug.Log("[От кассы до миллиона] " + report);
            else Debug.LogError("[От кассы до миллиона] " + report);
            EditorUtility.DisplayDialog("Проверка Player + World + Camera", report, "Закрыть");
        }

        [MenuItem("Tools/От кассы до миллиона/Починить Player + Camera в открытой сцене", priority = 25)]
        public static void RepairActiveScene()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog("Нельзя исправить во время Play", "Останови Play Mode и повтори команду.", "Понятно");
                return;
            }

            Scene scene = SceneManager.GetActiveScene();
            if (!scene.IsValid()) return;

            if (scene.name == "MainMenu")
            {
                EnsureMenuCamera(scene);
                EditorSceneManager.MarkSceneDirty(scene);
                EditorUtility.DisplayDialog("Камера меню восстановлена", "В MainMenu создана активная камера Display 1 с AudioListener.", "Понятно");
                return;
            }

            GameObject playerObject = GameObject.Find("Player");
            if (playerObject == null)
            {
                playerObject = new GameObject("Player");
                SceneSpawnPoint spawn = Object.FindAnyObjectByType<SceneSpawnPoint>(FindObjectsInactive.Include);
                if (spawn != null) playerObject.transform.SetPositionAndRotation(spawn.transform.position, spawn.transform.rotation);
                else playerObject.transform.position = new Vector3(0f, 0.15f, 0f);
                Undo.RegisterCreatedObjectUndo(playerObject, "Create Player");
            }

            playerObject.SetActive(true);
            if (playerObject.tag != "Player") playerObject.tag = "Player";

            CharacterController character = playerObject.GetComponent<CharacterController>();
            if (character == null) character = Undo.AddComponent<CharacterController>(playerObject);
            character.height = 1.82f;
            character.radius = 0.34f;
            character.center = new Vector3(0f, 0.91f, 0f);
            character.stepOffset = 0.32f;
            character.slopeLimit = 48f;

            PlayerController playerController = playerObject.GetComponent<PlayerController>();
            if (playerController == null) playerController = Undo.AddComponent<PlayerController>(playerObject);
            PlayerInteractor interactor = playerObject.GetComponent<PlayerInteractor>();
            if (interactor == null) Undo.AddComponent<PlayerInteractor>(playerObject);

            Transform pivot = playerObject.transform.Find("CameraPivot");
            if (pivot == null)
            {
                GameObject pivotObject = new GameObject("CameraPivot");
                Undo.RegisterCreatedObjectUndo(pivotObject, "Create Camera Pivot");
                pivot = pivotObject.transform;
                pivot.SetParent(playerObject.transform, false);
                pivot.localPosition = new Vector3(0f, 1.62f, 0f);
                pivot.localRotation = Quaternion.identity;
            }
            else if (pivot.localPosition.y < 0.25f)
            {
                pivot.localPosition = new Vector3(0f, 1.62f, 0f);
            }

            Camera camera = pivot.GetComponentInChildren<Camera>(true);
            if (camera == null)
            {
                Camera[] sceneCameras = Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                for (int i = 0; i < sceneCameras.Length; i++)
                {
                    if (sceneCameras[i] != null && sceneCameras[i].gameObject.scene == scene)
                    {
                        camera = sceneCameras[i];
                        break;
                    }
                }
            }
            if (camera == null)
            {
                GameObject cameraObject = new GameObject("MainCamera");
                Undo.RegisterCreatedObjectUndo(cameraObject, "Create Main Camera");
                camera = cameraObject.AddComponent<Camera>();
            }
            camera.transform.SetParent(pivot, false);
            camera.transform.localPosition = Vector3.zero;
            camera.transform.localRotation = Quaternion.identity;
            camera.gameObject.name = "MainCamera";
            camera.gameObject.tag = "MainCamera";
            camera.gameObject.SetActive(true);
            camera.enabled = true;
            camera.targetDisplay = 0;
            camera.rect = new Rect(0f, 0f, 1f, 1f);
            camera.depth = 0f;
            camera.fieldOfView = 76f;
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 450f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.34f, 0.42f, 0.48f, 1f);
            camera.cullingMask = ~0;

            AudioListener listener = camera.GetComponent<AudioListener>();
            if (listener == null) listener = Undo.AddComponent<AudioListener>(camera.gameObject);
            listener.enabled = true;

            // This prototype uses one first-person camera and one listener per scene.
            Camera[] allSceneCameras = Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < allSceneCameras.Length; i++)
            {
                Camera other = allSceneCameras[i];
                if (other == null || other == camera || other.gameObject.scene != scene) continue;
                other.enabled = false;
                AudioListener otherListener = other.GetComponent<AudioListener>();
                if (otherListener != null) otherListener.enabled = false;
            }
            AudioListener[] allSceneListeners = Object.FindObjectsByType<AudioListener>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < allSceneListeners.Length; i++)
            {
                AudioListener other = allSceneListeners[i];
                if (other == null || other == listener || other.gameObject.scene != scene) continue;
                other.enabled = false;
            }

            GameObject runtimeObject = GameObject.Find("GameRuntime_SceneBootstrap");
            if (runtimeObject == null && GameRuntime.Instance == null)
            {
                runtimeObject = new GameObject("GameRuntime_SceneBootstrap");
                Undo.RegisterCreatedObjectUndo(runtimeObject, "Create Game Runtime");
                runtimeObject.AddComponent<GameRuntime>();
            }
            if (Object.FindAnyObjectByType<GameHud>(FindObjectsInactive.Include) == null)
            {
                GameObject hud = new GameObject("GameHud");
                Undo.RegisterCreatedObjectUndo(hud, "Create Game HUD");
                hud.AddComponent<GameHud>();
            }

            EditorSceneManager.MarkSceneDirty(scene);
            Physics.SyncTransforms();
            Selection.activeGameObject = playerObject;
            Debug.Log("[От кассы до миллиона] Player + CharacterController + CameraPivot + MainCamera + AudioListener восстановлены в сцене " + scene.name + ". Сохрани сцену Ctrl+S.");
            EditorUtility.DisplayDialog("Комплект восстановлен", "В сцене " + scene.name + " восстановлены Player, CharacterController, PlayerController, PlayerInteractor и MainCamera.\n\nСохрани сцену сочетанием Ctrl+S, затем запусти проверку комплекта.", "Понятно");
        }

        private static void EnsureMenuCamera(Scene scene)
        {
            Camera[] cameras = Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            Camera selected = null;
            for (int i = 0; i < cameras.Length; i++)
            {
                if (cameras[i] != null && cameras[i].gameObject.scene == scene)
                {
                    selected = cameras[i];
                    break;
                }
            }
            if (selected == null)
            {
                GameObject cameraObject = new GameObject("MainCamera_Menu");
                Undo.RegisterCreatedObjectUndo(cameraObject, "Create Menu Camera");
                selected = cameraObject.AddComponent<Camera>();
            }
            selected.gameObject.name = "MainCamera_Menu";
            selected.gameObject.tag = "MainCamera";
            selected.gameObject.SetActive(true);
            selected.enabled = true;
            selected.targetDisplay = 0;
            selected.rect = new Rect(0f, 0f, 1f, 1f);
            selected.clearFlags = CameraClearFlags.SolidColor;
            selected.backgroundColor = new Color(0.035f, 0.075f, 0.105f, 1f);
            selected.nearClipPlane = 0.1f;
            selected.farClipPlane = 100f;
            AudioListener selectedListener = selected.GetComponent<AudioListener>();
            if (selectedListener == null)
                selectedListener = Undo.AddComponent<AudioListener>(selected.gameObject);
            selectedListener.enabled = true;

            for (int i = 0; i < cameras.Length; i++)
            {
                Camera other = cameras[i];
                if (other == null || other == selected || other.gameObject.scene != scene) continue;
                other.enabled = false;
                AudioListener otherListener = other.GetComponent<AudioListener>();
                if (otherListener != null) otherListener.enabled = false;
            }
        }
    }
}
#endif
