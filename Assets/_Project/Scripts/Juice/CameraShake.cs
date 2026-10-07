// ─────────────────────────────────────────────────────────────────────────────
// CameraShake.cs  –  Trauma Tabanlı Prosedürel Kamera Sarsıntısı
// ─────────────────────────────────────────────────────────────────────────────
// Perlin Noise tabanlı travma (Trauma) modeli:
// Shake = Trauma^2 veya Trauma^3. Küçük atışlar hafif titreşirken,
// hedef patlamaları ekranı şiddetle sarsar.
// ─────────────────────────────────────────────────────────────────────────────

using UnityEngine;
using IncrementalShooter.Combat;

namespace IncrementalShooter.Juice
{
    public class CameraShake : MonoBehaviour
    {
        public static CameraShake Instance { get; private set; }

        [Header("── Sarsıntı Ayarları ──")]
        [Tooltip("Maksimum konum kayma mesafesi (metre).")]
        [SerializeField] private float _maxTranslationOffset = 0.35f;

        [Tooltip("Maksimum açısal sapma (derece).")]
        [SerializeField] private float _maxRotationAngle = 3.5f;

        [Tooltip("Perlin noise frekansı (sarsıntının hızı).")]
        [SerializeField] private float _frequency = 25f;

        [Tooltip("Travmanın saniyede sönümlenme oranı.")]
        [SerializeField] private float _traumaDecay = 1.6f;

        [Header("── Olay Tetikleme Şiddetleri ──")]
        [Tooltip("Manuel oyuncu atışındaki sarsıntı miktarı.")]
        [SerializeField] [Range(0f, 1f)] private float _playerShotTrauma = 0.06f;

        [Tooltip("Hedef patladığındaki dev sarsıntı miktarı.")]
        [SerializeField] [Range(0f, 1f)] private float _targetExplosionTrauma = 0.85f;

        // ── Durum ──
        private float _trauma = 0f;
        private Vector3 _originalLocalPos;
        private Quaternion _originalLocalRot;
        private float _noiseSeed;

        public float CurrentTrauma => _trauma;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            _originalLocalPos = transform.localPosition;
            _originalLocalRot = transform.localRotation;
            _noiseSeed = Random.value * 100f;
        }

        private void OnEnable()
        {
            PlayerWeapon.OnWeaponFired += HandlePlayerShot;
            // Hedef patlama dinleyicisi sahnedeki TargetCore üzerinden veya OnTargetDestroyed event'inden bağlanır
        }

        private void OnDisable()
        {
            PlayerWeapon.OnWeaponFired -= HandlePlayerShot;
        }

        private void Start()
        {
            HookTargetEvents();
        }

        public void HookTargetEvents()
        {
            var target = FindFirstObjectByType<TargetCore>();
            if (target != null)
            {
                target.OnTargetDestroyed += HandleTargetDestroyed;
            }
        }

        private void HandlePlayerShot(Vector3 muzzle, Vector3 hit, bool isCrit)
        {
            AddTrauma(_playerShotTrauma * (isCrit ? 1.5f : 1f));
        }

        private void HandleTargetDestroyed()
        {
            AddTrauma(_targetExplosionTrauma);
        }

        /// <summary>
        /// Kameraya doğrudan travma (0 - 1 arası) ekler.
        /// </summary>
        public void AddTrauma(float amount)
        {
            _trauma = Mathf.Clamp01(_trauma + amount);
        }

        private void LateUpdate()
        {
            if (_trauma > 0f)
            {
                // Lineer değil, üssel etki: Shake = Trauma^2 (küçük vuruşlar pürüzsüz, büyükler sert)
                float shake = _trauma * _trauma;
                float time = Time.time * _frequency;

                // 3 eksenli Perlin Noise konum sapması
                float offsetX = (Mathf.PerlinNoise(_noiseSeed, time) * 2f - 1f) * _maxTranslationOffset * shake;
                float offsetY = (Mathf.PerlinNoise(_noiseSeed + 1f, time) * 2f - 1f) * _maxTranslationOffset * shake;
                float offsetZ = (Mathf.PerlinNoise(_noiseSeed + 2f, time) * 2f - 1f) * (_maxTranslationOffset * 0.5f) * shake;

                transform.localPosition = _originalLocalPos + new Vector3(offsetX, offsetY, offsetZ);

                // Rotasyonel açısal sapma (Roll, Pitch, Yaw)
                float rotX = (Mathf.PerlinNoise(_noiseSeed + 3f, time) * 2f - 1f) * _maxRotationAngle * shake;
                float rotY = (Mathf.PerlinNoise(_noiseSeed + 4f, time) * 2f - 1f) * _maxRotationAngle * shake;
                float rotZ = (Mathf.PerlinNoise(_noiseSeed + 5f, time) * 2f - 1f) * _maxRotationAngle * shake;

                transform.localRotation = _originalLocalRot * Quaternion.Euler(rotX, rotY, rotZ);

                // Travmayı zamanla söndür
                _trauma = Mathf.Clamp01(_trauma - Time.deltaTime * _traumaDecay);
            }
            else
            {
                transform.localPosition = _originalLocalPos;
                transform.localRotation = _originalLocalRot;
            }
        }
    }
}
