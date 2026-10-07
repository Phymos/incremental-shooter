// ─────────────────────────────────────────────────────────────────────────────
// EconomyDebugLogger.cs  –  Runtime debug: Ekonomi doğrulama aracı
// ─────────────────────────────────────────────────────────────────────────────
// Sahneye atılır; Play modda Console'a ekonomi olaylarını loglar.
// Production build'lerde otomatik olarak devre dışı kalır.
// ─────────────────────────────────────────────────────────────────────────────

using UnityEngine;
using IncrementalShooter.Core;
using IncrementalShooter.Utility;

namespace IncrementalShooter.Diagnostics
{
    /// <summary>
    /// EconomyController olaylarını dinleyip Console'a loglayan debug bileşeni.
    /// Aşama 2'de GameManager hazır olduğunda otomatik bağlanır.
    /// Şimdilik bağımsız test için kullanılabilir.
    /// </summary>
    public class EconomyDebugLogger : MonoBehaviour
    {
        [Header("Referanslar")]
        [Tooltip("Inspector'dan atanır. Aşama 2'de GameManager üzerinden de bağlanabilir.")]
        [SerializeField] private Data.GameBalanceData _balanceData;

        private EconomyController _economy;

        private void Awake()
        {
            #if !UNITY_EDITOR && !DEVELOPMENT_BUILD
                Destroy(gameObject);
                return;
            #endif

            if (_balanceData == null)
            {
                UnityEngine.Debug.LogError("[EconomyDebug] GameBalanceData atanmadı!");
                return;
            }

            // Test amaçlı bağımsız ekonomi oluştur
            var state = EconomyState.CreateDefault();
            _economy  = new EconomyController(_balanceData, state);

            SubscribeEvents();
            RunQuickTest();
        }

        private void SubscribeEvents()
        {
            _economy.OnGoldChanged       += g  => Log($"💰 Altın: {NumberFormatter.Format(g)}");
            _economy.OnTargetLevelUp     += lv => Log($"⬆ Hedef Seviye: {lv}");
            _economy.OnUpgradePurchased  += (t, lv) => Log($"🔧 Yükseltme: {t} → Lv.{lv}");
            _economy.OnPrestigeActivated += pc => Log($"⭐ PRESTIGE #{pc}");
            _economy.OnClickDamageDealt  += (d, c) =>
                Log($"🎯 Tıklama: {NumberFormatter.Format(d)}{(c ? " CRITICAL!" : "")}");
            _economy.OnTurretDamageDealt += d  => Log($"🔫 Taret: {NumberFormatter.Format(d)}");
        }

        private void RunQuickTest()
        {
            Log("═══ EKONOMİ HIZLI TEST ═══");

            // Seviye 0 hedef canı
            Log($"Hedef Can (Lv.0): {NumberFormatter.Format(_economy.GetCurrentTargetHealth())}");

            // Biraz altın ekle ve yükseltmeleri test et
            _economy.AddGold(10000);
            Log($"10.000 altın eklendi.");

            // Tıklama yükseltme x5
            for (int i = 0; i < 5; i++)
                _economy.TryUpgradeClick();

            // 2 taret satın al
            _economy.TryBuyTurret();
            _economy.TryBuyTurret();

            // Taret DPS yükseltme x3
            for (int i = 0; i < 3; i++)
                _economy.TryUpgradeTurretDps();

            // Hasar ve DPS
            var (dmg, crit) = _economy.RollClickDamage();
            Log($"Toplam DPS: {NumberFormatter.FormatDps(_economy.GetEstimatedTotalDps())}");
            Log($"Tahmini TTK: {_economy.GetEstimatedTimeToKill():F1}s");
            Log($"Kalan Altın: {NumberFormatter.Format(_economy.State.gold)}");

            // Hedef yok et
            _economy.OnTargetDestroyed();
            Log($"Hedef yok edildi. Yeni seviye: {_economy.State.currentTargetLevel}");
            Log($"Yeni Hedef Can: {NumberFormatter.Format(_economy.GetCurrentTargetHealth())}");

            Log("═══ TEST TAMAMLANDI ═══");
        }

        private void Log(string msg)
        {
            UnityEngine.Debug.Log($"<color=cyan>[EconomyDebug]</color> {msg}");
        }
    }
}
