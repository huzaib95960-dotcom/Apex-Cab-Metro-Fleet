using UnityEngine;
using ApexCab.Core;

namespace ApexCab.World
{
    public enum TimePreset
    {
        GoldenSunset,
        NeonNight,
        CrispDay
    }

    /// <summary>
    /// Controls dynamic sun lighting, atmospheric fog, building window glow, streetlamp lights, and GPU rain VFX.
    /// </summary>
    public class AtmosphereController : MonoBehaviour
    {
        public TimePreset CurrentPreset { get; private set; } = TimePreset.GoldenSunset;
        public bool IsRaining { get; private set; } = false;

        private Light _sunLight;
        private MetroCityBuilder _city;
        private Transform _followTarget;
        private ParticleSystem _rainSystem;

        public void Initialize(MetroCityBuilder city, Transform followTarget)
        {
            _city = city;
            _followTarget = followTarget;

            _sunLight = FindFirstObjectByType<Light>();
            if (_sunLight == null || _sunLight.type != LightType.Directional)
            {
                var go = new GameObject("DirectionalSun");
                _sunLight = go.AddComponent<Light>();
                _sunLight.type = LightType.Directional;
            }
            _sunLight.shadows = LightShadows.Soft;
            _sunLight.shadowStrength = 0.82f;

            CreateRainSystem();
            ApplyPreset(TimePreset.GoldenSunset);
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.T)) CycleTimePreset();
            if (Input.GetKeyDown(KeyCode.R)) ToggleRain();

            if (_rainSystem != null && _followTarget != null)
            {
                _rainSystem.transform.position = _followTarget.position + Vector3.up * 26f + _followTarget.forward * 10f;
            }
        }

        public void CycleTimePreset()
        {
            CurrentPreset = (TimePreset)(((int)CurrentPreset + 1) % 3);
            ApplyPreset(CurrentPreset);
        }

        public void ToggleRain()
        {
            IsRaining = !IsRaining;
            if (_rainSystem != null)
            {
                var em = _rainSystem.emission;
                em.rateOverTime = IsRaining ? 420f : 0f;
            }
            ApplyPreset(CurrentPreset);
        }

        public void ApplyPreset(TimePreset preset)
        {
            CurrentPreset = preset;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;

            float windowGlow = 1.0f;
            bool lampsOn = false;

            if (preset == TimePreset.GoldenSunset)
            {
                _sunLight.transform.rotation = Quaternion.Euler(19f, -38f, 0f);
                _sunLight.color = new Color(1.0f, 0.72f, 0.45f);
                _sunLight.intensity = IsRaining ? 1.1f : 1.75f;
                RenderSettings.ambientLight = new Color(0.28f, 0.24f, 0.34f);
                RenderSettings.fogColor = IsRaining ? new Color(0.26f, 0.24f, 0.30f) : new Color(0.56f, 0.38f, 0.34f);
                RenderSettings.fogDensity = IsRaining ? 0.0045f : 0.0028f;
                if (Camera.main != null) Camera.main.backgroundColor = RenderSettings.fogColor;
                windowGlow = 1.6f;
                lampsOn = true;
            }
            else if (preset == TimePreset.NeonNight)
            {
                _sunLight.transform.rotation = Quaternion.Euler(42f, 145f, 0f);
                _sunLight.color = new Color(0.32f, 0.46f, 0.82f);
                _sunLight.intensity = 0.42f;
                RenderSettings.ambientLight = new Color(0.10f, 0.14f, 0.24f);
                RenderSettings.fogColor = new Color(0.05f, 0.07f, 0.13f);
                RenderSettings.fogDensity = IsRaining ? 0.0052f : 0.0034f;
                if (Camera.main != null) Camera.main.backgroundColor = RenderSettings.fogColor;
                windowGlow = 2.6f;
                lampsOn = true;
            }
            else
            {
                _sunLight.transform.rotation = Quaternion.Euler(52f, 35f, 0f);
                _sunLight.color = new Color(1.0f, 0.97f, 0.90f);
                _sunLight.intensity = IsRaining ? 1.25f : 2.1f;
                RenderSettings.ambientLight = new Color(0.44f, 0.48f, 0.56f);
                RenderSettings.fogColor = IsRaining ? new Color(0.45f, 0.50f, 0.56f) : new Color(0.62f, 0.76f, 0.90f);
                RenderSettings.fogDensity = IsRaining ? 0.0038f : 0.0018f;
                if (Camera.main != null) Camera.main.backgroundColor = RenderSettings.fogColor;
                windowGlow = 0.25f;
                lampsOn = false;
            }

            if (_city != null)
            {
                foreach (var l in _city.StreetLampLights)
                {
                    if (l != null) l.enabled = lampsOn;
                }
                foreach (var m in _city.EmissiveWindowMaterials)
                {
                    if (m != null && m.HasProperty("_EmissionColor"))
                        m.SetColor("_EmissionColor", Color.white * windowGlow);
                }
            }
        }

        private void CreateRainSystem()
        {
            var go = new GameObject("WeatherRainVFX");
            go.transform.SetParent(transform, false);
            _rainSystem = go.AddComponent<ParticleSystem>();
            var main = _rainSystem.main;
            main.loop = true;
            main.startLifetime = 1.0f;
            main.startSpeed = 34f;
            main.startSize = 0.12f;
            main.startColor = new Color(0.75f, 0.86f, 1.0f, 0.55f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = _rainSystem.emission;
            em.rateOverTime = 0f;
            var shape = _rainSystem.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(48f, 1f, 48f);
            go.transform.rotation = Quaternion.Euler(85f, 0f, 0f);
            var rend = go.GetComponent<ParticleSystemRenderer>();
            rend.renderMode = ParticleSystemRenderMode.Stretch;
            rend.lengthScale = 6.5f;
            rend.sharedMaterial = MaterialFactory.CreateTransparentGlow("RainDropMat", new Color(0.72f, 0.85f, 1.0f, 0.45f));
        }
    }
}
