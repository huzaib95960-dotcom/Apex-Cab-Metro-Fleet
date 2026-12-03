using System.Collections.Generic;
using UnityEngine;
using ApexCab.Core;

namespace ApexCab.World
{
    public class TaxiLandmark
    {
        public string Name;
        public string District;
        public Vector3 Position;
        public Vector3 FacingForward;
    }

    /// <summary>
    /// Procedurally constructs a 4-district 3D metropolis (Neon Downtown, Emerald Central Park,
    /// Harbor Marina, Uptown & Industrial Loop) with 1024px PBR asphalt/crosswalks, raised sidewalks,
    /// stepped architectural towers with lit windows, streetlamps, trees, waterfront, and 28 taxi stops.
    /// </summary>
    public class MetroCityBuilder : MonoBehaviour
    {
        public const int GridBlocks = 6; // 6x6 blocks => 7x7 avenues
        public const float BlockSpacing = 96f;
        public const float RoadWidth = 18f;
        public const float HalfCity = (GridBlocks * BlockSpacing) * 0.5f;

        public List<TaxiLandmark> Landmarks { get; private set; } = new List<TaxiLandmark>();
        public List<Light> StreetLampLights { get; private set; } = new List<Light>();
        public List<Material> EmissiveWindowMaterials { get; private set; } = new List<Material>();
        public List<Material> StreetLampBulbMaterials { get; private set; } = new List<Material>();
        public List<float> RoadCenters { get; private set; } = new List<float>();

        public string GetDistrictAt(Vector3 pos)
        {
            if (Mathf.Abs(pos.x) < 58f && Mathf.Abs(pos.z) < 58f) return "Emerald Central Park";
            if (pos.z < -HalfCity + 95f) return "Harbor Marina";
            if (pos.x >= 0f && pos.z >= 0f) return "Neon Downtown";
            if (pos.x < 0f && pos.z >= 0f) return "Uptown Heights";
            return "Industrial Highway Loop";
        }

        public void BuildCity()
        {
            Landmarks.Clear();
            StreetLampLights.Clear();
            EmissiveWindowMaterials.Clear();
            StreetLampBulbMaterials.Clear();
            RoadCenters.Clear();

            var root = new GameObject("MetroCity_World").transform;
            root.SetParent(transform, false);

            // Materials
            var roadMat = MaterialFactory.CreatePbr("RoadAsphaltMat", Color.white, 0.05f, 0.34f, "road_asphalt_albedo", "road_asphalt_normal", null, null, new Vector2(1f, 3f));
            var roadMatH = MaterialFactory.CreatePbr("RoadAsphaltMatH", Color.white, 0.05f, 0.34f, "road_asphalt_albedo", "road_asphalt_normal", null, null, new Vector2(1f, 3f));
            var intMat = MaterialFactory.CreatePbr("IntersectionMat", Color.white, 0.05f, 0.36f, "intersection_asphalt_albedo", "road_asphalt_normal");
            var sidewalkMat = MaterialFactory.CreatePbr("SidewalkMat", Color.white, 0.02f, 0.28f, "sidewalk_paver_albedo", "sidewalk_paver_normal", null, null, new Vector2(6f, 6f));
            var grassMat = MaterialFactory.CreatePbr("ParkGrassMat", Color.white, 0.0f, 0.18f, "park_grass_albedo", null, null, null, new Vector2(8f, 8f));
            var waterMat = MaterialFactory.CreatePbr("HarborWaterMat", new Color(0.05f, 0.24f, 0.42f), 0.72f, 0.94f);
            var poleMat = MaterialFactory.CreatePbr("PoleMetalMat", new Color(0.18f, 0.20f, 0.24f), 0.75f, 0.65f);
            var bulbMat = MaterialFactory.CreateEmissive("LampBulbMat", new Color(1.0f, 0.86f, 0.58f), 2.5f);
            StreetLampBulbMaterials.Add(bulbMat);

            var glassMatA = MaterialFactory.CreatePbr("GlassTowerA", new Color(0.86f, 0.92f, 1.0f), 0.78f, 0.88f, "building_glass_albedo", null, "building_glass_emission", new Color(1.0f, 0.95f, 0.85f) * 1.4f, new Vector2(2f, 4f));
            var glassMatB = MaterialFactory.CreatePbr("GlassTowerB", new Color(0.75f, 0.88f, 0.98f), 0.82f, 0.90f, "building_glass_albedo", null, "building_glass_emission", new Color(0.75f, 0.92f, 1.0f) * 1.4f, new Vector2(2f, 3f));
            var concMatA = MaterialFactory.CreatePbr("ConcreteTowerA", new Color(0.95f, 0.93f, 0.90f), 0.12f, 0.35f, "building_concrete_albedo", null, "building_concrete_emission", new Color(1.0f, 0.88f, 0.68f) * 1.3f, new Vector2(2f, 3f));
            var concMatB = MaterialFactory.CreatePbr("ConcreteTowerB", new Color(0.82f, 0.84f, 0.88f), 0.18f, 0.40f, "building_concrete_albedo", null, "building_concrete_emission", new Color(0.95f, 0.88f, 0.75f) * 1.2f, new Vector2(2f, 2f));
            var trimMat = MaterialFactory.CreatePbr("RoofTrimMat", new Color(0.22f, 0.24f, 0.28f), 0.45f, 0.50f);
            var trunkMat = MaterialFactory.CreatePbr("TreeTrunkMat", new Color(0.32f, 0.22f, 0.14f), 0.0f, 0.20f);
            var foliageMat = MaterialFactory.CreatePbr("TreeFoliageMat", new Color(0.16f, 0.44f, 0.20f), 0.0f, 0.24f);
            var neonCyan = MaterialFactory.CreateEmissive("NeonCyan", new Color(0.10f, 0.90f, 1.0f), 3.0f);
            var neonGold = MaterialFactory.CreateEmissive("NeonGold", new Color(1.0f, 0.76f, 0.15f), 3.0f);
            var neonMagenta = MaterialFactory.CreateEmissive("NeonMagenta", new Color(1.0f, 0.22f, 0.68f), 3.0f);

            EmissiveWindowMaterials.Add(glassMatA);
            EmissiveWindowMaterials.Add(glassMatB);
            EmissiveWindowMaterials.Add(concMatA);
            EmissiveWindowMaterials.Add(concMatB);

            // Base foundation collider plane
            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.name = "CityBaseFoundation";
            ground.transform.SetParent(root, false);
            ground.transform.position = new Vector3(0f, -0.5f, 0f);
            ground.transform.localScale = new Vector3(HalfCity * 2.4f, 1f, HalfCity * 2.4f);
            ground.GetComponent<Renderer>().sharedMaterial = MaterialFactory.CreatePbr("SubGroundMat", new Color(0.14f, 0.15f, 0.17f), 0f, 0.2f);

            // Compute road center lines
            for (int i = 0; i <= GridBlocks; i++)
                RoadCenters.Add(-HalfCity + i * BlockSpacing);

            // Build intersections and road segments
            var roadsParent = new GameObject("RoadsAndIntersections").transform;
            roadsParent.SetParent(root, false);

            for (int ix = 0; ix < RoadCenters.Count; ix++)
            {
                for (int iz = 0; iz < RoadCenters.Count; iz++)
                {
                    float rx = RoadCenters[ix];
                    float rz = RoadCenters[iz];

                    // Intersection quad
                    var inter = GameObject.CreatePrimitive(PrimitiveType.Quad);
                    inter.name = $"Int_{ix}_{iz}";
                    Destroy(inter.GetComponent<Collider>());
                    inter.transform.SetParent(roadsParent, false);
                    inter.transform.position = new Vector3(rx, 0.015f, rz);
                    inter.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                    inter.transform.localScale = new Vector3(RoadWidth, RoadWidth, 1f);
                    inter.GetComponent<Renderer>().sharedMaterial = intMat;

                    // Vertical road segment (Z)
                    if (iz < RoadCenters.Count - 1)
                    {
                        float segLen = BlockSpacing - RoadWidth;
                        var seg = GameObject.CreatePrimitive(PrimitiveType.Quad);
                        seg.name = $"RoadZ_{ix}_{iz}";
                        Destroy(seg.GetComponent<Collider>());
                        seg.transform.SetParent(roadsParent, false);
                        seg.transform.position = new Vector3(rx, 0.014f, rz + BlockSpacing * 0.5f);
                        seg.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                        seg.transform.localScale = new Vector3(RoadWidth, segLen, 1f);
                        seg.GetComponent<Renderer>().sharedMaterial = roadMat;
                    }

                    // Horizontal road segment (X)
                    if (ix < RoadCenters.Count - 1)
                    {
                        float segLen = BlockSpacing - RoadWidth;
                        var seg = GameObject.CreatePrimitive(PrimitiveType.Quad);
                        seg.name = $"RoadX_{ix}_{iz}";
                        Destroy(seg.GetComponent<Collider>());
                        seg.transform.SetParent(roadsParent, false);
                        seg.transform.position = new Vector3(rx + BlockSpacing * 0.5f, 0.014f, rz);
                        seg.transform.rotation = Quaternion.Euler(90f, 90f, 0f);
                        seg.transform.localScale = new Vector3(RoadWidth, segLen, 1f);
                        seg.GetComponent<Renderer>().sharedMaterial = roadMatH;
                    }

                    // Streetlamp on alternating corners (keeps real-time point light budget crisp)
                    if ((ix + iz) % 2 == 0)
                    {
                        bool addLight = (ix % 2 == 0 && iz % 2 == 0);
                        SpawnStreetLamp(roadsParent, new Vector3(rx + RoadWidth * 0.5f + 1.2f, 0f, rz + RoadWidth * 0.5f + 1.2f), poleMat, bulbMat, addLight);
                    }
                }
            }

            // Build 6x6 city blocks
            var blocksParent = new GameObject("CityBlocks").transform;
            blocksParent.SetParent(root, false);
            var rng = new System.Random(2026);
            string[] landmarkNames = {
                "Grand Central Plaza", "SkyTower Hotel", "Apex Financial Center", "Emerald Park Fountain",
                "Marina Pier 7", "Metro Art Museum", "Sunset Boulevard Mall", "Harbor View Bistro",
                "TechHub One", "Civic Opera House", "Uptown Medical Plaza", "Crown Casino Resort",
                "Bayfront Promenade", "Central Station Gate", "Velocity Auto Gallery", "Horizon Rooftop Lounge",
                "Starlight Cinema", "Metro University Quad", "Sovereign Club", "Airport Express Terminal",
                "Emerald Tennis Club", "Harbor Yacht Club", "Skyline Observatory", "Commerce Tower West",
                "Neon Arcade Plaza", "Summit Gear Outpost", "Lakeside Pavilion", "Clocktower Square"
            };
            int lmIdx = 0;

            for (int bx = 0; bx < GridBlocks; bx++)
            {
                for (int bz = 0; bz < GridBlocks; bz++)
                {
                    float cx = -HalfCity + (bx + 0.5f) * BlockSpacing;
                    float cz = -HalfCity + (bz + 0.5f) * BlockSpacing;
                    float blockSize = BlockSpacing - RoadWidth - 1.5f;

                    bool isCentralPark = (bx == 2 || bx == 3) && (bz == 2 || bz == 3);
                    bool isDowntown = bx >= 3 && bz >= 3;
                    bool isMarina = bz == 0;

                    // Raised sidewalk curb pad
                    var pad = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    pad.name = $"BlockPad_{bx}_{bz}";
                    pad.transform.SetParent(blocksParent, false);
                    pad.transform.position = new Vector3(cx, 0.14f, cz);
                    pad.transform.localScale = new Vector3(blockSize, 0.28f, blockSize);
                    pad.GetComponent<Renderer>().sharedMaterial = isCentralPark ? grassMat : sidewalkMat;

                    if (isCentralPark)
                    {
                        BuildParkBlock(blocksParent, cx, cz, blockSize, trunkMat, foliageMat, trimMat, waterMat, bx == 2 && bz == 2);
                    }
                    else
                    {
                        BuildArchitecturalBlock(blocksParent, cx, cz, blockSize, isDowntown, isMarina, rng,
                            glassMatA, glassMatB, concMatA, concMatB, trimMat, neonCyan, neonGold, neonMagenta, trunkMat, foliageMat);
                    }

                    // Register curated taxi pickup/dropoff landmark along block roadside
                    if (lmIdx < landmarkNames.Length && ((bx + bz) % 1 == 0))
                    {
                        Vector3 lmPos = new Vector3(cx, 0.05f, cz - blockSize * 0.5f - 3.8f);
                        Landmarks.Add(new TaxiLandmark
                        {
                            Name = landmarkNames[lmIdx++],
                            District = GetDistrictAt(lmPos),
                            Position = lmPos,
                            FacingForward = Vector3.right
                        });
                    }
                }
            }

            // Harbor Marina ocean waterfront south of the city
            var ocean = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ocean.name = "HarborOcean";
            ocean.transform.SetParent(root, false);
            ocean.transform.position = new Vector3(0f, -0.6f, -HalfCity - 140f);
            ocean.transform.localScale = new Vector3(HalfCity * 3.4f, 0.8f, 240f);
            ocean.GetComponent<Renderer>().sharedMaterial = waterMat;

            // Perimeter safety guardrails so player never falls off the map
            BuildPerimeterWalls(root, HalfCity + 16f, trimMat);
        }

        private void BuildArchitecturalBlock(
            Transform parent, float cx, float cz, float blockSize, bool isDowntown, bool isMarina, System.Random rng,
            Material glassA, Material glassB, Material concA, Material concB, Material trimMat,
            Material neonCyan, Material neonGold, Material neonMagenta, Material trunkMat, Material foliageMat)
        {
            int subGrid = 2;
            float cell = (blockSize - 10f) / subGrid;
            for (int sx = 0; sx < subGrid; sx++)
            {
                for (int sz = 0; sz < subGrid; sz++)
                {
                    float x = cx - cell * 0.5f + sx * cell;
                    float z = cz - cell * 0.5f + sz * cell;
                    float w = cell * (0.72f + (float)rng.NextDouble() * 0.14f);
                    float d = cell * (0.72f + (float)rng.NextDouble() * 0.14f);
                    float h = isDowntown
                        ? 34f + (float)rng.NextDouble() * 54f
                        : (isMarina ? 14f + (float)rng.NextDouble() * 20f : 18f + (float)rng.NextDouble() * 32f);

                    Material wallMat = isDowntown
                        ? (rng.NextDouble() < 0.65 ? glassA : glassB)
                        : (rng.NextDouble() < 0.5 ? concA : (rng.NextDouble() < 0.5 ? concB : glassB));

                    var bldg = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    bldg.name = "Building";
                    bldg.transform.SetParent(parent, false);
                    bldg.transform.position = new Vector3(x, 0.28f + h * 0.5f, z);
                    bldg.transform.localScale = new Vector3(w, h, d);
                    bldg.GetComponent<Renderer>().sharedMaterial = wallMat;

                    // Stepped rooftop penthouse & trim
                    var roof = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    Destroy(roof.GetComponent<Collider>());
                    roof.transform.SetParent(parent, false);
                    roof.transform.position = new Vector3(x, 0.28f + h + 0.6f, z);
                    roof.transform.localScale = new Vector3(w * 0.94f, 1.2f, d * 0.94f);
                    roof.GetComponent<Renderer>().sharedMaterial = trimMat;

                    if (h > 36f)
                    {
                        float spireH = 6f + (float)rng.NextDouble() * 9f;
                        var upper = GameObject.CreatePrimitive(PrimitiveType.Cube);
                        Destroy(upper.GetComponent<Collider>());
                        upper.transform.SetParent(parent, false);
                        upper.transform.position = new Vector3(x, 0.28f + h + 1.2f + spireH * 0.5f, z);
                        upper.transform.localScale = new Vector3(w * 0.62f, spireH, d * 0.62f);
                        upper.GetComponent<Renderer>().sharedMaterial = wallMat;

                        // Glowing neon crown band
                        var neon = GameObject.CreatePrimitive(PrimitiveType.Cube);
                        Destroy(neon.GetComponent<Collider>());
                        neon.transform.SetParent(parent, false);
                        neon.transform.position = new Vector3(x, 0.28f + h + 1.3f + spireH, z);
                        neon.transform.localScale = new Vector3(w * 0.66f, 0.65f, d * 0.66f);
                        int nc = rng.Next(3);
                        neon.GetComponent<Renderer>().sharedMaterial = nc == 0 ? neonCyan : (nc == 1 ? neonGold : neonMagenta);
                    }
                }
            }

            // Corner boulevard trees
            float corner = blockSize * 0.44f;
            SpawnTree(parent, new Vector3(cx - corner, 0.28f, cz - corner), trunkMat, foliageMat);
            SpawnTree(parent, new Vector3(cx + corner, 0.28f, cz + corner), trunkMat, foliageMat);
        }

        private void BuildParkBlock(Transform parent, float cx, float cz, float blockSize, Material trunkMat, Material foliageMat, Material trimMat, Material waterMat, bool addFountain)
        {
            if (addFountain)
            {
                var basin = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                basin.name = "ParkFountain";
                basin.transform.SetParent(parent, false);
                basin.transform.position = new Vector3(cx, 0.75f, cz);
                basin.transform.localScale = new Vector3(11f, 0.65f, 11f);
                basin.GetComponent<Renderer>().sharedMaterial = trimMat;

                var pool = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                Destroy(pool.GetComponent<Collider>());
                pool.transform.SetParent(parent, false);
                pool.transform.position = new Vector3(cx, 1.15f, cz);
                pool.transform.localScale = new Vector3(9.4f, 0.35f, 9.4f);
                pool.GetComponent<Renderer>().sharedMaterial = waterMat;
            }

            // Trees around park perimeter
            float off = blockSize * 0.34f;
            Vector3[] offsets = {
                new Vector3(-off, 0.28f, -off), new Vector3(off, 0.28f, -off),
                new Vector3(-off, 0.28f, off), new Vector3(off, 0.28f, off),
                new Vector3(0f, 0.28f, -off), new Vector3(0f, 0.28f, off)
            };
            foreach (var o in offsets) SpawnTree(parent, new Vector3(cx, 0f, cz) + o, trunkMat, foliageMat);
        }

        private void SpawnTree(Transform parent, Vector3 pos, Material trunkMat, Material foliageMat)
        {
            var tree = new GameObject("Tree").transform;
            tree.SetParent(parent, false);
            tree.position = pos;

            var trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            trunk.transform.SetParent(tree, false);
            trunk.transform.localPosition = new Vector3(0f, 2.0f, 0f);
            trunk.transform.localScale = new Vector3(0.45f, 2.0f, 0.45f);
            trunk.GetComponent<Renderer>().sharedMaterial = trunkMat;

            var crown1 = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(crown1.GetComponent<Collider>());
            crown1.transform.SetParent(tree, false);
            crown1.transform.localPosition = new Vector3(0f, 4.6f, 0f);
            crown1.transform.localScale = new Vector3(3.8f, 3.2f, 3.8f);
            crown1.GetComponent<Renderer>().sharedMaterial = foliageMat;

            var crown2 = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(crown2.GetComponent<Collider>());
            crown2.transform.SetParent(tree, false);
            crown2.transform.localPosition = new Vector3(0f, 6.2f, 0f);
            crown2.transform.localScale = new Vector3(2.4f, 2.2f, 2.4f);
            crown2.GetComponent<Renderer>().sharedMaterial = foliageMat;
        }

        private void SpawnStreetLamp(Transform parent, Vector3 pos, Material poleMat, Material bulbMat, bool addPointLight)
        {
            var lamp = new GameObject("StreetLamp").transform;
            lamp.SetParent(parent, false);
            lamp.position = pos;

            var pole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(pole.GetComponent<Collider>());
            pole.transform.SetParent(lamp, false);
            pole.transform.localPosition = new Vector3(0f, 3.8f, 0f);
            pole.transform.localScale = new Vector3(0.18f, 3.8f, 0.18f);
            pole.GetComponent<Renderer>().sharedMaterial = poleMat;

            var arm = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(arm.GetComponent<Collider>());
            arm.transform.SetParent(lamp, false);
            arm.transform.localPosition = new Vector3(-0.85f, 7.5f, 0f);
            arm.transform.localScale = new Vector3(1.8f, 0.14f, 0.16f);
            arm.GetComponent<Renderer>().sharedMaterial = poleMat;

            var bulb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(bulb.GetComponent<Collider>());
            bulb.transform.SetParent(lamp, false);
            bulb.transform.localPosition = new Vector3(-1.6f, 7.35f, 0f);
            bulb.transform.localScale = new Vector3(0.42f, 0.25f, 0.42f);
            bulb.GetComponent<Renderer>().sharedMaterial = bulbMat;

            if (addPointLight)
            {
                var lightGo = new GameObject("LampLight");
                lightGo.transform.SetParent(lamp, false);
                lightGo.transform.localPosition = new Vector3(-1.6f, 7.0f, 0f);
                var l = lightGo.AddComponent<Light>();
                l.type = LightType.Point;
                l.color = new Color(1.0f, 0.82f, 0.52f);
                l.range = 32f;
                l.intensity = 2.6f;
                l.shadows = LightShadows.None;
                StreetLampLights.Add(l);
            }
        }

        private void BuildPerimeterWalls(Transform parent, float extent, Material wallMat)
        {
            Vector3[] positions = {
                new Vector3(0f, 1.5f, extent), new Vector3(0f, 1.5f, -extent),
                new Vector3(extent, 1.5f, 0f), new Vector3(-extent, 1.5f, 0f)
            };
            Vector3[] scales = {
                new Vector3(extent * 2f + 4f, 3f, 2f), new Vector3(extent * 2f + 4f, 3f, 2f),
                new Vector3(2f, 3f, extent * 2f + 4f), new Vector3(2f, 3f, extent * 2f + 4f)
            };
            for (int i = 0; i < 4; i++)
            {
                var w = GameObject.CreatePrimitive(PrimitiveType.Cube);
                w.name = "PerimeterBarrier_" + i;
                w.transform.SetParent(parent, false);
                w.transform.position = positions[i];
                w.transform.localScale = scales[i];
                w.GetComponent<Renderer>().sharedMaterial = wallMat;
            }
        }
    }
}
