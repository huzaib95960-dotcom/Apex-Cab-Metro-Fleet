using System;
using UnityEngine;
using ApexCab.Core;
using ApexCab.Vehicle;
using ApexCab.World;

namespace ApexCab.Gameplay
{
    public enum FareState
    {
        SeekingPickup,
        PassengerOnBoard
    }

    public class ActiveFare
    {
        public string PassengerName;
        public string ContractLabel;
        public TaxiLandmark Pickup;
        public TaxiLandmark Dropoff;
        public float TimeLimit;
        public float TimeRemaining;
        public int BasePayout;
        public float SmoothnessPercent = 100f;
        public float DriftStylePoints = 0f;
    }

    /// <summary>
    /// Runs the full taxi career dispatch loop: glowing pickup/dropoff beacons, waving passenger NPC,
    /// floating 3D roof GPS arrow, smoothness/drift/speed bonuses, combo streaks, and payouts.
    /// </summary>
    public class TaxiFareManager : MonoBehaviour
    {
        public FareState State { get; private set; } = FareState.SeekingPickup;
        public ActiveFare CurrentFare { get; private set; }
        public int CurrentStreak { get; private set; } = 0;

        public event Action<string, int, float> OnFareCompleted;
        public event Action<string> OnFareFailed;
        public event Action<string> OnPassengerPickedUp;

        private MetroCityBuilder _city;
        private TaxiVehicleController _player;
        private GameObject _beaconRoot;
        private Renderer _beaconRingRenderer;
        private GameObject _passengerNpc;
        private Transform _gpsArrow;

        private static readonly string[] PassengerNames = {
            "Elena Vance", "Marcus Cole", "Priya Sharma", "Kenji Sato",
            "Sofia Rossi", "Devon Brooks", "Nadia Al-Mansoor", "Liam O'Connor",
            "Chloe Sterling", "Viktor Volkov"
        };

        public Vector3 ActiveTargetPosition =>
            CurrentFare == null ? Vector3.zero :
            (State == FareState.SeekingPickup ? CurrentFare.Pickup.Position : CurrentFare.Dropoff.Position);

        public void Initialize(MetroCityBuilder city, TaxiVehicleController player)
        {
            _city = city;
            _player = player;
            BuildBeaconAndPassenger();
            BuildRoofGpsArrow();
            GenerateNextFare();
        }

        public void RecordCollision(float impulse)
        {
            if (CurrentFare == null || State != FareState.PassengerOnBoard) return;
            float penalty = Mathf.Clamp(impulse * 1.9f, 4f, 24f);
            CurrentFare.SmoothnessPercent = Mathf.Max(0f, CurrentFare.SmoothnessPercent - penalty);
        }

        public void RecordDriftStyle(float amount)
        {
            if (CurrentFare == null || State != FareState.PassengerOnBoard) return;
            CurrentFare.DriftStylePoints += amount * 3.5f;
        }

        public void GenerateNextFare()
        {
            if (_city == null || _city.Landmarks.Count < 2) return;

            var rng = new System.Random(Environment.TickCount ^ UnityEngine.Random.Range(1, 99999));
            TaxiLandmark pickup = _city.Landmarks[rng.Next(_city.Landmarks.Count)];
            TaxiLandmark dropoff = pickup;
            float dist = 0f;
            for (int tries = 0; tries < 20; tries++)
            {
                var cand = _city.Landmarks[rng.Next(_city.Landmarks.Count)];
                float d = Vector3.Distance(pickup.Position, cand.Position);
                if (d > 140f)
                {
                    dropoff = cand;
                    dist = d;
                    break;
                }
            }
            if (dropoff == pickup)
            {
                dropoff = _city.Landmarks[(_city.Landmarks.IndexOf(pickup) + 5) % _city.Landmarks.Count];
                dist = Vector3.Distance(pickup.Position, dropoff.Position);
            }

            VehicleSpec spec = _player != null && _player.CurrentSpec != null ? _player.CurrentSpec : VehicleCatalog.Fleet[0];
            string label = spec.Tier switch
            {
                TaxiTier.VipExecutive => "BLACK-TIE VIP CONTRACT",
                TaxiTier.HyperLegend => "HYPER-EXPRESS RUSH",
                TaxiTier.AllWeatherExpedition => "EXPEDITION LUGGAGE RUN",
                TaxiTier.CargoShortcut => "CARGO SHORTCUT EXPRESS",
                _ => "METRO EXPRESS FARE"
            };

            float targetSpeedMs = spec.Tier == TaxiTier.HyperLegend ? 32f : 21f;
            float timeLimit = Mathf.Clamp((dist / targetSpeedMs) + 18f, 26f, 72f);
            int basePay = Mathf.RoundToInt((95f + dist * 0.65f) * spec.FareMultiplier);

            CurrentFare = new ActiveFare
            {
                PassengerName = PassengerNames[rng.Next(PassengerNames.Length)],
                ContractLabel = label,
                Pickup = pickup,
                Dropoff = dropoff,
                TimeLimit = timeLimit,
                TimeRemaining = timeLimit,
                BasePayout = basePay,
                SmoothnessPercent = 100f,
                DriftStylePoints = 0f
            };

            State = FareState.SeekingPickup;
            UpdateBeaconVisual(pickup.Position, new Color(0.15f, 1.0f, 0.48f), true);
            if (_player != null) _player.SetTaxiBeaconColor(new Color(0.15f, 1.0f, 0.48f));
        }

        private void Update()
        {
            if (CurrentFare == null || _player == null) return;

            // Animate beacon pulse & passenger wave
            if (_beaconRoot != null)
            {
                float pulse = 1.0f + Mathf.Sin(Time.time * 4.5f) * 0.12f;
                _beaconRoot.transform.localScale = new Vector3(pulse, 1f, pulse);
            }
            if (_passengerNpc != null && _passengerNpc.activeSelf)
            {
                _passengerNpc.transform.localPosition = new Vector3(2.2f, Mathf.Abs(Mathf.Sin(Time.time * 5.2f)) * 0.28f, 0f);
            }

            // Update floating 3D roof GPS arrow above taxi
            if (_gpsArrow != null)
            {
                _gpsArrow.position = _player.transform.position + Vector3.up * 3.35f;
                Vector3 dir = ActiveTargetPosition - _player.transform.position;
                dir.y = 0f;
                if (dir.sqrMagnitude > 1f)
                    _gpsArrow.rotation = Quaternion.Slerp(_gpsArrow.rotation, Quaternion.LookRotation(dir.normalized, Vector3.up), Time.deltaTime * 10f);
            }

            float distToTarget = Vector3.Distance(_player.transform.position, ActiveTargetPosition);
            if (State == FareState.SeekingPickup)
            {
                if (distToTarget < 9.5f && _player.SpeedKmh < 38f)
                {
                    State = FareState.PassengerOnBoard;
                    UpdateBeaconVisual(CurrentFare.Dropoff.Position, new Color(0.15f, 0.85f, 1.0f), false);
                    Color activeCol = _player.CurrentSpec.Tier == TaxiTier.VipExecutive
                        ? new Color(0.86f, 0.52f, 1.0f)
                        : new Color(1.0f, 0.72f, 0.12f);
                    _player.SetTaxiBeaconColor(activeCol);
                    OnPassengerPickedUp?.Invoke($"{CurrentFare.PassengerName} boarded! Drop off at {CurrentFare.Dropoff.Name}");
                }
            }
            else
            {
                CurrentFare.TimeRemaining -= Time.deltaTime;
                if (distToTarget < 10.5f && _player.SpeedKmh < 42f)
                {
                    CompleteCurrentFare();
                }
                else if (CurrentFare.TimeRemaining <= 0f)
                {
                    CurrentStreak = 0;
                    string msg = $"{CurrentFare.PassengerName} cancelled — time expired!";
                    OnFareFailed?.Invoke(msg);
                    GenerateNextFare();
                }
            }
        }

        private void CompleteCurrentFare()
        {
            CurrentStreak++;
            float speedRatio = Mathf.Clamp01(CurrentFare.TimeRemaining / Mathf.Max(1f, CurrentFare.TimeLimit));
            int speedBonus = Mathf.RoundToInt(CurrentFare.BasePayout * speedRatio * 0.55f);
            int smoothBonus = Mathf.RoundToInt((CurrentFare.SmoothnessPercent / 100f) * CurrentFare.BasePayout * 0.40f);
            int driftBonus = Mathf.Min(250, Mathf.RoundToInt(CurrentFare.DriftStylePoints));
            float streakMult = 1f + Mathf.Min(CurrentStreak - 1, 5) * 0.15f;
            int total = Mathf.RoundToInt((CurrentFare.BasePayout + speedBonus + smoothBonus + driftBonus) * streakMult);
            float stars = Mathf.Clamp(3.0f + speedRatio * 1.1f + (CurrentFare.SmoothnessPercent / 100f) * 0.9f, 1.5f, 5.0f);

            string summary = $"Delivered {CurrentFare.PassengerName} to {CurrentFare.Dropoff.Name}  +${total}  ({stars:F1}★ | x{streakMult:F2} Streak)";
            OnFareCompleted?.Invoke(summary, total, stars);
            GenerateNextFare();
        }

        private void BuildBeaconAndPassenger()
        {
            _beaconRoot = new GameObject("FareBeaconRoot");
            _beaconRoot.transform.SetParent(transform, false);

            var pillar = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(pillar.GetComponent<Collider>());
            pillar.transform.SetParent(_beaconRoot.transform, false);
            pillar.transform.localPosition = new Vector3(0f, 18f, 0f);
            pillar.transform.localScale = new Vector3(5.8f, 18f, 5.8f);
            _beaconRingRenderer = pillar.GetComponent<Renderer>();
            _beaconRingRenderer.sharedMaterial = MaterialFactory.CreateTransparentGlow("BeaconGlowMat", new Color(0.15f, 1.0f, 0.48f, 0.24f));

            // Stylized passenger NPC standing beside pickup ring
            _passengerNpc = new GameObject("PassengerNPC");
            _passengerNpc.transform.SetParent(_beaconRoot.transform, false);
            var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            Destroy(body.GetComponent<Collider>());
            body.transform.SetParent(_passengerNpc.transform, false);
            body.transform.localPosition = new Vector3(0f, 1.0f, 0f);
            body.transform.localScale = new Vector3(0.55f, 0.95f, 0.55f);
            body.GetComponent<Renderer>().sharedMaterial = MaterialFactory.CreatePbr("NpcCoat", new Color(0.95f, 0.72f, 0.18f), 0.1f, 0.4f);

            var head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(head.GetComponent<Collider>());
            head.transform.SetParent(_passengerNpc.transform, false);
            head.transform.localPosition = new Vector3(0f, 2.05f, 0f);
            head.transform.localScale = new Vector3(0.42f, 0.42f, 0.42f);
            head.GetComponent<Renderer>().sharedMaterial = MaterialFactory.CreatePbr("NpcHead", new Color(0.92f, 0.76f, 0.64f), 0f, 0.3f);
        }

        private void BuildRoofGpsArrow()
        {
            var arrowObj = new GameObject("RoofGpsArrow");
            arrowObj.transform.SetParent(transform, false);
            _gpsArrow = arrowObj.transform;

            var mat = MaterialFactory.CreateEmissive("GpsArrowMat", new Color(1.0f, 0.80f, 0.12f), 3.0f);
            var shaft = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(shaft.GetComponent<Collider>());
            shaft.transform.SetParent(_gpsArrow, false);
            shaft.transform.localPosition = new Vector3(0f, 0f, -0.35f);
            shaft.transform.localScale = new Vector3(0.28f, 0.12f, 0.95f);
            shaft.GetComponent<Renderer>().sharedMaterial = mat;

            var tipL = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(tipL.GetComponent<Collider>());
            tipL.transform.SetParent(_gpsArrow, false);
            tipL.transform.localPosition = new Vector3(-0.24f, 0f, 0.25f);
            tipL.transform.localRotation = Quaternion.Euler(0f, 40f, 0f);
            tipL.transform.localScale = new Vector3(0.24f, 0.12f, 0.70f);
            tipL.GetComponent<Renderer>().sharedMaterial = mat;

            var tipR = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(tipR.GetComponent<Collider>());
            tipR.transform.SetParent(_gpsArrow, false);
            tipR.transform.localPosition = new Vector3(0.24f, 0f, 0.25f);
            tipR.transform.localRotation = Quaternion.Euler(0f, -40f, 0f);
            tipR.transform.localScale = new Vector3(0.24f, 0.12f, 0.70f);
            tipR.GetComponent<Renderer>().sharedMaterial = mat;
        }

        private void UpdateBeaconVisual(Vector3 pos, Color col, bool showNpc)
        {
            if (_beaconRoot != null) _beaconRoot.transform.position = pos;
            if (_beaconRingRenderer != null)
            {
                var c = new Color(col.r, col.g, col.b, 0.28f);
                var mat = _beaconRingRenderer.material;
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", c);
                else mat.color = c;
            }
            if (_passengerNpc != null) _passengerNpc.SetActive(showNpc);
        }
    }
}
