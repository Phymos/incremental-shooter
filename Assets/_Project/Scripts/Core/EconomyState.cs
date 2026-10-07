// ─────────────────────────────────────────────────────────────────────────────
// EconomyState.cs  –  Oyuncunun çalışma zamanı ekonomi durumu (POCO)
// ─────────────────────────────────────────────────────────────────────────────
// JSON serialize'a uygun, MonoBehaviour bağımsız saf veri sınıfı.
// GameManager bu yapıyı tutar, UpgradeManager & SaveSystem okur/yazar.
// ─────────────────────────────────────────────────────────────────────────────

using System;

namespace IncrementalShooter.Core
{
    /// <summary>
    /// Oyuncunun tüm ilerlemesini temsil eden saf veri nesnesi.
    /// JSON'a kolayca serialize/deserialize edilir.
    /// </summary>
    [Serializable]
    public class EconomyState
    {
        // ── Para ──
        public double gold;

        // ── Hedef Seviye ──
        public int currentTargetLevel;

        // ── Tıklama Silahı ──
        public int clickUpgradeLevel;

        // ── Taret Sistemi ──
        public int turretsOwned;
        public int turretUpgradeLevel;

        // ── Prestige ──
        public int prestigeCount;

        // ── IGTAP / Speedrun & Klon Sistemi ──
        public int cloneCount = 1;              // Aktif çalışan klon sayısı (başlangıç: 1)
        public float bestClearTime = 0f;        // En iyi bitiriş süresi (0f = henüz rekor yok)
        public int speedUpgradeLevel = 0;       // Oyuncu koşu hızı seviyesi
        public bool doubleJumpUnlocked = false; // Çift zıplama yeteneği açık mı?
        public int cloneYieldLevel = 0;         // Klon tur başına altın çarpanı seviyesi

        // ── İstatistikler ──
        public double totalDamageDealt;
        public double totalGoldEarned;
        public int    totalTargetsDestroyed;
        public int    totalSpeedrunsCompleted;
        public double totalPlayTimeSeconds;

        /// <summary>Tamamen sıfırlanmış varsayılan durum.</summary>
        public static EconomyState CreateDefault()
        {
            return new EconomyState
            {
                gold                   = 0,
                currentTargetLevel     = 0,
                clickUpgradeLevel      = 0,
                turretsOwned           = 0,
                turretUpgradeLevel     = 0,
                prestigeCount          = 0,
                totalDamageDealt       = 0,
                totalGoldEarned        = 0,
                totalTargetsDestroyed  = 0,
                totalPlayTimeSeconds   = 0
            };
        }

        /// <summary>
        /// Prestige sıfırlaması: altın ve yükseltmeler sıfırlanır,
        /// prestige sayacı ve istatistikler korunur.
        /// </summary>
        public void ApplyPrestige()
        {
            prestigeCount++;
            gold                = 0;
            currentTargetLevel  = 0;
            clickUpgradeLevel   = 0;
            turretsOwned        = 0;
            turretUpgradeLevel  = 0;
        }
    }
}
