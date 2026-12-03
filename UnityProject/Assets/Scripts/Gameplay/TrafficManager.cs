using System.Collections.Generic;
using UnityEngine;
using ApexCab.Core;
using ApexCab.World;

namespace ApexCab.Gameplay
{
    /// <summary>
    /// Spawns and updates 22 autonomous AI traffic cars cruising along city boulevards with smooth braking.
    /// </summary>
    public class TrafficManager : MonoBehaviour
    {
        private class TrafficCar
        {
            public Transform Root;
            public int RoadIndex;
            public bool AlongZ;
            public int Direction;
            public float Speed;
            public float BaseSpeed;
        }

        private readonly List<TrafficCar> _cars = new List<TrafficCar>();
        private MetroCityBuilder _city;
        private Transform _player;

        public void Initialize(MetroCityBuilder city, Transform player, int count = 22)
        {
            _city = city;
            _player = player;

            Color[] palette = {
                new Color(0.84f, 0.86f, 0.90f), new Color(0.18f, 0.24f, 0.34f),
                new Color(0.74f, 0.16f, 0.16f), new Color(0.14f, 0.42f, 0.58f),
                new Color(0.28f, 0.30f, 0.32f), new Color(0.66f, 0.56f, 0.36f)
            };
            var glassMat = MaterialFactory.CreatePbr("TrafficGlass", new Color(0.08f, 0.12f, 0.18f), 0.85f, 0.92f);
            var wheelMat = MaterialFactory.CreatePbr("TrafficWheel", new Color(0.10f, 0.10f, 0.12f), 0.2f, 0.3f);
            var headMat = MaterialFactory.CreateEmissive("TrafficHead", new Color(1.0f, 0.95f, 0.82f), 2.5f);
            var tailMat = MaterialFactory.CreateEmissive("TrafficTail", new Color(1.0f, 0.12f, 0.08f), 2.2f);

            var parent = new GameObject("AI_Traffic_Fleet").transform;
            parent.SetParent(transform, false);
            var rng = new System.Random(9001);

            for (int i = 0; i < count; i++)
            {
                bool alongZ = (i % 2 == 0);
                int rIdx = rng.Next(0, _city.RoadCenters.Count);
                int dir = rng.Next(2) == 0 ? 1 : -1;
                float roadCoord = _city.RoadCenters[rIdx];
                float laneOffset = dir > 0 ? 4.2f : -4.2f;
                float span = Mathf.Lerp(-MetroCityBuilder.HalfCity + 20f, MetroCityBuilder.HalfCity - 20f, (float)rng.NextDouble());

                Vector3 pos = alongZ
                    ? new Vector3(roadCoord + laneOffset, 0.02f, span)
                    : new Vector3(span, 0.02f, roadCoord - laneOffset);
                Quaternion rot = alongZ
                    ? Quaternion.LookRotation(Vector3.forward * dir, Vector3.up)
                    : Quaternion.LookRotation(Vector3.right * dir, Vector3.up);

                var bodyMat = MaterialFactory.CreatePbr("TrafficBody_" + i, palette[i % palette.Length], 0.55f, 0.78f);
                var go = BuildTrafficMesh(parent, i, bodyMat, glassMat, wheelMat, headMat, tailMat);
                go.transform.SetPositionAndRotation(pos, rot);

                float spd = 11f + (float)rng.NextDouble() * 8f;
                _cars.Add(new TrafficCar
                {
                    Root = go.transform,
                    RoadIndex = rIdx,
                    AlongZ = alongZ,
                    Direction = dir,
                    Speed = spd,
                    BaseSpeed = spd
                });
            }
        }

        private void Update()
        {
            if (_city == null) return;
            float dt = Time.deltaTime;
            float limit = MetroCityBuilder.HalfCity + 6f;

            for (int i = 0; i < _cars.Count; i++)
            {
                var c = _cars[i];
                bool blocked = false;
                Vector3 fwd = c.Root.forward;

                if (_player != null)
                {
                    Vector3 toP = _player.position - c.Root.position;
                    if (toP.sqrMagnitude < 169f && Vector3.Dot(fwd, toP.normalized) > 0.78f)
                        blocked = true;
                }

                if (!blocked)
                {
                    for (int j = 0; j < _cars.Count; j++)
                    {
                        if (i == j) continue;
                        Vector3 toOther = _cars[j].Root.position - c.Root.position;
                        if (toOther.sqrMagnitude < 144f && Vector3.Dot(fwd, toOther.normalized) > 0.85f)
                        {
                            blocked = true;
                            break;
                        }
                    }
                }

                float targetSpeed = blocked ? 0f : c.BaseSpeed;
                c.Speed = Mathf.Lerp(c.Speed, targetSpeed, dt * (blocked ? 6.5f : 2.5f));
                c.Root.position += fwd * (c.Speed * dt);

                Vector3 p = c.Root.position;
                if (c.AlongZ)
                {
                    if (p.z > limit) p.z = -limit;
                    else if (p.z < -limit) p.z = limit;
                }
                else
                {
                    if (p.x > limit) p.x = -limit;
                    else if (p.x < -limit) p.x = limit;
                }
                c.Root.position = p;
            }
        }

        private static GameObject BuildTrafficMesh(Transform parent, int idx, Material body, Material glass, Material wheel, Material head, Material tail)
        {
            var root = new GameObject("TrafficCar_" + idx);
            root.transform.SetParent(parent, false);

            var col = root.AddComponent<BoxCollider>();
            col.size = new Vector3(1.85f, 1.35f, 4.15f);
            col.center = new Vector3(0f, 0.72f, 0f);

            var chassis = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(chassis.GetComponent<Collider>());
            chassis.transform.SetParent(root.transform, false);
            chassis.transform.localPosition = new Vector3(0f, 0.56f, 0f);
            chassis.transform.localScale = new Vector3(1.85f, 0.62f, 4.15f);
            chassis.GetComponent<Renderer>().sharedMaterial = body;

            var cabin = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(cabin.GetComponent<Collider>());
            cabin.transform.SetParent(root.transform, false);
            cabin.transform.localPosition = new Vector3(0f, 1.06f, -0.15f);
            cabin.transform.localScale = new Vector3(1.56f, 0.50f, 2.15f);
            cabin.GetComponent<Renderer>().sharedMaterial = glass;

            var hl = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(hl.GetComponent<Collider>());
            hl.transform.SetParent(root.transform, false);
            hl.transform.localPosition = new Vector3(0f, 0.60f, 2.08f);
            hl.transform.localScale = new Vector3(1.55f, 0.14f, 0.04f);
            hl.GetComponent<Renderer>().sharedMaterial = head;

            var tl = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(tl.GetComponent<Collider>());
            tl.transform.SetParent(root.transform, false);
            tl.transform.localPosition = new Vector3(0f, 0.62f, -2.08f);
            tl.transform.localScale = new Vector3(1.55f, 0.14f, 0.04f);
            tl.GetComponent<Renderer>().sharedMaterial = tail;

            Vector3[] wp = { new Vector3(-0.88f, 0.32f, 1.25f), new Vector3(0.88f, 0.32f, 1.25f), new Vector3(-0.88f, 0.32f, -1.25f), new Vector3(0.88f, 0.32f, -1.25f) };
            foreach (var p in wp)
            {
                var w = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                Destroy(w.GetComponent<Collider>());
                w.transform.SetParent(root.transform, false);
                w.transform.localPosition = p;
                w.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                w.transform.localScale = new Vector3(0.64f, 0.22f, 0.64f);
                w.GetComponent<Renderer>().sharedMaterial = wheel;
            }
            return root;
        }
    }
}
