// ─────────────────────────────────────────────────────────────────────────────
// EconomyController.cs  –  Ekonomi iş mantığı katmanı
// ─────────────────────────────────────────────────────────────────────────────
// GameBalanceData (salt-okunur formüller) ile EconomyState (değişken veri)
// arasında köprü kurar. Satın alma, hasar sorgulama, altın kazanımı ve
// prestige işlemlerini yönetir.
// ─────────────────────────────────────────────────────────────────────────────

using System;
using UnityEngine;
using IncrementalShooter.Data;

namespace IncrementalShooter.Core
{
    /// <summary>
    /// Ekonomik tüm işlemlerin geçtiği merkezi denetleyici.
    /// MonoBehaviour değildir; GameManager tarafından sahiplenilir.
    /// </summary>
    public class EconomyController
    {
        // ── Bağımlılıklar ──
        private readonly GameBalanceData _balance;
        private readonly EconomyState   _state;

        // ── Olaylar (Event) ── UI, ses ve VFX bu olaylara abone olur.
        public event Action<double>              OnGoldChanged;       // yeni toplam
        public event Action<int>                 OnTargetLevelUp;     // yeni seviye
        public event Action<UpgradeType, int>    OnUpgradePurchased;  // tür, yeni seviye
        public event Action<int>                 OnPrestigeActivated; // yeni prestige sayısı
        public event Action<double, bool>        OnClickDamageDealt;  // hasar, isCrit
        public event Action<double>              OnTurretDamageDealt; // hasar

        /// <summary>Mevcut Prestige çarpanı.</summary>
        public double PrestigeMultiplier =>
            _balance.GetPrestigeMultiplier(_state.prestigeCount);

        public EconomyState   State   => _state;
        public GameBalanceData Balance => _balance;

        // =====================================================================
        //  CONSTRUCTOR
        // =====================================================================
        public EconomyController(GameBalanceData balance, EconomyState state)
        {
            _balance = balance ?? throw new ArgumentNullException(nameof(balance));
            _state   = state   ?? throw new ArgumentNullException(nameof(state));
        }

        // =====================================================================
        //  ALTIN İŞLEMLERİ
        // =====================================================================

        /// <summary>Oyuncunun altınına ekleme yapar.</summary>
        public void AddGold(double amount)
        {
            if (amount <= 0) return;
            _state.gold           += amount;
            _state.totalGoldEarned += amount;
            OnGoldChanged?.Invoke(_state.gold);
        }

        /// <summary>Belirli miktarda altını harcamaya çalışır.</summary>
        public bool TrySpendGold(double amount)
        {
            if (amount <= 0 || _state.gold < amount) return false;
            _state.gold -= amount;
            OnGoldChanged?.Invoke(_state.gold);
            return true;
        }

        /// <summary>Yeterli altın var mı?</summary>
        public bool CanAfford(double cost) => _state.gold >= cost;

        // =====================================================================
        //  TIKLAMA SİLAHI
        // =====================================================================

        /// <summary>Tıklama silahı yükseltme maliyeti.</summary>
        public double GetClickUpgradeCost()
            => _balance.GetClickUpgradeCost(_state.clickUpgradeLevel);

        /// <summary>Tıklama silahını yükseltir.</summary>
        public bool TryUpgradeClick()
        {
            double cost = GetClickUpgradeCost();
            if (!TrySpendGold(cost)) return false;

            _state.clickUpgradeLevel++;
            OnUpgradePurchased?.Invoke(UpgradeType.ClickDamage, _state.clickUpgradeLevel);
            return true;
        }

        /// <summary>Manuel tıklama hasarını yuvarlar (kritik dahil).</summary>
        public (double damage, bool isCrit) RollClickDamage()
        {
            var result = _balance.RollClickDamage(_state.clickUpgradeLevel, PrestigeMultiplier);
            _state.totalDamageDealt += result.damage;
            OnClickDamageDealt?.Invoke(result.damage, result.isCrit);
            return result;
        }

        /// <summary>Mevcut tıklama hasarını (kritik olmadan) döndürür.</summary>
        public double GetCurrentClickDamage()
            => _balance.GetClickDamage(_state.clickUpgradeLevel, PrestigeMultiplier);

        // =====================================================================
        //  TARET SİSTEMİ
        // =====================================================================

        /// <summary>Yeni taret satın alma maliyeti.</summary>
        public double GetTurretBuyCost()
            => _balance.GetTurretBuyCost(_state.turretsOwned);

        /// <summary>Taret DPS yükseltme maliyeti.</summary>
        public double GetTurretUpgradeCost()
            => _balance.GetTurretUpgradeCost(_state.turretUpgradeLevel);

        /// <summary>Yeni taret satın alır.</summary>
        public bool TryBuyTurret()
        {
            if (_state.turretsOwned >= _balance.maxTurrets) return false;

            double cost = GetTurretBuyCost();
            if (!TrySpendGold(cost)) return false;

            _state.turretsOwned++;
            OnUpgradePurchased?.Invoke(UpgradeType.TurretBuy, _state.turretsOwned);
            return true;
        }

        /// <summary>Tüm taretlerin DPS'ini yükseltir.</summary>
        public bool TryUpgradeTurretDps()
        {
            double cost = GetTurretUpgradeCost();
            if (!TrySpendGold(cost)) return false;

            _state.turretUpgradeLevel++;
            OnUpgradePurchased?.Invoke(UpgradeType.TurretDps, _state.turretUpgradeLevel);
            return true;
        }

        /// <summary>Tek bir taretin mevcut DPS değeri.</summary>
        public double GetCurrentTurretDps()
            => _balance.GetTurretDps(_state.turretUpgradeLevel, PrestigeMultiplier);

        /// <summary>Tek bir taretin mevcut ateş hızı.</summary>
        public float GetCurrentTurretFireRate()
            => _balance.GetTurretFireRate(_state.turretUpgradeLevel);

        /// <summary>Taret hasar kaydı (istatistik).</summary>
        public void RecordTurretDamage(double damage)
        {
            _state.totalDamageDealt += damage;
            OnTurretDamageDealt?.Invoke(damage);
        }

        // =====================================================================
        //  HEDEF & SEVİYE
        // =====================================================================

        /// <summary>Mevcut hedefin toplam canı.</summary>
        public double GetCurrentTargetHealth()
            => _balance.CalculateTargetHealth(_state.currentTargetLevel);

        /// <summary>Hedef yok edildiğinde çağrılır: ödül verir, seviye atlatır.</summary>
        public void OnTargetDestroyed()
        {
            // Altın ödülü
            double reward = _balance.GetGoldReward(
                _state.currentTargetLevel, PrestigeMultiplier);
            AddGold(reward);

            // İstatistik
            _state.totalTargetsDestroyed++;

            // Seviye atlat
            _state.currentTargetLevel++;
            OnTargetLevelUp?.Invoke(_state.currentTargetLevel);
        }

        // =====================================================================
        //  PRESTIGE
        // =====================================================================

        /// <summary>Prestige yapılabilir mi?</summary>
        public bool CanPrestige()
            => _state.currentTargetLevel >= _balance.prestigeUnlockLevel;

        /// <summary>Prestige uygular: ekonomi sıfırlanır, çarpan artar.</summary>
        public bool TryPrestige()
        {
            if (!CanPrestige()) return false;

            _state.ApplyPrestige();
            OnPrestigeActivated?.Invoke(_state.prestigeCount);
            OnGoldChanged?.Invoke(_state.gold);
            return true;
        }

        // =====================================================================
        //  YARDIMCI / DEBUG
        // =====================================================================

        /// <summary>Toplam tahmini DPS.</summary>
        public double GetEstimatedTotalDps(float clicksPerSec = 5f)
            => _balance.EstimateTotalDps(
                _state.clickUpgradeLevel,
                _state.turretUpgradeLevel,
                _state.turretsOwned,
                PrestigeMultiplier,
                clicksPerSec);

        /// <summary>Mevcut hedefi öldürmek için tahmini süre.</summary>
        public double GetEstimatedTimeToKill(float clicksPerSec = 5f)
            => _balance.EstimateTimeToKill(
                _state.currentTargetLevel,
                _state.clickUpgradeLevel,
                _state.turretUpgradeLevel,
                _state.turretsOwned,
                PrestigeMultiplier,
                clicksPerSec);
    }

    // ─────────────────────────────────────────────────────────────────────────
    //  Yükseltme türleri
    // ─────────────────────────────────────────────────────────────────────────
    public enum UpgradeType
    {
        ClickDamage,
        TurretBuy,
        TurretDps,
        TurretFireRate
    }
}
