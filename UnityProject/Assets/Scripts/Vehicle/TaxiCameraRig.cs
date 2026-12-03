using UnityEngine;

namespace ApexCab.Vehicle
{
    public enum CameraViewMode
    {
        DynamicChase,
        HoodBumper,
        CinematicOrbit
    }

    /// <summary>
    /// Smooth speed-reactive chase camera with dynamic FOV, drift banking, collision shake, and 3 camera modes.
    /// </summary>
    public class TaxiCameraRig : MonoBehaviour
    {
        public TaxiVehicleController Target;
        public Camera Cam { get; private set; }
        public CameraViewMode Mode { get; private set; } = CameraViewMode.DynamicChase;

        private float _shakeIntensity;
        private float _orbitAngle;
        private float _currentFov = 60f;
        private Vector3 _smoothVel;

        private void Awake()
        {
            Cam = GetComponent<Camera>();
            if (Cam == null) Cam = gameObject.AddComponent<Camera>();
            Cam.nearClipPlane = 0.2f;
            Cam.farClipPlane = 650f;
            Cam.fieldOfView = 60f;
            Cam.allowHDR = true;
            Cam.allowMSAA = true;
            if (GetComponent<AudioListener>() == null)
                gameObject.AddComponent<AudioListener>();
        }

        public void TriggerShake(float intensity)
        {
            _shakeIntensity = Mathf.Clamp(_shakeIntensity + intensity, 0f, 1.2f);
        }

        public void CycleMode()
        {
            Mode = (CameraViewMode)(((int)Mode + 1) % 3);
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.C)) CycleMode();
        }

        private void LateUpdate()
        {
            if (Target == null) return;

            float dt = Time.deltaTime;
            float speedNorm = Mathf.Clamp01(Target.SpeedKmh / 220f);
            float targetFov = Mode == CameraViewMode.HoodBumper
                ? 68f + speedNorm * 14f
                : 58f + speedNorm * 16f + (Target.IsNitroActive ? 6f : 0f);
            _currentFov = Mathf.Lerp(_currentFov, targetFov, dt * 6f);
            Cam.fieldOfView = _currentFov;

            Vector3 desiredPos;
            Vector3 lookTarget = Target.transform.position + Vector3.up * 1.35f + Target.transform.forward * 2.2f;

            if (Mode == CameraViewMode.DynamicChase)
            {
                float backDist = 6.8f + speedNorm * 1.4f;
                float height = 2.75f + speedNorm * 0.35f;
                Vector3 behind = -Target.transform.forward * backDist + Vector3.up * height;
                desiredPos = Target.transform.position + behind;
                transform.position = Vector3.SmoothDamp(transform.position, desiredPos, ref _smoothVel, 0.11f);
                Quaternion lookRot = Quaternion.LookRotation(lookTarget - transform.position, Vector3.up);
                // Subtle banking into drifts
                float bank = -Target.SteerInput * (Target.IsDrifting ? 4.5f : 1.5f);
                transform.rotation = Quaternion.Slerp(transform.rotation, lookRot * Quaternion.Euler(0f, 0f, bank), dt * 9f);
            }
            else if (Mode == CameraViewMode.HoodBumper)
            {
                transform.position = Target.transform.TransformPoint(new Vector3(0f, 1.32f, 1.15f));
                transform.rotation = Target.transform.rotation;
            }
            else
            {
                _orbitAngle += dt * 24f;
                float rad = _orbitAngle * Mathf.Deg2Rad;
                desiredPos = Target.transform.position + new Vector3(Mathf.Sin(rad) * 7.8f, 3.1f, Mathf.Cos(rad) * 7.8f);
                transform.position = Vector3.Lerp(transform.position, desiredPos, dt * 6f);
                transform.LookAt(Target.transform.position + Vector3.up * 1.0f);
            }

            if (_shakeIntensity > 0.01f)
            {
                transform.position += Random.insideUnitSphere * (_shakeIntensity * 0.28f);
                _shakeIntensity = Mathf.Max(0f, _shakeIntensity - dt * 3.2f);
            }
        }
    }
}
