// ─────────────────────────────────────────────────────────────────────────────
// TargetCore.cs  –  Ana Hedef Çekirdeği (3D Diorama Monolit / Kasa)
// ─────────────────────────────────────────────────────────────────────────────
// Hedefin sağlığını, zırh kademelerini, vuruş tepkilerini (Juice: mesh flash,
// punch-scale) ve patlama/yeniden doğma (Respawn) döngüsünü yönetir.
// ─────────────────────────────────────────────────────────────────────────────

using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using IncrementalShooter.Core;

namespace IncrementalShooter.Combat
{
    public class TargetCore : MonoBehaviour, IDamageable
    {
        [Header("── Görsel ve Mesh Referansları ──")]
        [Tooltip("Vuruşta beyaz parlayacak olan Renderer bileşenleri.")]
        [SerializeField] private List<Renderer> _renderersToFlash = new List<Renderer>();

        [Tooltip("Zırh parçalanma aşamalarını temsil eden alt objeler (sırayla: 1. kırılma, 2. kırılma vb.).")]
        [SerializeField] private GameObject[] _armorPhaseVisuals;

        [Header("── Yenilenme & Döngü Ayarları ──")]
        [Tooltip("Hedef patladıktan sonra yeniden doğması için geçen süre (saniye).")]
        [SerializeField] [Min(0.1f)] private float _respawnDelay = 0.6f;

        [Header("── Game Feel / Juice Ayarları ──")]
        [Tooltip("Vuruş anındaki mesh beyazlama süresi.")]
        [SerializeField] private float _flashDuration = 0.05f;

        [Tooltip("Vuruş anında küçülüp büyüme (punch scale) miktarı.")]
        [SerializeField] private float _hitPunchScale = 0.06f;

        // ── Durum Verileri ──
        private double _maxHealth;
        private double _currentHealth;
        private bool _isAlive = true;
        private int _currentArmorPhaseIndex = 0;
        private Vector3 _initialLocalScale;
        private Coroutine _flashCoroutine;
        private Coroutine _punchCoroutine;
        private Collider _mainCollider;

        // Flash için Material Property Block
        private MaterialPropertyBlock _propBlock;
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        // ── Olaylar (Events) ──
        public event Action<double, double, float> OnHealthChanged; // Current, Max, Ratio
        public event Action<int> OnArmorPhaseChanged;               // Yeni Aşama İndeksi
        public event Action<DamageInfo> OnDamageReceived;           // Detaylı vuruş bilgisi
        public event Action OnTargetDestroyed;
        public event Action OnTargetRespawned;

        // ── Public Getters ──
        public double CurrentHealth => _currentHealth;
        public double MaxHealth => _maxHealth;
        public float HealthRatio => (float)Math.Clamp(_currentHealth / (_maxHealth > 0 ? _maxHealth : 1.0), 0.0, 1.0);
        public bool IsAlive => _isAlive;
        public Transform Transform => transform;

        private void Awake()
        {
            _initialLocalScale = transform.localScale;
            _mainCollider = GetComponent<Collider>();
            _propBlock = new MaterialPropertyBlock();

            if (_renderersToFlash.Count == 0)
            {
                GetComponentsInChildren(true, _renderersToFlash);
            }
        }

        private void Start()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.RegisterTarget(this);
                InitializeHealth();
            }
            else
            {
                // GameManager henüz sahnede yoksa test için varsayılan can
                _maxHealth = 100;
                _currentHealth = _maxHealth;
                OnHealthChanged?.Invoke(_currentHealth, _maxHealth, 1f);
            }
        }

        /// <summary>
        /// Mevcut seviyenin can verisini ekonomi sisteminden çekip uygular.
        /// </summary>
        public void InitializeHealth()
        {
            if (GameManager.Instance != null && GameManager.Instance.Economy != null)
            {
                _maxHealth = GameManager.Instance.Economy.GetCurrentTargetHealth();
            }
            else
            {
                _maxHealth = 100;
            }

            _currentHealth = _maxHealth;
            _isAlive = true;
            _currentArmorPhaseIndex = 0;

            UpdateArmorVisuals();
            OnHealthChanged?.Invoke(_currentHealth, _maxHealth, 1f);
        }

        public void TakeDamage(DamageInfo damageInfo)
        {
            if (!_isAlive || damageInfo.Amount <= 0) return;

            _currentHealth -= damageInfo.Amount;
            if (_currentHealth <= 0)
            {
                _currentHealth = 0;
            }

            // Olay bildirimleri
            OnDamageReceived?.Invoke(damageInfo);
            OnHealthChanged?.Invoke(_currentHealth, _maxHealth, HealthRatio);

            // Ölüm veya vuruş tepkisi kontrolü
            if (_currentHealth <= 0)
            {
                Die();
            }
            else
            {
                TriggerHitJuice();
                CheckArmorPhases();
            }
        }

        private void CheckArmorPhases()
        {
            if (GameManager.Instance == null || GameManager.Instance.Balance == null) return;

            float[] thresholds = GameManager.Instance.Balance.armorPhaseThresholds;
            float ratio = HealthRatio;

            int newPhase = 0;
            for (int i = 0; i < thresholds.Length; i++)
            {
                if (ratio <= thresholds[i])
                {
                    newPhase = i + 1;
                }
            }

            if (newPhase != _currentArmorPhaseIndex)
            {
                _currentArmorPhaseIndex = newPhase;
                UpdateArmorVisuals();
                OnArmorPhaseChanged?.Invoke(_currentArmorPhaseIndex);
            }
        }

        private void UpdateArmorVisuals()
        {
            if (_armorPhaseVisuals == null || _armorPhaseVisuals.Length == 0) return;

            for (int i = 0; i < _armorPhaseVisuals.Length; i++)
            {
                if (_armorPhaseVisuals[i] != null)
                {
                    // Aşamaya göre ilgili zırh parçasını aktif/pasif yap
                    _armorPhaseVisuals[i].SetActive(i <= _currentArmorPhaseIndex);
                }
            }
        }

        private void TriggerHitJuice()
        {
            // Mesh Flash
            if (_flashCoroutine != null) StopCoroutine(_flashCoroutine);
            _flashCoroutine = StartCoroutine(HitFlashRoutine());

            // Punch Scale
            if (_punchCoroutine != null) StopCoroutine(_punchCoroutine);
            _punchCoroutine = StartCoroutine(PunchScaleRoutine());
        }

        private IEnumerator HitFlashRoutine()
        {
            SetEmissionColor(Color.white * 2.5f);
            yield return new WaitForSeconds(_flashDuration);
            SetEmissionColor(Color.black);
            _flashCoroutine = null;
        }

        private void SetEmissionColor(Color color)
        {
            for (int i = 0; i < _renderersToFlash.Count; i++)
            {
                var r = _renderersToFlash[i];
                if (r == null) continue;

                r.GetPropertyBlock(_propBlock);
                _propBlock.SetColor(EmissionColorId, color);
                r.SetPropertyBlock(_propBlock);
            }
        }

        private IEnumerator PunchScaleRoutine()
        {
            // Vuruş anında x ve z'den hafif şişip y'den basılma (Squash & Stretch)
            Vector3 punched = new Vector3(
                _initialLocalScale.x * (1f + _hitPunchScale),
                _initialLocalScale.y * (1f - _hitPunchScale * 0.7f),
                _initialLocalScale.z * (1f + _hitPunchScale)
            );
            transform.localScale = punched;

            float elapsed = 0f;
            float duration = 0.08f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / duration;
                transform.localScale = Vector3.Lerp(punched, _initialLocalScale, t);
                yield return null;
            }

            transform.localScale = _initialLocalScale;
            _punchCoroutine = null;
        }

        private void Die()
        {
            if (!_isAlive) return;
            _isAlive = false;

            if (_punchCoroutine != null)
            {
                StopCoroutine(_punchCoroutine);
                _punchCoroutine = null;
            }

            // Çarpışmaları kapat
            var colliders = GetComponentsInChildren<Collider>();
            for (int i = 0; i < colliders.Length; i++)
            {
                if (colliders[i] != null) colliders[i].enabled = false;
            }

            // Yeniden doğma sürecini başlat
            StartCoroutine(RespawnRoutine());

            try
            {
                OnTargetDestroyed?.Invoke();

                if (GameManager.Instance != null)
                {
                    GameManager.Instance.NotifyTargetDefeated();
                }
            }
            catch (Exception ex)
            {
                UnityEngine.Debug.LogError($"[TargetCore] Hedef patlama bildiriminde hata: {ex.Message}");
            }
        }

        private IEnumerator RespawnRoutine()
        {
            // Patlama anında hedefi küçült / gizle
            float elapsed = 0f;
            float shrinkDuration = 0.15f;
            Vector3 curScale = transform.localScale;

            while (elapsed < shrinkDuration)
            {
                elapsed += Time.deltaTime;
                transform.localScale = Vector3.Lerp(curScale, Vector3.zero, elapsed / shrinkDuration);
                yield return null;
            }

            transform.localScale = Vector3.zero;

            // Bekleme süresi
            yield return new WaitForSeconds(_respawnDelay);

            // Yeni seviyeye göre canı ve durumları sıfırla
            InitializeHealth();

            // Tüm collider'ları tekrar aç
            var colliders = GetComponentsInChildren<Collider>();
            for (int i = 0; i < colliders.Length; i++)
            {
                if (colliders[i] != null) colliders[i].enabled = true;
            }

            // Büyüyerek geri gelme (Pop-in)
            elapsed = 0f;
            float popDuration = 0.2f;
            while (elapsed < popDuration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / popDuration;
                // Easing: Overshoot / Back-out
                float scaleMod = Mathf.Sin(t * Mathf.PI * 0.5f);
                transform.localScale = _initialLocalScale * scaleMod;
                yield return null;
            }

            transform.localScale = _initialLocalScale;

            OnTargetRespawned?.Invoke();

            if (GameManager.Instance != null)
            {
                GameManager.Instance.NotifyTargetRespawned();
            }
        }
    }
}
