// ─────────────────────────────────────────────────────────────────────────────
// UpgradeManager.cs  –  Ekonomi ve UI/Oynanış Köprüsü
// ─────────────────────────────────────────────────────────────────────────────
// Manuel silah ve taretlerin satın alınmasını, seviye atlatılmasını ve
// maliyet kontrollerini yönetir. UI butonları ve paneller doğrudan buraya bağlanır.
// ─────────────────────────────────────────────────────────────────────────────

using System;
using UnityEngine;
using IncrementalShooter.Data;
using IncrementalShooter.Utility;

namespace IncrementalShooter.Core
{
    public class UpgradeManager : MonoBehaviour
    {
        public static UpgradeManager Instance { get; private set; }

        // ── Olaylar: UI panellerinin anlık güncellenmesi için ──
        public event Action OnUpgradesRefreshed;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
        }

        private void Start()
        {
            if (GameManager.Instance != null && GameManager.Instance.Economy != null)
            {
                GameManager.Instance.Economy.OnGoldChanged += HandleGoldChanged;
                GameManager.Instance.Economy.OnUpgradePurchased += HandleUpgradePurchased;
                GameManager.Instance.Economy.OnTargetLevelUp += HandleTargetLevelUp;
            }
        }

        private void OnDestroy()
        {
            if (GameManager.Instance != null && GameManager.Instance.Economy != null)
            {
                GameManager.Instance.Economy.OnGoldChanged -= HandleGoldChanged;
                GameManager.Instance.Economy.OnUpgradePurchased -= HandleUpgradePurchased;
                GameManager.Instance.Economy.OnTargetLevelUp -= HandleTargetLevelUp;
            }
        }

        private void HandleGoldChanged(double newGold) => OnUpgradesRefreshed?.Invoke();
        private void HandleUpgradePurchased(UpgradeType type, int lvl) => OnUpgradesRefreshed?.Invoke();
        private void HandleTargetLevelUp(int newLevel) => OnUpgradesRefreshed?.Invoke();

        // =====================================================================
        //  SATIN ALMA / YÜKSELTME FONKSİYONLARI (UI Butonlarına bağlanabilir)
        // =====================================================================

        /// <summary>
        /// Manuel tıklama silahının hasarını yükseltir.
        /// </summary>
        public bool BuyClickUpgrade()
        {
            if (GameManager.Instance == null || GameManager.Instance.Economy == null) return false;
            return GameManager.Instance.Economy.TryUpgradeClick();
        }

        /// <summary>
        /// Yeni bir taret satın alır ve sahnedeki bir sonraki slotu açar.
        /// </summary>
        public bool BuyTurret()
        {
            if (GameManager.Instance == null || GameManager.Instance.Economy == null) return false;
            return GameManager.Instance.Economy.TryBuyTurret();
        }

        /// <summary>
        /// Tüm taretlerin DPS seviyesini yükseltir.
        /// </summary>
        public bool UpgradeTurretDps()
        {
            if (GameManager.Instance == null || GameManager.Instance.Economy == null) return false;
            return GameManager.Instance.Economy.TryUpgradeTurretDps();
        }

        /// <summary>
        /// Şartlar sağlanıyorsa Prestige / Rebirth yapar.
        /// </summary>
        public bool ExecutePrestige()
        {
            if (PrestigeManager.Instance != null)
            {
                return PrestigeManager.Instance.ExecutePrestige();
            }

            if (GameManager.Instance == null || GameManager.Instance.Economy == null) return false;
            return GameManager.Instance.Economy.TryPrestige();
        }

        // =====================================================================
        //  IGTAP / KLON & HAREKET GELİŞTİRMELERİ
        // =====================================================================

        public bool BuyClone()
        {
            if (GameManager.Instance == null || GameManager.Instance.Economy == null) return false;
            return GameManager.Instance.Economy.TryBuyClone();
        }

        public bool UpgradePlayerSpeed()
        {
            if (GameManager.Instance == null || GameManager.Instance.Economy == null) return false;
            return GameManager.Instance.Economy.TryUpgradeSpeed();
        }

        public bool UnlockDoubleJump()
        {
            if (GameManager.Instance == null || GameManager.Instance.Economy == null) return false;
            return GameManager.Instance.Economy.TryUnlockDoubleJump();
        }

        public bool UpgradeCloneYield()
        {
            if (GameManager.Instance == null || GameManager.Instance.Economy == null) return false;
            return GameManager.Instance.Economy.TryUpgradeCloneYield();
        }

        // =====================================================================
        //  MALİYET & DURUM SORGULARI (UI Text / Buton Interactivity için)
        // =====================================================================

        public double GetClickUpgradeCost()
            => GameManager.Instance?.Economy?.GetClickUpgradeCost() ?? 0;

        public string GetClickUpgradeCostFormatted()
            => NumberFormatter.FormatCost(GetClickUpgradeCost());

        public bool CanAffordClickUpgrade()
            => GameManager.Instance?.Economy?.CanAfford(GetClickUpgradeCost()) ?? false;

        public double GetCloneBuyCost()
            => GameManager.Instance?.Economy?.GetCloneBuyCost() ?? 0;

        public string GetCloneBuyCostFormatted()
            => NumberFormatter.FormatCost(GetCloneBuyCost());

        public bool CanAffordCloneBuy()
            => GameManager.Instance?.Economy?.CanAfford(GetCloneBuyCost()) ?? false;

        public double GetSpeedUpgradeCost()
            => GameManager.Instance?.Economy?.GetSpeedUpgradeCost() ?? 0;

        public string GetSpeedUpgradeCostFormatted()
            => NumberFormatter.FormatCost(GetSpeedUpgradeCost());

        public bool CanAffordSpeedUpgrade()
            => GameManager.Instance?.Economy?.CanAfford(GetSpeedUpgradeCost()) ?? false;

        public double GetDoubleJumpCost()
            => GameManager.Instance?.Economy?.GetDoubleJumpCost() ?? 0;

        public string GetDoubleJumpCostFormatted()
            => NumberFormatter.FormatCost(GetDoubleJumpCost());

        public bool CanAffordDoubleJump()
            => !(GameManager.Instance?.EconomyState?.doubleJumpUnlocked ?? true) &&
               (GameManager.Instance?.Economy?.CanAfford(GetDoubleJumpCost()) ?? false);

        public double GetCloneYieldCost()
            => GameManager.Instance?.Economy?.GetCloneYieldCost() ?? 0;

        public string GetCloneYieldCostFormatted()
            => NumberFormatter.FormatCost(GetCloneYieldCost());

        public bool CanAffordCloneYield()
            => GameManager.Instance?.Economy?.CanAfford(GetCloneYieldCost()) ?? false;

        public double GetTurretBuyCost()
            => GameManager.Instance?.Economy?.GetTurretBuyCost() ?? 0;

        public string GetTurretBuyCostFormatted()
            => NumberFormatter.FormatCost(GetTurretBuyCost());

        public bool CanAffordTurretBuy()
        {
            if (GameManager.Instance == null || GameManager.Instance.Economy == null) return false;
            bool maxReached = GameManager.Instance.EconomyState.turretsOwned >= GameManager.Instance.Balance.maxTurrets;
            if (maxReached) return false;

            return GameManager.Instance.Economy.CanAfford(GetTurretBuyCost());
        }

        public double GetTurretUpgradeCost()
            => GameManager.Instance?.Economy?.GetTurretUpgradeCost() ?? 0;

        public string GetTurretUpgradeCostFormatted()
            => NumberFormatter.FormatCost(GetTurretUpgradeCost());

        public bool CanAffordTurretUpgrade()
            => GameManager.Instance?.Economy?.CanAfford(GetTurretUpgradeCost()) ?? false;

        public bool CanPrestige()
            => GameManager.Instance?.Economy?.CanPrestige() ?? false;

        public int CurrentTargetLevel
            => GameManager.Instance?.EconomyState?.currentTargetLevel ?? 0;

        public int TurretsOwned
            => GameManager.Instance?.EconomyState?.turretsOwned ?? 0;

        public int ClickUpgradeLevel
            => GameManager.Instance?.EconomyState?.clickUpgradeLevel ?? 0;

        public int TurretUpgradeLevel
            => GameManager.Instance?.EconomyState?.turretUpgradeLevel ?? 0;

        public int CloneCount
            => GameManager.Instance?.EconomyState?.cloneCount ?? 1;

        public float BestClearTime
            => GameManager.Instance?.EconomyState?.bestClearTime ?? 0f;

        public bool IsDoubleJumpUnlocked
            => GameManager.Instance?.EconomyState?.doubleJumpUnlocked ?? false;

        public int SpeedUpgradeLevel
            => GameManager.Instance?.EconomyState?.speedUpgradeLevel ?? 0;

        public int CloneYieldLevel
            => GameManager.Instance?.EconomyState?.cloneYieldLevel ?? 0;

        public double PassiveIncomePerSec
            => GameManager.Instance?.Economy?.GetPassiveIncomePerSecond() ?? 0.0;
    }
}
