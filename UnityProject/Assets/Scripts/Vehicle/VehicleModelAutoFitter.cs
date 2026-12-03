using System.Collections.Generic;
using UnityEngine;
using ApexCab.Core;

namespace ApexCab.Vehicle
{
    public class FittedVehicleRig
    {
        public GameObject ModelRoot;
        public List<Transform> FrontWheels = new List<Transform>();
        public List<Transform> RearWheels = new List<Transform>();
        public Transform SteeringWheel;
        public Renderer TaxiSignRenderer;
        public Light LeftHeadlight;
        public Light RightHeadlight;
        public Renderer BrakeLightBar;
        public ParticleSystem DriftSmokeLeft;
        public ParticleSystem DriftSmokeRight;
        public ParticleSystem NitroFlameLeft;
        public ParticleSystem NitroFlameRight;
        public TrailRenderer SkidLeft;
        public TrailRenderer SkidRight;
        public Bounds LocalBounds;
    }

    /// <summary>
    /// Instantiates each GLB car prefab, normalizes its real-world meter scale and ground contact,
    /// discovers wheel transforms for spinning/steering, and attaches taxi roof beacon, headlights,
    /// brake lights, skid trails, drift smoke, and nitro flames.
    /// </summary>
    public static class VehicleModelAutoFitter
    {
        public static FittedVehicleRig BuildVehicleVisual(Transform parent, VehicleSpec spec)
        {
            var rig = new FittedVehicleRig();
            GameObject holder = new GameObject("Visual_" + spec.DisplayName.Replace(" ", "_"));
            holder.transform.SetParent(parent, false);
            rig.ModelRoot = holder;

            GameObject prefab = Resources.Load<GameObject>(spec.ResourcePath);
            GameObject instance;
            if (prefab != null)
            {
                instance = Object.Instantiate(prefab, holder.transform);
                instance.name = "GLB_Model";
                // Remove any stray colliders inside imported GLB so physics uses our tuned BoxCollider
                foreach (var col in instance.GetComponentsInChildren<Collider>(true))
                    Object.Destroy(col);
            }
            else
            {
                Debug.LogWarning($"[ApexCab] GLB prefab '{spec.ResourcePath}' not yet imported by glTFast; building sculpted fallback mesh.");
                instance = BuildSculptedFallback(spec);
                instance.transform.SetParent(holder.transform, false);
            }

            // Compute combined renderer bounds in holder local space
            Bounds combined = ComputeCombinedBounds(instance, holder.transform);
            float maxHorizontal = Mathf.Max(combined.size.x, combined.size.z);
            if (maxHorizontal > 0.0001f)
            {
                // Rotate 90 degrees if model is aligned along X instead of Z
                if (combined.size.x > combined.size.z * 1.15f)
                {
                    instance.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
                    combined = ComputeCombinedBounds(instance, holder.transform);
                }

                float scaleFactor = spec.TargetLengthMeters / Mathf.Max(0.01f, combined.size.z);
                instance.transform.localScale *= scaleFactor;
                combined = ComputeCombinedBounds(instance, holder.transform);

                // Center X/Z and place bottom of tires flush on y = 0.02m
                Vector3 offset = new Vector3(-combined.center.x, -combined.min.y + 0.02f, -combined.center.z);
                instance.transform.localPosition += offset;
                combined = ComputeCombinedBounds(instance, holder.transform);
            }

            rig.LocalBounds = combined;

            // Enable shadows on all car meshes
            foreach (var r in instance.GetComponentsInChildren<Renderer>(true))
            {
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                r.receiveShadows = true;
            }

            // Discover wheel transforms for spin & steering
            DiscoverWheels(instance.transform, rig);

            // Attach Taxi Roof Light Sign
            AttachTaxiRoofBeacon(holder.transform, combined, spec, rig);

            // Attach Headlights, Brake Lights, Drift Smoke, Nitro Flames, Skid Trails
            AttachLightsAndVfx(holder.transform, combined, spec, rig);

            return rig;
        }

        private static Bounds ComputeCombinedBounds(GameObject go, Transform relativeTo)
        {
            var renderers = go.GetComponentsInChildren<Renderer>(true);
            bool hasBounds = false;
            Bounds b = new Bounds(Vector3.zero, Vector3.one);
            foreach (var r in renderers)
            {
                Bounds wb = r.bounds;
                Vector3 c = relativeTo.InverseTransformPoint(wb.center);
                Vector3 e = wb.extents;
                // Transform extents safely
                Vector3 localExt = new Vector3(
                    Mathf.Abs(e.x),
                    Mathf.Abs(e.y),
                    Mathf.Abs(e.z));
                Bounds lb = new Bounds(c, localExt * 2f);
                if (!hasBounds)
                {
                    b = lb;
                    hasBounds = true;
                }
                else
                {
                    b.Encapsulate(lb);
                }
            }
            return b;
        }

        private static void DiscoverWheels(Transform root, FittedVehicleRig rig)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                string n = t.name.ToLowerInvariant();
                if (n.Contains("steering"))
                {
                    rig.SteeringWheel = t;
                    continue;
                }
                if (n.Contains("spare")) continue;

                if (n.Contains("wheel_fl") || n.Contains("wheel_fr") || n.Contains("frontwheel"))
                {
                    rig.FrontWheels.Add(t);
                }
                else if (n.Contains("wheel_rl") || n.Contains("wheel_rr") || n.Contains("backwheel") || n.Contains("rearwheel"))
                {
                    rig.RearWheels.Add(t);
                }
            }
        }

        private static void AttachTaxiRoofBeacon(Transform parent, Bounds b, VehicleSpec spec, FittedVehicleRig rig)
        {
            GameObject signRoot = new GameObject("TaxiRoofBeacon");
            signRoot.transform.SetParent(parent, false);
            float roofY = b.max.y + 0.08f;
            float roofZ = b.center.z - b.size.z * 0.04f;
            signRoot.transform.localPosition = new Vector3(0f, roofY, roofZ);

            // Base magnetic mount
            var mount = GameObject.CreatePrimitive(PrimitiveType.Cube);
            mount.name = "TaxiMount";
            Object.Destroy(mount.GetComponent<Collider>());
            mount.transform.SetParent(signRoot.transform, false);
            mount.transform.localPosition = new Vector3(0f, -0.05f, 0f);
            mount.transform.localScale = new Vector3(0.68f, 0.05f, 0.24f);
            mount.GetComponent<Renderer>().sharedMaterial = MaterialFactory.CreatePbr("TaxiMountMat", new Color(0.12f, 0.13f, 0.15f), 0.5f, 0.6f);

            // Illuminated TAXI housing
            var housing = GameObject.CreatePrimitive(PrimitiveType.Cube);
            housing.name = "TaxiGlowSign";
            Object.Destroy(housing.GetComponent<Collider>());
            housing.transform.SetParent(signRoot.transform, false);
            housing.transform.localPosition = new Vector3(0f, 0.04f, 0f);
            housing.transform.localScale = new Vector3(0.62f, 0.15f, 0.20f);
            var signMat = MaterialFactory.CreateEmissive("TaxiSignEmissive", new Color(0.18f, 1.0f, 0.42f), 2.8f);
            housing.GetComponent<Renderer>().sharedMaterial = signMat;
            rig.TaxiSignRenderer = housing.GetComponent<Renderer>();
        }

        private static void AttachLightsAndVfx(Transform parent, Bounds b, VehicleSpec spec, FittedVehicleRig rig)
        {
            float halfW = Mathf.Clamp(b.extents.x * 0.62f, 0.52f, 0.92f);
            float frontZ = b.max.z - 0.08f;
            float rearZ = b.min.z + 0.08f;
            float lightY = Mathf.Clamp(b.size.y * 0.36f, 0.48f, 0.85f);

            // Dual Spotlight Headlights
            rig.LeftHeadlight = CreateHeadlight(parent, "Headlight_L", new Vector3(-halfW, lightY, frontZ));
            rig.RightHeadlight = CreateHeadlight(parent, "Headlight_R", new Vector3(halfW, lightY, frontZ));

            // Reactive Brake Light Strip
            var brake = GameObject.CreatePrimitive(PrimitiveType.Cube);
            brake.name = "ReactiveBrakeBar";
            Object.Destroy(brake.GetComponent<Collider>());
            brake.transform.SetParent(parent, false);
            brake.transform.localPosition = new Vector3(0f, lightY, rearZ - 0.02f);
            brake.transform.localScale = new Vector3(halfW * 1.45f, 0.08f, 0.04f);
            brake.GetComponent<Renderer>().sharedMaterial = MaterialFactory.CreateEmissive("BrakeBarMat", new Color(0.75f, 0.04f, 0.04f), 0.6f);
            rig.BrakeLightBar = brake.GetComponent<Renderer>();

            // Tire Skid Trails (rear wheels)
            float rearAxleZ = b.min.z + b.size.z * 0.22f;
            rig.SkidLeft = CreateSkidTrail(parent, "Skid_L", new Vector3(-halfW, 0.045f, rearAxleZ));
            rig.SkidRight = CreateSkidTrail(parent, "Skid_R", new Vector3(halfW, 0.045f, rearAxleZ));

            // Drift Tire Smoke
            rig.DriftSmokeLeft = CreateSmokeEmitter(parent, "Smoke_L", new Vector3(-halfW, 0.15f, rearAxleZ));
            rig.DriftSmokeRight = CreateSmokeEmitter(parent, "Smoke_R", new Vector3(halfW, 0.15f, rearAxleZ));

            // Nitro Exhaust Flames
            rig.NitroFlameLeft = CreateNitroEmitter(parent, "Nitro_L", new Vector3(-halfW * 0.55f, 0.28f, rearZ - 0.06f), spec.AccentColor);
            rig.NitroFlameRight = CreateNitroEmitter(parent, "Nitro_R", new Vector3(halfW * 0.55f, 0.28f, rearZ - 0.06f), spec.AccentColor);
        }

        private static Light CreateHeadlight(Transform parent, string name, Vector3 localPos)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(7f, 0f, 0f);
            var l = go.AddComponent<Light>();
            l.type = LightType.Spot;
            l.range = 42f;
            l.spotAngle = 58f;
            l.intensity = 4.5f;
            l.color = new Color(1.0f, 0.96f, 0.86f);
            l.shadows = LightShadows.None;
            return l;
        }

        private static TrailRenderer CreateSkidTrail(Transform parent, string name, Vector3 localPos)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var tr = go.AddComponent<TrailRenderer>();
            tr.time = 3.2f;
            tr.startWidth = 0.24f;
            tr.endWidth = 0.20f;
            tr.minVertexDistance = 0.25f;
            tr.emitting = false;
            tr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            tr.sharedMaterial = MaterialFactory.CreateTransparentGlow("SkidMat", new Color(0.06f, 0.06f, 0.07f, 0.72f));
            return tr;
        }

        private static ParticleSystem CreateSmokeEmitter(Transform parent, string name, Vector3 localPos)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.startLifetime = 0.75f;
            main.startSpeed = 1.4f;
            main.startSize = 0.55f;
            main.startColor = new Color(0.82f, 0.85f, 0.90f, 0.42f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission;
            em.rateOverTime = 0f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.18f;
            var rend = go.GetComponent<ParticleSystemRenderer>();
            rend.sharedMaterial = MaterialFactory.CreateTransparentGlow("SmokeMat", new Color(0.85f, 0.88f, 0.92f, 0.4f));
            return ps;
        }

        private static ParticleSystem CreateNitroEmitter(Transform parent, string name, Vector3 localPos, Color accent)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.startLifetime = 0.22f;
            main.startSpeed = 9.5f;
            main.startSize = 0.32f;
            main.startColor = accent;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission;
            em.rateOverTime = 0f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 10f;
            shape.radius = 0.08f;
            var rend = go.GetComponent<ParticleSystemRenderer>();
            rend.sharedMaterial = MaterialFactory.CreateEmissive("NitroFlameMat", accent, 4.0f);
            return ps;
        }

        private static GameObject BuildSculptedFallback(VehicleSpec spec)
        {
            GameObject root = new GameObject("FallbackCar");
            var bodyMat = MaterialFactory.CreatePbr("FallbackBody", spec.FallbackBodyColor, 0.65f, 0.82f);
            var glassMat = MaterialFactory.CreatePbr("FallbackGlass", new Color(0.08f, 0.14f, 0.22f), 0.9f, 0.95f);
            var wheelMat = MaterialFactory.CreatePbr("FallbackWheel", new Color(0.10f, 0.10f, 0.12f), 0.2f, 0.35f);

            var chassis = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.Destroy(chassis.GetComponent<Collider>());
            chassis.transform.SetParent(root.transform, false);
            chassis.transform.localPosition = new Vector3(0f, 0.56f, 0f);
            chassis.transform.localScale = new Vector3(1.92f, 0.64f, spec.TargetLengthMeters);
            chassis.GetComponent<Renderer>().sharedMaterial = bodyMat;

            var cabin = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.Destroy(cabin.GetComponent<Collider>());
            cabin.transform.SetParent(root.transform, false);
            cabin.transform.localPosition = new Vector3(0f, 1.08f, -0.18f);
            cabin.transform.localScale = new Vector3(1.62f, 0.52f, spec.TargetLengthMeters * 0.52f);
            cabin.GetComponent<Renderer>().sharedMaterial = glassMat;

            Vector3[] wPos = {
                new Vector3(-0.92f, 0.34f, spec.TargetLengthMeters * 0.31f),
                new Vector3(0.92f, 0.34f, spec.TargetLengthMeters * 0.31f),
                new Vector3(-0.92f, 0.34f, -spec.TargetLengthMeters * 0.31f),
                new Vector3(0.92f, 0.34f, -spec.TargetLengthMeters * 0.31f)
            };
            string[] wNames = { "Wheel_FL", "Wheel_FR", "Wheel_RL", "Wheel_RR" };
            for (int i = 0; i < 4; i++)
            {
                var w = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                w.name = wNames[i];
                Object.Destroy(w.GetComponent<Collider>());
                w.transform.SetParent(root.transform, false);
                w.transform.localPosition = wPos[i];
                w.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                w.transform.localScale = new Vector3(0.68f, 0.24f, 0.68f);
                w.GetComponent<Renderer>().sharedMaterial = wheelMat;
            }
            return root;
        }
    }
}
