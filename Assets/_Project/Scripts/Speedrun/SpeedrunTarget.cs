// ─────────────────────────────────────────────────────────────────────────────
// SpeedrunTarget.cs  –  Parkur İçindeki Hedef / Düşman Drone
// ─────────────────────────────────────────────────────────────────────────────
// IDamageable arayüzünü uygular. Vurulduğunda hasar numaraları ve kıvılcım çıkarır.
// Yok edildiğinde patlama efekti verir ve parkur yöneticisine haber verir.
// ─────────────────────────────────────────────────────────────────────────────

using System;
using UnityEngine;
using IncrementalShooter.Core;
using IncrementalShooter.Juice;

namespace IncrementalShooter.Speedrun
{
    public class SpeedrunTarget : MonoBehaviour, IDamageable
    {
        [Header("── Hedef Ayarları ──")]
        [SerializeField] private double _maxHealth = 20.0;
        [SerializeField] private bool _isFloating = true;
        [SerializeField] private float _floatAmplitude = 0.25f;
        [SerializeField] private float _floatFrequency = 2.0f;

        [Header("── Devriye Hareketi (Opsiyonel) ──")]
        [SerializeField] private bool _isPatrolling = false;
        [SerializeField] private Vector3 _patrolOffset = new Vector3(3f, 0f, 0f);
        [SerializeField] private float _patrolSpeed = 1.5f;

        [Header("── Görsel Referanslar ──")]
        [SerializeField] private MeshRenderer _meshRenderer;
        [SerializeField] private Collider _targetCollider;

        private double _currentHealth;
        private bool _isAlive = true;
        private Vector3 _initialLocalPos;
        private Material _instancedMat;
        private Color _originalColor;
        private float _flashTimer = 0f;
        private Renderer[] _allRenderers;
        private Collider[] _allColliders;

        public event Action<SpeedrunTarget> OnTargetKilled;

        public double CurrentHealth => _currentHealth;
        public double MaxHealth => _maxHealth;
        public bool IsAlive => _isAlive;
        public Transform Transform => transform;
        public float HealthRatio => (float)(_currentHealth / Math.Max(1.0, _maxHealth));

        private void Awake()
        {
            _initialLocalPos = transform.localPosition;
            if (_targetCollider == null) _targetCollider = GetComponent<Collider>();
            if (_meshRenderer == null) _meshRenderer = GetComponentInChildren<MeshRenderer>();

            _allRenderers = GetComponentsInChildren<Renderer>(true);
            _allColliders = GetComponentsInChildren<Collider>(true);

            if (_meshRenderer != null)
            {
                _instancedMat = _meshRenderer.material;
                _originalColor = _instancedMat.color;
            }

            ResetTarget();
        }

        private void Update()
        {
            if (!_isAlive) return;

            // Görsel Yanıp Sönme (Hit Flash)
            if (_flashTimer > 0f)
            {
                _flashTimer -= Time.deltaTime;
                if (_flashTimer <= 0f && _instancedMat != null)
                {
                    _instancedMat.color = _originalColor;
                }
            }

            // Hafif Havada Süzülme ve Devriye
            Vector3 offset = Vector3.zero;

            if (_isFloating)
            {
                offset.y = Mathf.Sin(Time.time * _floatFrequency) * _floatAmplitude;
            }

            if (_isPatrolling)
            {
                float t = (Mathf.Sin(Time.time * _patrolSpeed) + 1f) * 0.5f;
                offset += Vector3.Lerp(-_patrolOffset, _patrolOffset, t);
            }

            transform.localPosition = _initialLocalPos + offset;
        }

        public void TakeDamage(DamageInfo damageInfo)
        {
            if (!_isAlive) return;

            _currentHealth -= damageInfo.Amount;

            if (damageInfo.HitPoint == Vector3.zero)
            {
                damageInfo.HitPoint = transform.position;
            }

            // Juice: Hasar sayısı
            if (DamageTextPool.Instance != null)
            {
                DamageTextPool.Instance.SpawnDamageText(damageInfo);
            }

            // Juice: Kıvılcım VFX
            if (ImpactFXPool.Instance != null && damageInfo.HitPoint != Vector3.zero)
            {
                ImpactFXPool.Instance.PlayImpact(damageInfo.HitPoint, damageInfo.HitNormal, damageInfo.IsCritical);
            }

            // Hit Flash
            if (_instancedMat != null)
            {
                _instancedMat.color = Color.white;
                _flashTimer = 0.08f;
            }

            if (_currentHealth <= 0)
            {
                Die(damageInfo);
            }
        }

        private void Die(DamageInfo damageInfo)
        {
            _isAlive = false;

            // Patlama VFX & Kamera Titremesi
            if (ImpactFXPool.Instance != null)
            {
                ImpactFXPool.Instance.PlayExplosion(transform.position);
            }

            if (CameraShake.Instance != null)
            {
                CameraShake.Instance.AddTrauma(0.12f);
            }

            if (_allRenderers != null)
            {
                for (int i = 0; i < _allRenderers.Length; i++)
                {
                    if (_allRenderers[i] != null) _allRenderers[i].enabled = false;
                }
            }

            if (_allColliders != null)
            {
                for (int i = 0; i < _allColliders.Length; i++)
                {
                    if (_allColliders[i] != null) _allColliders[i].enabled = false;
                }
            }

            OnTargetKilled?.Invoke(this);
        }

        public void ResetTarget()
        {
            _currentHealth = _maxHealth;
            _isAlive = true;
            _flashTimer = 0f;

            if (_instancedMat != null)
            {
                _instancedMat.color = _originalColor;
            }

            if (_allRenderers != null)
            {
                for (int i = 0; i < _allRenderers.Length; i++)
                {
                    if (_allRenderers[i] != null) _allRenderers[i].enabled = true;
                }
            }

            if (_allColliders != null)
            {
                for (int i = 0; i < _allColliders.Length; i++)
                {
                    if (_allColliders[i] != null) _allColliders[i].enabled = true;
                }
            }

            transform.localPosition = _initialLocalPos;
        }
    }
}
