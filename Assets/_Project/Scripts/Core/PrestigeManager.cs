// ─────────────────────────────────────────────────────────────────────────────
// PrestigeManager.cs  –  Prestige / Rebirth Yaşam Döngüsü & Töreni
// ─────────────────────────────────────────────────────────────────────────────
// Hedef seviye eşiği aşıldığında (örn: Seviye 10+) tüm ilerlemeyi sıfırlayarak
// kalıcı küresel hasar ve altın çarpanı kazandırır.
// Juiciness (ekran sarsıntısı, patlama) ve anlık JSON kaydı içerir.
// ─────────────────────────────────────────────────────────────────────────────

using System;
using UnityEngine;
using IncrementalShooter.Combat;
using IncrementalShooter.Juice;
using IncrementalShooter.Persistence;
using IncrementalShooter.Utility;

namespace IncrementalShooter.Core
{
    public class PrestigeManager : MonoBehaviour
    {
        public static PrestigeManager Instance { get; private set; }

        [Header("── Görsel / Juiciness Efektleri ──")]
        [Tooltip("Prestige yapıldığında patlatılacak sarsıntı miktarı.")]
        [SerializeField] private float _prestigeTrauma = 1f;

        [Tooltip("Prestige anında merkezde oynatılacak parçacık efekti (opsiyonel).")]
        [SerializeField] private ParticleSystem _prestigeVFX;

        // ── Olaylar ──
        public static event Action<int, double> OnPrestigeCeremonyCompleted; // count, multiplier

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
        }

        /// <summary>
        /// Oyuncu şu an Prestige yapabilir mi?
        /// </summary>
        public bool CanPrestige()
        {
            if (GameManager.Instance == null || GameManager.Instance.Economy == null) return false;
            return GameManager.Instance.Economy.CanPrestige();
        }

        /// <summary>
        /// Bir sonraki Prestige sonrası elde edilecek çarpanı döndürür.
        /// </summary>
        public double GetNextMultiplier()
        {
            if (GameManager.Instance == null || GameManager.Instance.Balance == null) return 1.0;
            int nextCount = (GameManager.Instance.EconomyState?.prestigeCount ?? 0) + 1;
            return GameManager.Instance.Balance.GetPrestigeMultiplier(nextCount);
        }

        /// <summary>
        /// Bir sonraki çarpanın formatlanmış metni (UI için).
        /// </summary>
        public string GetNextMultiplierFormatted()
        {
            return $"×{GetNextMultiplier():F2}";
        }

        /// <summary>
        /// Prestige işlemini ve sahne sıfırlama törenini yürütür.
        /// UI butonunun OnClick event'ine bağlanabilir.
        /// </summary>
        [ContextMenu("Prestige Yap")]
        public bool ExecutePrestige()
        {
            if (!CanPrestige())
            {
                UnityEngine.Debug.LogWarning("[PrestigeManager] Prestige kilidi henüz açılmadı!");
                return false;
            }

            // 1. Ekonomiyi sıfırla ve sayacı artır
            bool success = GameManager.Instance.Economy.TryPrestige();
            if (!success) return false;

            int newCount = GameManager.Instance.EconomyState.prestigeCount;
            double newMultiplier = GameManager.Instance.Economy.PrestigeMultiplier;

            // 2. Sahnedeki hedefi temel canına sıfırla
            var target = GameManager.Instance.CurrentTarget != null
                ? GameManager.Instance.CurrentTarget
                : FindFirstObjectByType<TargetCore>();

            if (target != null)
            {
                target.InitializeHealth();
            }

            // 3. Taretleri sıfırla (sahnedeki taret slotlarını kapat)
            var turretManager = FindFirstObjectByType<TurretManager>();
            if (turretManager != null)
            {
                turretManager.RefreshActiveTurrets();
            }

            // 4. Game Feel: Kamera sarsıntısı ve VFX
            if (CameraShake.Instance != null)
            {
                CameraShake.Instance.AddTrauma(_prestigeTrauma);
            }

            if (_prestigeVFX != null)
            {
                _prestigeVFX.Play(true);
            }

            // 5. Veri Kaydı: Anında diske yaz
            if (SaveManager.Instance != null)
            {
                SaveManager.Instance.SaveGame();
            }

            OnPrestigeCeremonyCompleted?.Invoke(newCount, newMultiplier);
            UnityEngine.Debug.Log($"<color=yellow>[PrestigeManager] PRESTIGE #{newCount} tamamlandı! Yeni Çarpan: ×{newMultiplier:F2}</color>");

            return true;
        }
    }
}
