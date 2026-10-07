// ─────────────────────────────────────────────────────────────────────────────
// PlayerWeapon.cs  –  Raycast Tabanlı Manuel Silah
// ─────────────────────────────────────────────────────────────────────────────
// Fare ile nişan alma, sol tıkla ateş etme, namlu alevi, mermi izi (Tracer),
// zayıf nokta tespiti ve silah tepme (Recoil) hareketlerini yönetir.
// New Input System ile tam uyumludur.
// ─────────────────────────────────────────────────────────────────────────────

using System;
using System.Collections;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif
using IncrementalShooter.Core;

namespace IncrementalShooter.Combat
{
    public class PlayerWeapon : MonoBehaviour
    {
        [Header("── Ateşleme & Namlu Referansları ──")]
        [Tooltip("Merminin çıkış yapacağı namlu ucu pozisyonu.")]
        [SerializeField] private Transform _muzzlePoint;

        [Tooltip("Namlu alevi parçacık efekti.")]
        [SerializeField] private ParticleSystem _muzzleFlash;

        [Tooltip("Ateş edildiğinde parlayan namlu ışığı (opsiyonel).")]
        [SerializeField] private Light _muzzleLight;

        [Tooltip("Mermi izi için LineRenderer prefab'ı veya sahne referansı.")]
        [SerializeField] private LineRenderer _tracerPrefab;

        [Header("── Silah Ayarları ──")]
        [Tooltip("Sol tık basılı tutulduğunda sürekli ateş etsin mi?")]
        [SerializeField] private bool _autoFire = true;

        [Tooltip("FPS modunda ekran ortasındaki crosshair'den mi ateş edilsin?")]
        [SerializeField] private bool _useScreenCenter = true;

        [Tooltip("Raycast için hedef katmanları (varsayılan: Default + Weakspots).")]
        [SerializeField] private LayerMask _hitLayers = ~0;

        [Tooltip("Maksimum ateş menzili.")]
        [SerializeField] private float _maxRange = 100f;

        public bool IsFiringBlocked { get; set; } = false;

        [Header("── Juiciness / Silah Tepmesi (Recoil) ──")]
        [Tooltip("Ateş anında silahın geriye kayma mesafesi.")]
        [SerializeField] private float _recoilDistance = 0.12f;

        [Tooltip("Tepme sonrası silahın eski konumuna dönme hızı.")]
        [SerializeField] private float _recoilRecoverySpeed = 16f;

        // ── Durum Değişkenleri ──
        private float _lastFireTime;
        private Camera _mainCamera;
        private Vector3 _initialLocalPosition;
        private Vector3 _currentRecoilOffset;

        // ── Olaylar ──
        public static event Action<Vector3, Vector3, bool> OnWeaponFired; // MuzzlePos, HitPos, IsCrit
        public static event Action<RaycastHit, DamageInfo> OnHitRegistered;

        private void Awake()
        {
            _mainCamera = Camera.main;
            _initialLocalPosition = transform.localPosition;
        }

        private void Update()
        {
            HandleRecoilRecovery();
            HandleInput();
        }

        private void HandleRecoilRecovery()
        {
            if (_currentRecoilOffset.sqrMagnitude > 0.0001f)
            {
                _currentRecoilOffset = Vector3.Lerp(
                    _currentRecoilOffset,
                    Vector3.zero,
                    Time.deltaTime * _recoilRecoverySpeed
                );
                transform.localPosition = _initialLocalPosition + _currentRecoilOffset;
            }
        }

        private void HandleInput()
        {
            if (IsFiringBlocked) return;

            if (UnityEngine.EventSystems.EventSystem.current != null &&
                UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject())
            {
                return;
            }

            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing)
            {
                return;
            }

            bool fireTriggered = false;

#if ENABLE_INPUT_SYSTEM
            if (Mouse.current != null)
            {
                fireTriggered = _autoFire
                    ? Mouse.current.leftButton.isPressed
                    : Mouse.current.leftButton.wasPressedThisFrame;
            }
#else
            fireTriggered = _autoFire
                ? Input.GetMouseButton(0)
                : Input.GetMouseButtonDown(0);
#endif

            if (fireTriggered && CanFire())
            {
                Fire();
            }
        }

        private bool CanFire()
        {
            float cooldown = 0.12f;
            if (GameManager.Instance != null && GameManager.Instance.Balance != null)
            {
                cooldown = GameManager.Instance.Balance.clickCooldown;
            }

            return Time.time >= _lastFireTime + cooldown;
        }

        public void Fire()
        {
            _lastFireTime = Time.time;

            Vector2 screenPos;
            if (_useScreenCenter || Cursor.lockState == CursorLockMode.Locked)
            {
                screenPos = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            }
            else
            {
#if ENABLE_INPUT_SYSTEM
                screenPos = Mouse.current != null ? Mouse.current.position.ReadValue() : (Vector2)Input.mousePosition;
#else
                screenPos = Input.mousePosition;
#endif
            }

            Ray ray = _mainCamera != null
                ? _mainCamera.ScreenPointToRay(screenPos)
                : new Ray(transform.position, transform.forward);

            Vector3 hitPoint = ray.origin + ray.direction * _maxRange;
            Vector3 hitNormal = -ray.direction;
            bool hitSomething = false;

            if (Physics.Raycast(ray, out RaycastHit hit, _maxRange, _hitLayers, QueryTriggerInteraction.Collide))
            {
                hitPoint = hit.point;
                hitNormal = hit.normal;
                hitSomething = true;

                ProcessHit(hit);
            }

            // Muzzle FX
            PlayMuzzleEffects();

            // Mermi İzi (Tracer)
            Vector3 origin = _muzzlePoint != null ? _muzzlePoint.position : transform.position;
            SpawnBulletTracer(origin, hitPoint);

            // Silah Tepmesi
            ApplyRecoil();

            OnWeaponFired?.Invoke(origin, hitPoint, false);
        }

        private void ProcessHit(RaycastHit hit)
        {
            // Vurulan obje üzerinde IDamageable var mı?
            IDamageable damageable = hit.collider.GetComponent<IDamageable>();
            if (damageable == null)
            {
                damageable = hit.collider.GetComponentInParent<IDamageable>();
            }

            if (damageable == null || !damageable.IsAlive) return;

            // Ekonomi sisteminden temel hasar ve kritik vuruş çek
            double rawDamage = 5.0;
            bool isCrit = false;

            if (GameManager.Instance != null && GameManager.Instance.Economy != null)
            {
                var roll = GameManager.Instance.Economy.RollClickDamage();
                rawDamage = roll.damage;
                isCrit = roll.isCrit;

                // Vuruş başına anlık altın
                if (GameManager.Instance.Balance != null)
                {
                    GameManager.Instance.Economy.AddGold(GameManager.Instance.Balance.goldPerHit);
                }
            }

            DamageInfo damageInfo = new DamageInfo(
                rawDamage,
                isCrit,
                false, // Weakspot bileşeni varsa kendi içinde true yapar
                hit.point,
                hit.normal,
                DamageSource.PlayerClick
            );

            damageable.TakeDamage(damageInfo);

            OnHitRegistered?.Invoke(hit, damageInfo);
        }

        private void PlayMuzzleEffects()
        {
            if (_muzzleFlash != null)
            {
                _muzzleFlash.Play(true);
            }

            if (_muzzleLight != null)
            {
                StartCoroutine(MuzzleLightFlash());
            }
        }

        private IEnumerator MuzzleLightFlash()
        {
            _muzzleLight.enabled = true;
            yield return new WaitForSeconds(0.04f);
            _muzzleLight.enabled = false;
        }

        private void SpawnBulletTracer(Vector3 start, Vector3 end)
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
            float duration = 0.05f;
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

        private void ApplyRecoil()
        {
            // Silahı kendi yerel z ekseninde geriye doğru it
            _currentRecoilOffset = -Vector3.forward * _recoilDistance;
            transform.localPosition = _initialLocalPosition + _currentRecoilOffset;
        }
    }
}
