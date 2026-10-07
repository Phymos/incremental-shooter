// ─────────────────────────────────────────────────────────────────────────────
// GameBalanceData.cs  –  ScriptableObject: Tüm ekonomi & denge sabitleri
// ─────────────────────────────────────────────────────────────────────────────
// Kullanım  : Assets → Create → IncrementalShooter → Game Balance Data
// Felsefe   : Hiçbir sihirli sayı kodda kalmaz; her şey Inspector'dan ayarlanır.
// ─────────────────────────────────────────────────────────────────────────────

using UnityEngine;
using System;

namespace IncrementalShooter.Data
{
    /// <summary>
    /// Oyunun tüm matematiksel dengesini tek bir asset'te tutar.
    /// Inspector'dan tweaklenir, runtime'da read-only olarak tüketilir.
    /// </summary>
    [CreateAssetMenu(
        fileName  = "GameBalanceData",
        menuName  = "IncrementalShooter/Game Balance Data",
        order     = 0)]
    public class GameBalanceData : ScriptableObject
    {
        // =====================================================================
        //  HEDEF CAN ÖLÇEKLENDİRME
        // =====================================================================
        [Header("── Hedef Can Ölçeklendirme ──")]
        [Tooltip("İlk seviyedeki hedef canı.")]
        [Min(1f)]
        public double baseHealth = 100;

        [Tooltip("Her seviye başına can çarpanı.  health = base * mult^level")]
        [Range(1.01f, 5f)]
        public double healthMultiplier = 1.35;

        [Tooltip("Zırh parçalanma eşik yüzdeleri (0-1). Her eşikte görsel aşama değişir.")]
        public float[] armorPhaseThresholds = { 0.75f, 0.50f, 0.25f };

        // =====================================================================
        //  OYUNCU TIKLAMA SİLAHI
        // =====================================================================
        [Header("── Oyuncu Tıklama Silahı ──")]
        [Tooltip("Manuel tıklamanın temel hasarı (seviye 1).")]
        [Min(1f)]
        public double baseClickDamage = 5;

        [Tooltip("Her yükseltmede tıklama hasarı bu kadar artar (toplanır).")]
        [Min(0.1f)]
        public double clickDamagePerUpgrade = 3;

        [Tooltip("Kritik vuruş şansı (0-1).")]
        [Range(0f, 1f)]
        public float baseCritChance = 0.05f;

        [Tooltip("Kritik vuruş hasar çarpanı.")]
        [Min(1f)]
        public float baseCritMultiplier = 2.5f;

        [Tooltip("Manuel silah ateş bekleme süresi (saniye).")]
        [Min(0.01f)]
        public float clickCooldown = 0.12f;

        // =====================================================================
        //  TARET / OTOMASYON
        // =====================================================================
        [Header("── Taret Sistemi ──")]
        [Tooltip("Bir taretin seviye 1'deki saniye başına hasarı (DPS).")]
        [Min(0.1f)]
        public double baseTurretDps = 2;

        [Tooltip("Her taret yükseltmesinde DPS çarpanı.")]
        [Range(1.01f, 3f)]
        public double turretDpsMultiplier = 1.20;

        [Tooltip("Bir taretin seviye 1'deki ateş hızı (atış/saniye).")]
        [Min(0.1f)]
        public float baseTurretFireRate = 2f;

        [Tooltip("Taret ateş hızı yükseltme başına ek oran.")]
        [Min(0f)]
        public float turretFireRatePerUpgrade = 0.15f;

        [Tooltip("Aynı anda aktif olabilecek maksimum taret sayısı.")]
        [Min(1)]
        public int maxTurrets = 10;

        // =====================================================================
        //  SATIN ALMA MALİYET EĞRİSİ
        // =====================================================================
        [Header("── Satın Alma Ekonomisi ──")]
        [Tooltip("Tıklama silahı yükseltme temel maliyeti.")]
        [Min(1f)]
        public double baseClickUpgradeCost = 15;

        [Tooltip("Tıklama silahı yükseltme maliyet çarpanı.  cost = base * mult^bought")]
        [Range(1.01f, 3f)]
        public double clickUpgradeCostMultiplier = 1.18;

        [Tooltip("Yeni taret satın alma temel maliyeti.")]
        [Min(1f)]
        public double baseTurretBuyCost = 50;

        [Tooltip("Yeni taret maliyet çarpanı.")]
        [Range(1.01f, 5f)]
        public double turretBuyCostMultiplier = 1.55;

        [Tooltip("Taret DPS yükseltme temel maliyeti.")]
        [Min(1f)]
        public double baseTurretUpgradeCost = 30;

        [Tooltip("Taret DPS yükseltme maliyet çarpanı.")]
        [Range(1.01f, 3f)]
        public double turretUpgradeCostMultiplier = 1.22;

        // =====================================================================
        //  PARA KAZANIMI
        // =====================================================================
        [Header("── Para Kazanımı ──")]
        [Tooltip("Seviye 1'deki hedefin öldürülmesiyle kazanılan altın.")]
        [Min(1f)]
        public double baseGoldReward = 25;

        [Tooltip("Her seviye başına ödül çarpanı.  reward = base * mult^level")]
        [Range(1.01f, 5f)]
        public double goldRewardMultiplier = 1.30;

        [Tooltip("Vuruş başına (tıklama & taret) küçük altın parçacığı.")]
        [Min(0f)]
        public double goldPerHit = 1;

        // =====================================================================
        //  PRESTIGE / REBIRTH
        // =====================================================================
        [Header("── Prestige Sistemi ──")]
        [Tooltip("Prestige yapabilmek için gereken minimum seviye.")]
        [Min(1)]
        public int prestigeUnlockLevel = 10;

        [Tooltip("Her Prestige'de kazanılan çarpan artışı.")]
        [Min(1f)]
        public double basePrestigeMultiplier = 1.5;

        [Tooltip("Prestige çarpan büyüme oranı (diminishing returns).")]
        [Range(0.1f, 1f)]
        public float prestigeGrowthRate = 0.5f;

        // =====================================================================
        //  FORMÜL METOTLARİ  –  Tüm hesaplamalar burada merkezlenir.
        // =====================================================================

        #region ── Formüller ──

        /// <summary>
        /// Belirli bir seviyedeki hedefin toplam canını hesaplar.
        /// <c>health = baseHealth × healthMultiplier ^ level</c>
        /// </summary>
        public double CalculateTargetHealth(int level)
        {
            return baseHealth * Math.Pow(healthMultiplier, level);
        }

        /// <summary>
        /// Üstel maliyet eğrisi.
        /// <c>cost = baseCost × costMult ^ upgradesBought</c>
        /// </summary>
        public double CalculateCost(double baseCost, double costMult, int upgradesBought)
        {
            return baseCost * Math.Pow(costMult, upgradesBought);
        }

        /// <summary>Tıklama silahı yükseltme maliyeti.</summary>
        public double GetClickUpgradeCost(int upgradesBought)
        {
            return CalculateCost(baseClickUpgradeCost, clickUpgradeCostMultiplier, upgradesBought);
        }

        /// <summary>Yeni taret satın alma maliyeti.</summary>
        public double GetTurretBuyCost(int turretsBought)
        {
            return CalculateCost(baseTurretBuyCost, turretBuyCostMultiplier, turretsBought);
        }

        /// <summary>Taret DPS yükseltme maliyeti.</summary>
        public double GetTurretUpgradeCost(int upgradesBought)
        {
            return CalculateCost(baseTurretUpgradeCost, turretUpgradeCostMultiplier, upgradesBought);
        }

        /// <summary>
        /// Oyuncunun mevcut tıklama hasarını hesaplar (lineer artış).
        /// <c>damage = baseClickDamage + (clickDamagePerUpgrade × upgradeLevel)</c>
        /// </summary>
        public double GetClickDamage(int upgradeLevel, double prestigeMultiplier = 1.0)
        {
            return (baseClickDamage + clickDamagePerUpgrade * upgradeLevel) * prestigeMultiplier;
        }

        /// <summary>
        /// Tek bir taretin mevcut DPS değerini hesaplar (üstel).
        /// <c>dps = baseTurretDps × turretDpsMultiplier ^ upgradeLevel</c>
        /// </summary>
        public double GetTurretDps(int upgradeLevel, double prestigeMultiplier = 1.0)
        {
            return baseTurretDps * Math.Pow(turretDpsMultiplier, upgradeLevel) * prestigeMultiplier;
        }

        /// <summary>
        /// Tek bir taretin mevcut ateş hızını hesaplar (lineer).
        /// </summary>
        public float GetTurretFireRate(int upgradeLevel)
        {
            return baseTurretFireRate + turretFireRatePerUpgrade * upgradeLevel;
        }

        /// <summary>
        /// Belirli bir seviyedeki hedefi öldürmenin altın ödülü.
        /// <c>reward = baseGoldReward × goldRewardMultiplier ^ level</c>
        /// </summary>
        public double GetGoldReward(int level, double prestigeMultiplier = 1.0)
        {
            return baseGoldReward * Math.Pow(goldRewardMultiplier, level) * prestigeMultiplier;
        }

        /// <summary>
        /// Prestige çarpanını hesaplar (diminishing-returns eğrisi).
        /// <c>mult = basePrestigeMult + (prestCount × growthRate) / (1 + prestCount × growthRate × 0.5)</c>
        /// </summary>
        public double GetPrestigeMultiplier(int prestigeCount)
        {
            if (prestigeCount <= 0) return 1.0;

            double growth = prestigeCount * prestigeGrowthRate;
            return basePrestigeMultiplier + growth / (1.0 + growth * 0.5);
        }

        /// <summary>
        /// Belirli bir tıklama hasarının kritik vuruş olup olmadığını ve
        /// nihai hasarı döndürür.
        /// </summary>
        public (double damage, bool isCrit) RollClickDamage(
            int upgradeLevel,
            double prestigeMultiplier = 1.0)
        {
            double raw  = GetClickDamage(upgradeLevel, prestigeMultiplier);
            bool   crit = UnityEngine.Random.value < baseCritChance;
            double dmg  = crit ? raw * baseCritMultiplier : raw;
            return (dmg, crit);
        }

        #endregion

        // =====================================================================
        //  YARDIMCI: TOPLAM DPS TAHMİNİ  (UI & debug için)
        // =====================================================================

        /// <summary>
        /// Oyuncunun tahmini toplam DPS'ini hesaplar (tıklama + tüm taretler).
        /// Ekstra parametre olarak tahmini tıklama hızı (CPS) alır.
        /// </summary>
        public double EstimateTotalDps(
            int    clickUpgradeLevel,
            int    turretUpgradeLevel,
            int    activeTurrets,
            double prestigeMultiplier  = 1.0,
            float  estimatedClicksPerSec = 5f)
        {
            double clickDps  = GetClickDamage(clickUpgradeLevel, prestigeMultiplier)
                             * estimatedClicksPerSec;
            double turretDps = GetTurretDps(turretUpgradeLevel, prestigeMultiplier)
                             * activeTurrets;
            return clickDps + turretDps;
        }

        /// <summary>
        /// Mevcut DPS'le hedefi öldürmek için gereken tahmini süre (saniye).
        /// </summary>
        public double EstimateTimeToKill(
            int    targetLevel,
            int    clickUpgradeLevel,
            int    turretUpgradeLevel,
            int    activeTurrets,
            double prestigeMultiplier    = 1.0,
            float  estimatedClicksPerSec = 5f)
        {
            double hp  = CalculateTargetHealth(targetLevel);
            double dps = EstimateTotalDps(
                clickUpgradeLevel, turretUpgradeLevel,
                activeTurrets, prestigeMultiplier, estimatedClicksPerSec);
            return dps > 0 ? hp / dps : double.PositiveInfinity;
        }
    }
}
