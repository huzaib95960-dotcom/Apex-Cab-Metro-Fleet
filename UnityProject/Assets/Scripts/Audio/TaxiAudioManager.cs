using UnityEngine;
using ApexCab.Vehicle;

namespace ApexCab.Audio
{
    /// <summary>
    /// Drives dynamic RPM-pitched engine sound, drift screech, horn, nitro boost, collision thud, and fare chimes.
    /// </summary>
    public class TaxiAudioManager : MonoBehaviour
    {
        private AudioSource _engineSrc;
        private AudioSource _driftSrc;
        private AudioSource _sfxSrc;

        private AudioClip _hornClip;
        private AudioClip _pickupClip;
        private AudioClip _dropoffClip;
        private AudioClip _collisionClip;
        private AudioClip _nitroClip;

        private TaxiVehicleController _player;
        private bool _wasNitro;
        private float _masterVolume = 0.85f;

        public void Initialize(TaxiVehicleController player, float masterVolume)
        {
            _player = player;
            _masterVolume = masterVolume;

            _engineSrc = gameObject.AddComponent<AudioSource>();
            _engineSrc.clip = Resources.Load<AudioClip>("Audio/sfx_engine_loop");
            _engineSrc.loop = true;
            _engineSrc.playOnAwake = false;
            if (_engineSrc.clip != null) _engineSrc.Play();

            _driftSrc = gameObject.AddComponent<AudioSource>();
            _driftSrc.clip = Resources.Load<AudioClip>("Audio/sfx_tire_drift");
            _driftSrc.loop = true;
            _driftSrc.volume = 0f;
            _driftSrc.playOnAwake = false;
            if (_driftSrc.clip != null) _driftSrc.Play();

            _sfxSrc = gameObject.AddComponent<AudioSource>();
            _sfxSrc.playOnAwake = false;

            _hornClip = Resources.Load<AudioClip>("Audio/sfx_horn");
            _pickupClip = Resources.Load<AudioClip>("Audio/sfx_pickup");
            _dropoffClip = Resources.Load<AudioClip>("Audio/sfx_dropoff_cash");
            _collisionClip = Resources.Load<AudioClip>("Audio/sfx_collision");
            _nitroClip = Resources.Load<AudioClip>("Audio/sfx_nitro");
        }

        public void SetMasterVolume(float v)
        {
            _masterVolume = Mathf.Clamp01(v);
            AudioListener.volume = _masterVolume;
        }

        public void PlayHorn() { if (_hornClip != null) _sfxSrc.PlayOneShot(_hornClip, 0.75f * _masterVolume); }
        public void PlayPickup() { if (_pickupClip != null) _sfxSrc.PlayOneShot(_pickupClip, 0.85f * _masterVolume); }
        public void PlayDropoff() { if (_dropoffClip != null) _sfxSrc.PlayOneShot(_dropoffClip, 0.90f * _masterVolume); }
        public void PlayCollision() { if (_collisionClip != null) _sfxSrc.PlayOneShot(_collisionClip, 0.80f * _masterVolume); }

        private void Update()
        {
            if (_player == null) return;
            float dt = Time.deltaTime;

            if (_engineSrc != null && _engineSrc.clip != null)
            {
                float targetPitch = 0.72f + _player.NormalizedRpm * 1.15f + (_player.IsNitroActive ? 0.25f : 0f);
                _engineSrc.pitch = Mathf.Lerp(_engineSrc.pitch, targetPitch, dt * 8f);
                _engineSrc.volume = Mathf.Lerp(_engineSrc.volume, (0.22f + _player.NormalizedRpm * 0.24f) * _masterVolume, dt * 6f);
            }

            if (_driftSrc != null && _driftSrc.clip != null)
            {
                float targetVol = _player.IsDrifting ? 0.34f * _masterVolume : 0f;
                _driftSrc.volume = Mathf.Lerp(_driftSrc.volume, targetVol, dt * 9f);
            }

            if (_player.IsNitroActive && !_wasNitro && _nitroClip != null)
            {
                _sfxSrc.PlayOneShot(_nitroClip, 0.65f * _masterVolume);
            }
            _wasNitro = _player.IsNitroActive;
        }
    }
}
