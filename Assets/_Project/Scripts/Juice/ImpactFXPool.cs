// ─────────────────────────────────────────────────────────────────────────────
// ImpactFXPool.cs  –  Vuruş Kıvılcımı & Patlama Parçacık Havuzu
// ─────────────────────────────────────────────────────────────────────────────
// Merminin veya lazerin çarptığı noktada yüzey normaline göre kıvılcım,
// metal şarapnelleri ve hedef öldüğünde patlama VFX'i tetikler.
// Tamamen Object Pooling ile çalışır.
// ─────────────────────────────────────────────────────────────────────────────

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using IncrementalShooter.Core;
using IncrementalShooter.Combat;

namespace IncrementalShooter.Juice
{
    public class ImpactFXPool : MonoBehaviour
    {
        public static ImpactFXPool Instance { get; private set; }

        [Header("── Parçacık Prefab'ları ──")]
        [Tooltip("Standart metal vuruş kıvılcımı prefab'ı (ParticleSystem).")]
        [SerializeField] private ParticleSystem _sparkPrefab;

        [Tooltip("Kritik veya zayıf nokta vuruşlarında çıkan zengin altın kıvılcım (opsiyonel).")]
        [SerializeField] private ParticleSystem _critSparkPrefab;

        [Tooltip("Hedef yok edildiğinde merkezde patlayacak dev enkaz/patlama efekti.")]
        [SerializeField] private ParticleSystem _explosionPrefab;

        [Header("── Havuz Boyutları ──")]
        [SerializeField] private int _sparkPoolSize = 35;
        [SerializeField] private int _critPoolSize = 15;

        // ── Havuz Listeleri ──
        private readonly Queue<ParticleSystem> _sparkPool = new Queue<ParticleSystem>();
        private readonly Queue<ParticleSystem> _critPool = new Queue<ParticleSystem>();

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            Prewarm();
        }

        private void Start()
        {
            HookEvents();
        }

        private void HookEvents()
        {
            var target = FindFirstObjectByType<TargetCore>();
            if (target != null)
            {
                target.OnDamageReceived += HandleDamageReceived;
                target.OnTargetDestroyed += HandleTargetDestroyed;
            }
        }

        private void Prewarm()
        {
            if (_sparkPrefab != null)
            {
                for (int i = 0; i < _sparkPoolSize; i++)
                {
                    var ps = Instantiate(_sparkPrefab, transform);
                    ps.gameObject.SetActive(false);
                    _sparkPool.Enqueue(ps);
                }
            }

            if (_critSparkPrefab != null)
            {
                for (int i = 0; i < _critPoolSize; i++)
                {
                    var ps = Instantiate(_critSparkPrefab, transform);
                    ps.gameObject.SetActive(false);
                    _critPool.Enqueue(ps);
                }
            }
        }

        private void HandleDamageReceived(DamageInfo info)
        {
            PlayImpact(info.HitPoint, info.HitNormal, info.IsCritical || info.IsWeakspot);
        }

        private void HandleTargetDestroyed()
        {
            var target = GameManager.Instance != null ? GameManager.Instance.CurrentTarget : FindFirstObjectByType<TargetCore>();
            Vector3 center = target != null ? target.transform.position : Vector3.zero;

            PlayExplosion(center);
        }

        /// <summary>
        /// Belirtilen noktada yüzey normaline göre kıvılcım patlatır.
        /// </summary>
        public void PlayImpact(Vector3 point, Vector3 normal, bool isCrit)
        {
            ParticleSystem prefab = isCrit && _critSparkPrefab != null ? _critSparkPrefab : _sparkPrefab;
            Queue<ParticleSystem> pool = isCrit && _critSparkPrefab != null ? _critPool : _sparkPool;

            if (prefab == null) return;

            ParticleSystem ps = null;
            if (pool.Count > 0)
            {
                ps = pool.Dequeue();
            }
            else
            {
                ps = Instantiate(prefab, transform);
            }

            ps.transform.position = point;
            if (normal.sqrMagnitude > 0.001f)
            {
                ps.transform.rotation = Quaternion.LookRotation(normal);
            }

            ps.gameObject.SetActive(true);
            ps.Play(true);

            StartCoroutine(RecycleRoutine(ps, pool, ps.main.duration));
        }

        /// <summary>
        /// Hedefin merkezinde patlama efektini oynatır.
        /// </summary>
        public void PlayExplosion(Vector3 position)
        {
            if (_explosionPrefab == null) return;

            ParticleSystem exp = Instantiate(_explosionPrefab, position, Quaternion.identity);
            exp.Play(true);
            Destroy(exp.gameObject, exp.main.duration + 0.5f);
        }

        private IEnumerator RecycleRoutine(ParticleSystem ps, Queue<ParticleSystem> targetPool, float delay)
        {
            yield return new WaitForSeconds(delay);
            if (ps != null)
            {
                ps.Stop(true);
                ps.gameObject.SetActive(false);
                targetPool.Enqueue(ps);
            }
        }
    }
}
