// ─────────────────────────────────────────────────────────────────────────────
// DamageTextPool.cs  –  Yüksek Performanslı Hasar Yazısı Havuzu
// ─────────────────────────────────────────────────────────────────────────────
// Saniyede yüzlerce mermi atıldığında Garbage Collector (GC) baskısını ve
// Instantiate/Destroy maliyetini sıfıra indirmek için önceden üretilmiş havuz kullanır.
// ─────────────────────────────────────────────────────────────────────────────

using System.Collections.Generic;
using UnityEngine;
using IncrementalShooter.Core;
using IncrementalShooter.Combat;

namespace IncrementalShooter.Juice
{
    public class DamageTextPool : MonoBehaviour
    {
        public static DamageTextPool Instance { get; private set; }

        [Header("── Prefab & Havuz Boyutu ──")]
        [Tooltip("Prefab üzerinde TextMeshPro ve DamageTextItem bulunmalıdır.")]
        [SerializeField] private DamageTextItem _textPrefab;

        [Tooltip("Sahne başında önceden belleğe yüklenecek nesne sayısı.")]
        [SerializeField] private int _prewarmCount = 60;

        [Tooltip("Ekranda aynı anda bulunabilecek maksimum aktif hasar sayısı (FPS koruması).")]
        [SerializeField] private int _maxActiveTexts = 75;

        // ── Havuz Koleksiyonları ──
        private readonly Queue<DamageTextItem> _availablePool = new Queue<DamageTextItem>();
        private readonly List<DamageTextItem> _activeItems = new List<DamageTextItem>();

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            PrewarmPool();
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
                target.OnDamageReceived += HandleDamageReceived;
            }
        }

        private void PrewarmPool()
        {
            if (_textPrefab == null) return;

            for (int i = 0; i < _prewarmCount; i++)
            {
                CreateNewPoolItem();
            }
        }

        private DamageTextItem CreateNewPoolItem()
        {
            DamageTextItem item = Instantiate(_textPrefab, transform);
            item.gameObject.SetActive(false);
            _availablePool.Enqueue(item);
            return item;
        }

        private void HandleDamageReceived(DamageInfo info)
        {
            SpawnDamageText(info);
        }

        /// <summary>
        /// Hasar bilgisini alıp havuzdan bir yazı çıkartarak hedefe fırlatır.
        /// </summary>
        public void SpawnDamageText(DamageInfo info)
        {
            if (_textPrefab == null) return;

            // Ekran kalabalığını ve FPS düşüşünü önlemek için taret darbelerinde seyreltme
            if (_activeItems.Count >= _maxActiveTexts)
            {
                // Kritik veya zayıf nokta değilse atla
                if (!info.IsCritical && !info.IsWeakspot)
                {
                    return;
                }
            }

            DamageTextItem item;
            if (_availablePool.Count > 0)
            {
                item = _availablePool.Dequeue();
            }
            else
            {
                // Havuz boşaldıysa en eski aktifi geri çağır (circular recycle)
                if (_activeItems.Count > 0)
                {
                    item = _activeItems[0];
                    _activeItems.RemoveAt(0);
                }
                else
                {
                    item = CreateNewPoolItem();
                }
            }

            _activeItems.Add(item);

            // Vuruş noktasına ufak rastgele ofset vererek üst üste binmeyi engelle
            Vector3 spawnPos = info.HitPoint + UnityEngine.Random.insideUnitSphere * 0.35f;
            item.transform.position = spawnPos;
            item.gameObject.SetActive(true);

            item.Launch(info, ReturnToPool);
        }

        private void ReturnToPool(DamageTextItem item)
        {
            if (item == null) return;

            item.gameObject.SetActive(false);
            _activeItems.Remove(item);
            _availablePool.Enqueue(item);
        }
    }
}
