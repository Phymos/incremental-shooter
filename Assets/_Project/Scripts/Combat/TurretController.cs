// ─────────────────────────────────────────────────────────────────────────────
// TurretController.cs  –  Modüler Otomatik 3D Taret Sistemi
// ─────────────────────────────────────────────────────────────────────────────
// Hedefi sürekli takip eder, bağımsız ateş frekansıyla Raycast tabanlı ateş eder.
// Muzzle flash, namlu geri tepmesi (Recoil) ve mermi izi (Tracer) içerir.
// Rigidbody mermi KULLANMAZ, yüksek performanslıdır.
// ─────────────────────────────────────────────────────────────────────────────

using System;
using System.Collections;
using UnityEngine;
using IncrementalShooter.Core;

namespace IncrementalShooter.Combat
{
    public class TurretController : MonoBehaviour
    {
        [Header("── Pivot & Namlu Referansları ──")]
        [Tooltip("Hedefe doğru dönecek olan taret başlığı/kulesi.")]
        [SerializeField] private Transform _turretHead;

        [Tooltip("Merminin çıktığı namlu ucu.")]
        [SerializeField] private Transform _muzzlePoint;

        [Tooltip("Geri tepecek olan namlu parçası (opsiyonel).")]
        [SerializeField] private Transform _barrelTransform;

        [Tooltip("Namlu alevi parçacık efekti.")]
        [SerializeField] private ParticleSystem _muzzleFlash;

        [Tooltip("Mermi izi için LineRenderer prefab'ı (opsiyonel).")]
        [SerializeField] private LineRenderer _tracerPrefab;

        [Header("── Takip ve Nişan Ayarları ──")]
        [Tooltip("Taret başlığının hedefe dönme hızı.")]
        [SerializeField] private float _rotationSpeed = 8f;

        [Tooltip("Hedefe bakarken sadece Y ekseninde mi dönsün? (Diorama taretler için ideal)")]
        [SerializeField] private bool _yawOnly = false;

        [Header("── Game Feel / Geri Tepme (Recoil) ──")]
        [SerializeField] private float _recoilDistance = 0.08f;
        [SerializeField] private float _recoilRecoverySpeed = 18f;

        // ── Durum Değişkenleri ──
        private TargetCore _target;
        private float _fireTimer;
        private Vector3 _initialBarrelLocalPos;
        private Vector3 _barrelRecoilOffset;

        // ── Olaylar ──
        public static event Action<TurretController, Vector3, Vector3> OnTurretFired; // turret, muzzle, hitPoint

        private void Awake()
        {
            if (_barrelTransform != null)
            {
                _initialBarrelLocalPos = _barrelTransform.localPosition;
            }
        }

        private void Start()
        {
            ResolveTarget();
        }

        private void Update()
        {
            HandleBarrelRecovery();

            if (_target == null || !_target.IsAlive)
            {
                ResolveTarget();
                return;
            }

            TrackTarget();
            HandleFiring();
        }

        private void ResolveTarget()
        {
            if (GameManager.Instance != null && GameManager.Instance.CurrentTarget != null)
            {
                _target = GameManager.Instance.CurrentTarget;
            }
            else
            {
                _target = FindFirstObjectByType<TargetCore>();
            }
        }

        private void TrackTarget()
        {
            if (_turretHead == null || _target == null) return;

            Vector3 targetCenter = _target.transform.position;
            Vector3 direction = targetCenter - _turretHead.position;

            if (_yawOnly)
            {
                direction.y = 0f;
            }

            if (direction.sqrMagnitude > 0.001f)
            {
                Quaternion targetRot = Quaternion.LookRotation(direction);
                _turretHead.rotation = Quaternion.Slerp(_turretHead.rotation, targetRot, Time.deltaTime * _rotationSpeed);
            }
        }

        private void HandleFiring()
        {
            if (GameManager.Instance == null || GameManager.Instance.Economy == null) return;
            if (GameManager.Instance.CurrentState != GameState.Playing) return;

            float fireRate = GameManager.Instance.Economy.GetCurrentTurretFireRate();
            if (fireRate <= 0.01f) fireRate = 1f;

            float fireInterval = 1f / fireRate;
            _fireTimer += Time.deltaTime;

            if (_fireTimer >= fireInterval)
            {
                _fireTimer = 0f;
                Fire();
            }
        }

        private void Fire()
        {
            if (_target == null || !_target.IsAlive) return;

            Vector3 muzzlePos = _muzzlePoint != null ? _muzzlePoint.position : transform.position;
            Vector3 targetPos = _target.transform.position;

            // Namlu alevi
            if (_muzzleFlash != null)
            {
                _muzzleFlash.Play(true);
            }

            // Namlu geri tepmesi
            ApplyBarrelRecoil();

            // Mermi izi
            SpawnTracer(muzzlePos, targetPos);

            // Hasar hesaplama: Ekonomi sisteminden taret DPS'ini ve atış başına hasarı çek
            double dps = GameManager.Instance.Economy.GetCurrentTurretDps();
            float fireRate = GameManager.Instance.Economy.GetCurrentTurretFireRate();
            double damagePerShot = fireRate > 0 ? (dps / fireRate) : dps;

            Vector3 hitNormal = (muzzlePos - targetPos).normalized;

            DamageInfo damageInfo = new DamageInfo(
                damagePerShot,
                false, // Otomatik taretler varsayılan olarak normal hasar verir
                false,
                targetPos,
                hitNormal,
                DamageSource.Turret
            );

            _target.TakeDamage(damageInfo);

            // Ekonomiye taret hasarını kaydet
            GameManager.Instance.Economy.RecordTurretDamage(damagePerShot);

            // Vuruş altını
            if (GameManager.Instance.Balance != null && GameManager.Instance.Balance.goldPerHit > 0)
            {
                GameManager.Instance.Economy.AddGold(GameManager.Instance.Balance.goldPerHit * 0.2); // Taret vuruşlarına oransal altın
            }

            OnTurretFired?.Invoke(this, muzzlePos, targetPos);
        }

        private void ApplyBarrelRecoil()
        {
            if (_barrelTransform == null) return;

            _barrelRecoilOffset = -Vector3.forward * _recoilDistance;
            _barrelTransform.localPosition = _initialBarrelLocalPos + _barrelRecoilOffset;
        }

        private void HandleBarrelRecovery()
        {
            if (_barrelTransform == null) return;

            if (_barrelRecoilOffset.sqrMagnitude > 0.0001f)
            {
                _barrelRecoilOffset = Vector3.Lerp(_barrelRecoilOffset, Vector3.zero, Time.deltaTime * _recoilRecoverySpeed);
                _barrelTransform.localPosition = _initialBarrelLocalPos + _barrelRecoilOffset;
            }
        }

        private void SpawnTracer(Vector3 start, Vector3 end)
        {
            if (_tracerPrefab == null) return;

            LineRenderer tracer = Instantiate(_tracerPrefab, start, Quaternion.identity);
            tracer.positionCount = 2;
            tracer.SetPosition(0, start);
            tracer.SetPosition(1, end);

            StartCoroutine(FadeTracer(tracer));
        }

        private IEnumerator FadeTracer(LineRenderer tracer)
        {
            float elapsed = 0f;
            float duration = 0.04f;
            Color startColor = tracer.startColor;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float alpha = 1f - (elapsed / duration);
                tracer.startColor = new Color(startColor.r, startColor.g, startColor.b, alpha);
                tracer.endColor = new Color(startColor.r, startColor.g, startColor.b, alpha);
                yield return null;
            }

            Destroy(tracer.gameObject);
        }
    }
}
