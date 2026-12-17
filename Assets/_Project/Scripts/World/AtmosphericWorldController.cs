using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

/// <summary>
/// Drives a restrained winter day/night mood using the existing game clock.
/// No paid assets or post-processing package is required.
/// </summary>
public class AtmosphericWorldController : MonoBehaviour
{
    [SerializeField] private bool snowEnabled;
    [SerializeField] private ParticleSystem snowParticles;
    [SerializeField] private Light keyLight;
    [SerializeField] private float refreshInterval = 0.4f;

    private float refreshTimer;
    private int fallbackMinute = 17 * 60 + 35;

    private void Awake()
    {
        if (keyLight == null)
        {
            Light[] lights = FindObjectsByType<Light>(FindObjectsSortMode.None);
            for (int i = 0; i < lights.Length; i++)
            {
                if (lights[i].type == LightType.Directional)
                {
                    keyLight = lights[i];
                    break;
                }
            }
        }
        if (snowParticles == null)
            snowParticles = GetComponentInChildren<ParticleSystem>();

        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.fog = SceneManager.GetActiveScene().name != "MainMenu";
        RefreshAtmosphere(true);
    }

    private void Update()
    {
        refreshTimer += Time.deltaTime;
        if (refreshTimer < refreshInterval) return;
        refreshTimer = 0f;
        RefreshAtmosphere(false);
    }

    private void RefreshAtmosphere(bool immediate)
    {
        GameSaveData data = GameSession.GetData();
        int minute = data != null && SceneManager.GetActiveScene().name != "MainMenu"
            ? data.minuteOfDay
            : fallbackMinute;

        float dayProgress = Mathf.Clamp01(Mathf.Sin(((minute - 360f) / 720f) * Mathf.PI));
        float twilight = Mathf.Clamp01(1f - Mathf.Abs(minute - 18f * 60f) / 220f);
        Color nightAmbient = new Color(0.17f, 0.23f, 0.31f);
        Color dayAmbient = new Color(0.53f, 0.59f, 0.63f);
        Color dawnAmbient = new Color(0.50f, 0.39f, 0.34f);
        Color ambient = Color.Lerp(nightAmbient, dayAmbient, dayProgress);
        ambient = Color.Lerp(ambient, dawnAmbient, twilight * 0.38f);
        RenderSettings.ambientLight = ambient;

        Color nightFog = new Color(0.12f, 0.18f, 0.25f);
        Color dayFog = new Color(0.58f, 0.66f, 0.70f);
        RenderSettings.fogColor = Color.Lerp(nightFog, dayFog, dayProgress);
        RenderSettings.fogDensity = SceneManager.GetActiveScene().name == "MoscowStreet" ? 0.0045f : 0.0015f;

        if (keyLight != null)
        {
            keyLight.intensity = Mathf.Lerp(0.14f, 1.05f, dayProgress);
            keyLight.color = Color.Lerp(new Color(0.48f, 0.61f, 0.80f), new Color(1f, 0.91f, 0.79f), dayProgress);
            float sunAngle = 10f + (minute / 1440f) * 360f;
            keyLight.transform.rotation = Quaternion.Euler(sunAngle, -32f, 0f);
        }

        if (snowParticles != null)
        {
            var emission = snowParticles.emission;
            emission.rateOverTime = snowEnabled ? (dayProgress < 0.2f ? 38f : 24f) : 0f;
            if (snowEnabled && !snowParticles.isPlaying) snowParticles.Play();
            if (!snowEnabled && snowParticles.isPlaying) snowParticles.Stop();
        }
    }
}
