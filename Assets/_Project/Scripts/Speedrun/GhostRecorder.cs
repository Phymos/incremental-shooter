// ─────────────────────────────────────────────────────────────────────────────
// GhostRecorder.cs  –  Oyuncunun Koşusunu Kaydeden Bileşen
// ─────────────────────────────────────────────────────────────────────────────
// Parkur başladığında oyuncunun konumunu, bakış açısını ve ateş ettiği
// anları örnekler. Yeni bir rekor kırıldığında bu kayıt klonlara aktarılır.
// ─────────────────────────────────────────────────────────────────────────────

using System.Collections.Generic;
using UnityEngine;
using IncrementalShooter.Combat;

namespace IncrementalShooter.Speedrun
{
    public class GhostRecorder : MonoBehaviour
    {
        [Header("── Örnekleme Ayarları ──")]
        [Tooltip("Saniyede kaç kare konum kaydedilecek (Örn: 20 Hz).")]
        [SerializeField] private float _sampleRate = 20f;

        [Header("── Referanslar ──")]
        [SerializeField] private Transform _targetTransform;
        [SerializeField] private Transform _cameraTransform;

        private bool _isRecording = false;
        private float _runStartTime;
        private float _lastSampleTime;
        private readonly List<GhostFrame> _currentFrames = new List<GhostFrame>();
        private readonly List<GhostFrame> _pendingFireEvents = new List<GhostFrame>();

        public bool IsRecording => _isRecording;

        private void Awake()
        {
            if (_targetTransform == null) _targetTransform = transform;
            if (_cameraTransform == null && Camera.main != null)
            {
                _cameraTransform = Camera.main.transform;
            }
        }

        private void OnEnable()
        {
            PlayerWeapon.OnWeaponFired += HandleWeaponFired;
        }

        private void OnDisable()
        {
            PlayerWeapon.OnWeaponFired -= HandleWeaponFired;
        }

        private void HandleWeaponFired(Vector3 muzzlePos, Vector3 hitPos, bool isCrit)
        {
            if (!_isRecording) return;

            float relativeTime = Time.time - _runStartTime;
            Quaternion rot = _cameraTransform != null ? _cameraTransform.rotation : _targetTransform.rotation;
            Vector3 pos = _targetTransform.position;

            _pendingFireEvents.Add(new GhostFrame(relativeTime, pos, rot, true, hitPos));
        }

        public void StartRecording()
        {
            _currentFrames.Clear();
            _pendingFireEvents.Clear();
            _runStartTime = Time.time;
            _lastSampleTime = 0f;
            _isRecording = true;

            // İlk kareyi hemen kaydet
            RecordCurrentSample(0f);
        }

        public RecordedRunData StopRecording(float clearTime)
        {
            if (!_isRecording) return null;

            _isRecording = false;

            // Son kareyi kaydet
            RecordCurrentSample(clearTime);

            // Bekleyen ateş etme olaylarını zamanlarına göre listeye harmanla
            var finalFrames = new List<GhostFrame>(_currentFrames);
            finalFrames.AddRange(_pendingFireEvents);
            finalFrames.Sort((a, b) => a.timestamp.CompareTo(b.timestamp));

            var runData = new RecordedRunData
            {
                clearTime = clearTime,
                frames = finalFrames
            };

            return runData;
        }

        public void CancelRecording()
        {
            _isRecording = false;
            _currentFrames.Clear();
            _pendingFireEvents.Clear();
        }

        private void Update()
        {
            if (!_isRecording || _targetTransform == null) return;

            float sampleInterval = 1f / _sampleRate;
            float relativeTime = Time.time - _runStartTime;

            if (relativeTime - _lastSampleTime >= sampleInterval)
            {
                RecordCurrentSample(relativeTime);
                _lastSampleTime = relativeTime;
            }
        }

        private void RecordCurrentSample(float relativeTime)
        {
            Quaternion rot = _cameraTransform != null ? _cameraTransform.rotation : _targetTransform.rotation;
            Vector3 pos = _targetTransform.position;

            _currentFrames.Add(new GhostFrame(relativeTime, pos, rot, false, Vector3.zero));
        }
    }
}
