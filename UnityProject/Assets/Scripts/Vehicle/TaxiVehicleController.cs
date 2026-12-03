using System;
using UnityEngine;
using ApexCab.UI;

namespace ApexCab.Vehicle
{
    /// <summary>
    /// Responsive arcade-sim taxi vehicle physics with speed-sensitive steering, handbrake drifting,
    /// nitro boost, weather grip modulation, wheel spin/steer animation, and collision impact events.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class TaxiVehicleController : MonoBehaviour
    {
        public VehicleSpec CurrentSpec { get; private set; }
        public FittedVehicleRig CurrentRig { get; private set; }
        public Rigidbody Rb { get; private set; }

        public float SpeedKmh { get; private set; }
        public float NormalizedRpm { get; private set; }
        public int CurrentGear { get; private set; } = 1;
        public float NitroAmount { get; private set; } = 100f;
        public bool IsDrifting { get; private set; }
        public bool IsNitroActive { get; private set; }
        public bool IsBraking { get; private set; }
        public bool HeadlightsOn { get; private set; } = true;
        public float SteerInput { get; private set; }
        public float ThrottleInput { get; private set; }

        public float RainWetness { get; set; } = 0f;
        public int EngineUpgradeLevel { get; set; } = 0;
        public int NitroUpgradeLevel { get; set; } = 0;
        public bool InputEnabled { get; set; } = true;

        public event Action<float> OnCollisionImpact;
        public event Action<float> OnDriftStyleTick;
        public event Action OnHornPressed;

        private BoxCollider _bodyCollider;
        private float _wheelSpinAngle;
        private float _currentSteerAngle;
        private float _lastCollisionTime;

        private void Awake()
        {
            Rb = GetComponent<Rigidbody>();
            Rb.interpolation = RigidbodyInterpolation.Interpolate;
            Rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
#if UNITY_6000_0_OR_NEWER
            Rb.linearDamping = 0.08f;
            Rb.angularDamping = 2.6f;
#else
            Rb.drag = 0.08f;
            Rb.angularDrag = 2.6f;
#endif

            _bodyCollider = gameObject.GetComponent<BoxCollider>();
            if (_bodyCollider == null)
                _bodyCollider = gameObject.AddComponent<BoxCollider>();

#if UNITY_6000_0_OR_NEWER
            var physMat = new PhysicsMaterial("TaxiChassisPhys")
            {
                dynamicFriction = 0.15f,
                staticFriction = 0.15f,
                bounciness = 0.12f,
                frictionCombine = PhysicsMaterialCombine.Minimum
            };
#else
            var physMat = new PhysicMaterial("TaxiChassisPhys")
            {
                dynamicFriction = 0.15f,
                staticFriction = 0.15f,
                bounciness = 0.12f,
                frictionCombine = PhysicMaterialCombine.Minimum
            };
#endif
            _bodyCollider.material = physMat;
        }

        public void EquipVehicle(VehicleSpec spec, int engineLevel, int nitroLevel)
        {
            CurrentSpec = spec;
            EngineUpgradeLevel = engineLevel;
            NitroUpgradeLevel = nitroLevel;

            if (CurrentRig != null && CurrentRig.ModelRoot != null)
                Destroy(CurrentRig.ModelRoot);

            CurrentRig = VehicleModelAutoFitter.BuildVehicleVisual(transform, spec);

            Rb.mass = spec.MassKg;
            Rb.centerOfMass = new Vector3(0f, 0.35f, 0.05f);

            Bounds b = CurrentRig.LocalBounds;
            _bodyCollider.size = new Vector3(
                Mathf.Clamp(b.size.x * 0.90f, 1.6f, 2.3f),
                Mathf.Clamp(b.size.y * 0.85f, 1.1f, 2.2f),
                Mathf.Clamp(b.size.z * 0.94f, 3.8f, 5.6f));
            _bodyCollider.center = new Vector3(0f, _bodyCollider.size.y * 0.5f + 0.06f, 0f);

            SetHeadlights(HeadlightsOn);
        }

        public void SetTaxiBeaconColor(Color color)
        {
            if (CurrentRig?.TaxiSignRenderer != null)
            {
                var mat = CurrentRig.TaxiSignRenderer.material;
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
                else mat.color = color;
                if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", color * 2.8f);
            }
        }

        public void SetHeadlights(bool on)
        {
            HeadlightsOn = on;
            if (CurrentRig?.LeftHeadlight != null) CurrentRig.LeftHeadlight.enabled = on;
            if (CurrentRig?.RightHeadlight != null) CurrentRig.RightHeadlight.enabled = on;
        }

        public void PressHorn()
        {
            OnHornPressed?.Invoke();
        }

        private void Update()
        {
            if (!InputEnabled)
            {
                ThrottleInput = 0f;
                SteerInput = 0f;
                AndroidTouchControls.ClearInput();
                IsDrifting = false;
                IsNitroActive = false;
                return;
            }

            bool touchActive = AndroidTouchControls.ControlsEnabled;
            float touchThrottle = AndroidTouchControls.Throttle;
            float touchSteer = AndroidTouchControls.Steer;
            ThrottleInput = touchActive ? touchThrottle : Input.GetAxis("Vertical");
            SteerInput = touchActive ? touchSteer : Input.GetAxis("Horizontal");

            if (Input.GetKeyDown(KeyCode.L)) SetHeadlights(!HeadlightsOn);
            if (Input.GetKeyDown(KeyCode.H)) PressHorn();
            if (Input.GetKeyDown(KeyCode.F)) RecoverOrientation();

            bool handbrake = (touchActive && AndroidTouchControls.HandbrakeHeld) || Input.GetKey(KeyCode.Space);
            bool nitroKey = (touchActive && AndroidTouchControls.NitroHeld) || Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);

            IsNitroActive = nitroKey && NitroAmount > 4f && ThrottleInput > 0.1f;
            if (IsNitroActive)
                NitroAmount = Mathf.Max(0f, NitroAmount - (24f - NitroUpgradeLevel * 2.5f) * Time.deltaTime);
            else
                NitroAmount = Mathf.Min(100f, NitroAmount + (9f + (IsDrifting ? 14f : 0f)) * Time.deltaTime);

            UpdateVisuals(handbrake);
        }

        private void FixedUpdate()
        {
            if (CurrentSpec == null) return;

            Vector3 localVel = transform.InverseTransformDirection(GetVel());
            float forwardSpeed = localVel.z;
            float lateralSpeed = localVel.x;
            SpeedKmh = Mathf.Abs(forwardSpeed) * 3.6f;

            bool grounded = Physics.Raycast(transform.position + Vector3.up * 0.4f, Vector3.down, 1.15f);
            bool handbrake = InputEnabled && ((AndroidTouchControls.ControlsEnabled && AndroidTouchControls.HandbrakeHeld) || Input.GetKey(KeyCode.Space));

            float upgradeSpeedMult = 1f + EngineUpgradeLevel * 0.08f;
            float maxSpeedMs = (CurrentSpec.MaxSpeedKmh * upgradeSpeedMult / 3.6f) * (IsNitroActive ? CurrentSpec.NitroBoostMultiplier : 1f);
            float accel = CurrentSpec.Acceleration * (1f + EngineUpgradeLevel * 0.10f) * (IsNitroActive ? 1.45f : 1f);

            // Detect off-road (park grass) speed drag mitigated by OffroadPenaltyResistance
            bool onPark = Mathf.Abs(transform.position.x) < 52f && Mathf.Abs(transform.position.z) < 52f;
            if (onPark)
            {
                float dragFactor = Mathf.Lerp(0.68f, 1.0f, CurrentSpec.OffroadPenaltyResistance);
                maxSpeedMs *= dragFactor;
            }

            IsBraking = false;
            if (grounded)
            {
                // Acceleration & Braking
                if (ThrottleInput > 0.05f)
                {
                    if (forwardSpeed < -1f)
                    {
                        Rb.AddForce(transform.forward * (CurrentSpec.BrakeForce * Rb.mass * 0.7f));
                        IsBraking = true;
                    }
                    else if (forwardSpeed < maxSpeedMs)
                    {
                        Rb.AddForce(transform.forward * (ThrottleInput * accel * Rb.mass));
                    }
                }
                else if (ThrottleInput < -0.05f)
                {
                    if (forwardSpeed > 1.2f)
                    {
                        Rb.AddForce(-transform.forward * (CurrentSpec.BrakeForce * Rb.mass));
                        IsBraking = true;
                    }
                    else if (forwardSpeed > -maxSpeedMs * 0.38f)
                    {
                        Rb.AddForce(transform.forward * (ThrottleInput * accel * 0.55f * Rb.mass));
                    }
                }
                else
                {
                    // Gentle engine braking
                    Rb.AddForce(-transform.forward * (forwardSpeed * 0.45f * Rb.mass));
                }

                if (handbrake)
                {
                    IsBraking = true;
                    Rb.AddForce(-transform.forward * (Mathf.Sign(forwardSpeed) * CurrentSpec.BrakeForce * 0.45f * Rb.mass));
                }

                // Speed-sensitive steering
                float speedFactor = Mathf.Clamp01(Mathf.Abs(forwardSpeed) / 7f);
                float highSpeedDamp = Mathf.Lerp(1.0f, 0.52f, Mathf.Clamp01(SpeedKmh / 220f));
                float dirSign = forwardSpeed >= -0.2f ? 1f : -1f;
                float turnRate = SteerInput * dirSign * speedFactor * highSpeedDamp * CurrentSpec.HandlingResponsiveness * (handbrake ? 1.32f : 1.0f);
                Quaternion deltaRot = Quaternion.Euler(0f, turnRate * 92f * Time.fixedDeltaTime, 0f);
                Rb.MoveRotation(Rb.rotation * deltaRot);

                // Lateral tire grip (modulated by handbrake drift & rain wetness)
                float rainSlip = RainWetness * (1f - CurrentSpec.RainGripBonus) * 0.35f;
                float grip = (handbrake ? CurrentSpec.DriftGripFactor : 0.92f) * (1f - rainSlip);
                Vector3 sideFriction = -transform.right * (lateralSpeed * grip * 8.5f * Rb.mass);
                Rb.AddForce(sideFriction);

                // Downforce for high-speed stability
                Rb.AddForce(Vector3.down * (SpeedKmh * 12f));

                IsDrifting = SpeedKmh > 28f && (handbrake || Mathf.Abs(lateralSpeed) > 5.2f);
                if (IsDrifting) OnDriftStyleTick?.Invoke(Time.fixedDeltaTime * Mathf.Abs(lateralSpeed));
            }
            else
            {
                IsDrifting = false;
            }

            // Keep chassis upright gently
            Vector3 euler = Rb.rotation.eulerAngles;
            float pitch = Mathf.DeltaAngle(0f, euler.x);
            float roll = Mathf.DeltaAngle(0f, euler.z);
            if (Mathf.Abs(pitch) > 20f || Mathf.Abs(roll) > 25f)
            {
                Quaternion upright = Quaternion.Euler(0f, euler.y, 0f);
                Rb.MoveRotation(Quaternion.Slerp(Rb.rotation, upright, Time.fixedDeltaTime * 2.5f));
            }

            // Compute Gear & RPM for HUD and Audio
            float speedRatio = Mathf.Clamp01(SpeedKmh / Mathf.Max(60f, CurrentSpec.MaxSpeedKmh));
            CurrentGear = forwardSpeed < -0.8f ? 0 : Mathf.Clamp(Mathf.FloorToInt(speedRatio * 5.99f) + 1, 1, 6);
            float gearSegment = (speedRatio * 6f) % 1f;
            NormalizedRpm = Mathf.Clamp01(0.18f + gearSegment * 0.72f + (IsNitroActive ? 0.12f : 0f));
        }

        private void UpdateVisuals(bool handbrake)
        {
            if (CurrentRig == null) return;

            float spinDelta = (SpeedKmh / 3.6f) * 2.4f * Mathf.Rad2Deg * Time.deltaTime;
            if (Vector3.Dot(GetVel(), transform.forward) < -0.2f) spinDelta = -spinDelta;
            _wheelSpinAngle += spinDelta;
            _currentSteerAngle = Mathf.Lerp(_currentSteerAngle, SteerInput * 28f, Time.deltaTime * 10f);

            foreach (var w in CurrentRig.FrontWheels)
            {
                if (w == null) continue;
                w.localRotation = Quaternion.Euler(_wheelSpinAngle, _currentSteerAngle, 0f);
            }
            foreach (var w in CurrentRig.RearWheels)
            {
                if (w == null) continue;
                w.localRotation = Quaternion.Euler(_wheelSpinAngle, 0f, 0f);
            }

            // Reactive brake light bar glow
            if (CurrentRig.BrakeLightBar != null)
            {
                var mat = CurrentRig.BrakeLightBar.material;
                Color c = IsBraking ? new Color(1.0f, 0.08f, 0.05f) : new Color(0.55f, 0.02f, 0.02f);
                float glow = IsBraking ? 4.2f : 0.7f;
                if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", c * glow);
            }

            // Skid trails & drift smoke
            bool emitSkid = IsDrifting || (handbrake && SpeedKmh > 18f);
            if (CurrentRig.SkidLeft != null) CurrentRig.SkidLeft.emitting = emitSkid;
            if (CurrentRig.SkidRight != null) CurrentRig.SkidRight.emitting = emitSkid;

            SetParticleRate(CurrentRig.DriftSmokeLeft, emitSkid ? 35f : 0f);
            SetParticleRate(CurrentRig.DriftSmokeRight, emitSkid ? 35f : 0f);
            SetParticleRate(CurrentRig.NitroFlameLeft, IsNitroActive ? 65f : 0f);
            SetParticleRate(CurrentRig.NitroFlameRight, IsNitroActive ? 65f : 0f);
        }

        private static void SetParticleRate(ParticleSystem ps, float rate)
        {
            if (ps == null) return;
            var em = ps.emission;
            em.rateOverTime = rate;
        }

        public void RecoverOrientation()
        {
            transform.position += Vector3.up * 1.4f;
            transform.rotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
            SetVel(Vector3.zero);
            Rb.angularVelocity = Vector3.zero;
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (Time.time - _lastCollisionTime < 0.35f) return;
            float impulse = collision.relativeVelocity.magnitude;
            if (impulse > 4.5f)
            {
                _lastCollisionTime = Time.time;
                OnCollisionImpact?.Invoke(impulse);
            }
        }

        private Vector3 GetVel()
        {
#if UNITY_6000_0_OR_NEWER
            return Rb.linearVelocity;
#else
            return Rb.velocity;
#endif
        }

        private void SetVel(Vector3 v)
        {
#if UNITY_6000_0_OR_NEWER
            Rb.linearVelocity = v;
#else
            Rb.velocity = v;
#endif
        }
    }
}
