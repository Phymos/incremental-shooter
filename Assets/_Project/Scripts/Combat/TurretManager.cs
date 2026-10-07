// ─────────────────────────────────────────────────────────────────────────────
// TurretManager.cs  –  Sahnedeki Taretlerin Orkestrasyonu & Slot Yönetimi
// ─────────────────────────────────────────────────────────────────────────────
// Diorama sahnesinde önceden belirlenmiş slotlara veya prefab bazlı olarak
// taretlerin açılmasını sağlar. Ekonomi sistemiyle senkronize çalışır.
// ─────────────────────────────────────────────────────────────────────────────

using System.Collections.Generic;
using UnityEngine;
using IncrementalShooter.Core;

namespace IncrementalShooter.Combat
{
    public class TurretManager : MonoBehaviour
    {
        [Header("── Slot Yapılandırması ──")]
        [Tooltip("Sahnedeki taret slotları / soketleri (sırayla aktive edilir).")]
        [SerializeField] private List<TurretController> _turretSlots = new List<TurretController>();

        [Tooltip("Eğer slotlar önceden konulmadıysa dinamik üretilecek taret prefab'ı (opsiyonel).")]
        [SerializeField] private TurretController _turretPrefab;

        [Tooltip("Prefab spawn edilecekse merkez monolit etrafındaki yarıçap.")]
        [SerializeField] private float _spawnRingRadius = 4.5f;

        private void Start()
        {
            if (GameManager.Instance != null && GameManager.Instance.Economy != null)
            {
                GameManager.Instance.Economy.OnUpgradePurchased += HandleUpgradePurchased;
                RefreshActiveTurrets();
            }
        }

        private void OnDestroy()
        {
            if (GameManager.Instance != null && GameManager.Instance.Economy != null)
            {
                GameManager.Instance.Economy.OnUpgradePurchased -= HandleUpgradePurchased;
            }
        }

        private void HandleUpgradePurchased(UpgradeType type, int newLevel)
        {
            if (type == UpgradeType.TurretBuy)
            {
                RefreshActiveTurrets();
            }
        }

        /// <summary>
        /// EconomyState'teki turretsOwned sayısına göre sahnedeki taretleri senkronize eder.
        /// </summary>
        public void RefreshActiveTurrets()
        {
            if (GameManager.Instance == null || GameManager.Instance.Economy == null) return;

            int owned = GameManager.Instance.EconomyState.turretsOwned;

            for (int i = 0; i < _turretSlots.Count; i++)
            {
                if (_turretSlots[i] != null)
                {
                    bool shouldBeActive = i < owned;
                    if (_turretSlots[i].gameObject.activeSelf != shouldBeActive)
                    {
                        _turretSlots[i].gameObject.SetActive(shouldBeActive);
                    }
                }
            }
        }

        /// <summary>
        /// Editörde sahneye dairesel slotlar eklemek için yardımcı metot.
        /// </summary>
        [ContextMenu("Slotları Otomatik Topla")]
        private void CollectChildSlots()
        {
            _turretSlots.Clear();
            GetComponentsInChildren(true, _turretSlots);
            UnityEngine.Debug.Log($"[TurretManager] {_turretSlots.Count} adet taret slotu bulundu.");
        }
    }
}
