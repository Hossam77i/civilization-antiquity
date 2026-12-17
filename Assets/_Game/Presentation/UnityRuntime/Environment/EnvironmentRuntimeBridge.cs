using Game.Presentation.World.Environment;
using UnityEngine;

namespace Game.Presentation.UnityRuntime.Environment
{
    /// <summary>
    /// Unity runtime bridge for atmospheric lighting, directional sun, and sky tint.
    /// Synchronizes sun color, intensity, and fog parameters from EnvironmentVisualSystem.
    /// </summary>
    public sealed class EnvironmentRuntimeBridge : MonoBehaviour
    {
        private Light _directionalSun;

        public Light DirectionalSun => _directionalSun;

        public void Initialize(Transform lightingRoot = null)
        {
            if (_directionalSun == null)
            {
                var sunGo = new GameObject("Directional_Sun");
                if (lightingRoot != null) sunGo.transform.SetParent(lightingRoot);

                _directionalSun = sunGo.AddComponent<Light>();
                _directionalSun.type = LightType.Directional;
                _directionalSun.color = new Color(1f, 0.95f, 0.85f);
                _directionalSun.intensity = 1.35f;
                _directionalSun.shadows = LightShadows.Soft;
                _directionalSun.shadowNormalBias = 0.4f;
                _directionalSun.shadowBias = 0.05f;
                sunGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            }
        }

        public void Synchronize(EnvironmentVisualSystem envSystem)
        {
            if (envSystem == null) return;
            if (_directionalSun == null) Initialize(transform);

            var atmo = envSystem.Atmosphere;
            float hour = envSystem.TimeOfDayHours;

            // 6-phase Egyptian diurnal lighting model:
            // 05:00 - 08:00 : Dawn (warm peach/rose, soft shadows)
            // 08:00 - 11:30 : Morning (crisp gold, rising intensity)
            // 11:30 - 14:30 : Noon (bright desert glare, peak intensity)
            // 14:30 - 17:30 : Afternoon (deep amber gold)
            // 17:30 - 19:30 : Sunset (crimson/ochre, long shadows, golden rim lighting)
            // 19:30 - 05:00 : Night (luminous starry lapis-blue, crisp moonlit shadows)
            if (hour >= 5f && hour < 8f)
            {
                _directionalSun.intensity = 0.65f;
                _directionalSun.color = new Color(1.0f, 0.76f, 0.62f); // Peach Dawn
            }
            else if (hour >= 8f && hour < 11.5f)
            {
                _directionalSun.intensity = 1.15f;
                _directionalSun.color = new Color(1.0f, 0.95f, 0.84f); // Morning Gold
            }
            else if (hour >= 11.5f && hour < 14.5f)
            {
                _directionalSun.intensity = 1.35f;
                _directionalSun.color = new Color(1.0f, 1.0f, 0.95f); // High Noon Glare
            }
            else if (hour >= 14.5f && hour < 17.5f)
            {
                _directionalSun.intensity = 1.10f;
                _directionalSun.color = new Color(1.0f, 0.86f, 0.68f); // Afternoon Amber
            }
            else if (hour >= 17.5f && hour < 19.5f)
            {
                _directionalSun.intensity = 0.55f;
                _directionalSun.color = new Color(0.98f, 0.48f, 0.22f); // Crimson Sunset
            }
            else
            {
                // Starry desert night with crisp lunar illumination
                _directionalSun.intensity = 0.08f;
                _directionalSun.color = new Color(0.50f, 0.65f, 0.95f); // Moonlit Lapis
            }

            // Orient sun based on time of day
            float sunPitch;
            float sunYaw = (hour / 24f) * 360f - 90f;
            Color skyColor;

            if (hour >= 5f && hour <= 19.5f)
            {
                if (hour >= 17.5f)
                {
                    // Dramatic low grazing angle for sunset rim light and elongated shadows
                    float sunsetProgress = (hour - 17.5f) / 2.0f;
                    sunPitch = Mathf.Lerp(22f, 12f, sunsetProgress);
                    sunYaw = 245f + sunsetProgress * 20f;
                    skyColor = new Color(0.94f, 0.44f, 0.22f); // Crimson Sunset
                }
                else
                {
                    sunPitch = Mathf.Clamp(Mathf.Sin((hour - 5f) / 14.5f * Mathf.PI) * 65f, 15f, 65f);
                    if (hour < 8f) skyColor = new Color(0.92f, 0.66f, 0.58f); // Dawn Rose
                    else if (hour < 14.5f) skyColor = new Color(0.65f, 0.82f, 0.96f); // Egyptian Azure
                    else skyColor = new Color(0.78f, 0.75f, 0.82f); // Afternoon Amber Horizon
                }
            }
            else
            {
                // High-angle moon for crisp, readable night navigation & sharp nocturnal shadows
                sunPitch = 52f;
                sunYaw = 135f;
                skyColor = new Color(0.08f, 0.12f, 0.24f); // Starry Lapis Night
            }

            _directionalSun.transform.rotation = Quaternion.Euler(sunPitch, sunYaw, 0f);

            // Synchronize global shader parameters for cohesive atmospheric rendering
            Shader.SetGlobalColor("_GlobalSkyHorizon", skyColor);
            Shader.SetGlobalColor("_GlobalSunColor", _directionalSun.color * _directionalSun.intensity);
            var sunDir = -_directionalSun.transform.forward;
            Shader.SetGlobalVector("_GlobalSunDir", new Vector4(sunDir.x, sunDir.y, sunDir.z, 0f));
            float windAngle = atmo.WindHeadingDegrees * Mathf.Deg2Rad;
            Shader.SetGlobalVector("_GlobalWind", new Vector4(Mathf.Cos(windAngle), Mathf.Sin(windAngle), atmo.WindSpeedKmh, UnityEngine.Time.time));

            var cam = UnityEngine.Camera.main;
            if (cam != null)
            {
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = skyColor;
            }
        }

        public void Cleanup()
        {
            if (_directionalSun != null)
            {
                Object.Destroy(_directionalSun.gameObject);
                _directionalSun = null;
            }
        }

        public void OnDestroy()
        {
            Cleanup();
        }
    }
}
