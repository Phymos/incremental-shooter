// ─────────────────────────────────────────────────────────────────────────────
// InGameHUD.cs  –  Kullanıcı Arayüzü (HUD & Yükseltme Kontrolleri)
// ─────────────────────────────────────────────────────────────────────────────
// Altın, can barı, seviye, DPS ve yükseltme butonlarını yönetir.
// Update polling yerine olay tabanlı (Event-driven) çalışarak sıfır gecikme sağlar.
// ─────────────────────────────────────────────────────────────────────────────

using UnityEngine;
using UnityEngine.UI;
using TMPro;
using IncrementalShooter.Core;
using IncrementalShooter.Combat;
using IncrementalShooter.Utility;

namespace IncrementalShooter.UI
{
    public class InGameHUD : MonoBehaviour
    {
        [Header("── İstatistik & Durum Metinleri ──")]
        [SerializeField] private TMP_Text _goldText;
        [SerializeField] private TMP_Text _levelText;
        [SerializeField] private TMP_Text _healthText;
        [SerializeField] private Slider _healthSlider;
        [SerializeField] private TMP_Text _dpsText;
        [SerializeField] private TMP_Text _clickDamageText;
        [SerializeField] private TMP_Text _prestigeText;

        [Header("── Yükseltme Butonları & Etiketleri ──")]
        [SerializeField] private Button _clickUpgradeBtn;
        [SerializeField] private TMP_Text _clickUpgradeText;

        [SerializeField] private Button _buyTurretBtn;
        [SerializeField] private TMP_Text _buyTurretText;

        [SerializeField] private Button _turretDpsBtn;
        [SerializeField] private TMP_Text _turretDpsText;

        [SerializeField] private Button _prestigeBtn;
        [SerializeField] private TMP_Text _prestigeBtnText;

        [Header("── Bildirim / İpucu ──")]
        [SerializeField] private TMP_Text _notificationText;

        private float _pollTimer;
        private Coroutine _notifCoroutine;

        public static void ShowNotification(string message)
        {
            var hud = FindFirstObjectByType<InGameHUD>();
            if (hud != null) hud.DisplayNotification(message);
        }

        public void DisplayNotification(string message)
        {
            if (_notificationText == null) return;
            _notificationText.text = message;
            _notificationText.gameObject.SetActive(true);

            if (_notifCoroutine != null) StopCoroutine(_notifCoroutine);
            _notifCoroutine = StartCoroutine(HideNotificationRoutine(2.5f));
        }

        private System.Collections.IEnumerator HideNotificationRoutine(float delay)
        {
            yield return new WaitForSeconds(delay);
            if (_notificationText != null) _notificationText.gameObject.SetActive(false);
            _notifCoroutine = null;
        }

        private void Start()
        {
            RegisterButtonCallbacks();
            HookEvents();
            RefreshAll();
        }

        private void Update()
        {
            _pollTimer += Time.deltaTime;
            if (_pollTimer >= 0.15f)
            {
                _pollTimer = 0f;
                RefreshAll();
            }
        }

        private void RegisterButtonCallbacks()
        {
            if (_clickUpgradeBtn != null)
                _clickUpgradeBtn.onClick.AddListener(OnClickUpgradeClicked);

            if (_buyTurretBtn != null)
                _buyTurretBtn.onClick.AddListener(OnBuyTurretClicked);

            if (_turretDpsBtn != null)
                _turretDpsBtn.onClick.AddListener(OnTurretDpsClicked);

            if (_prestigeBtn != null)
                _prestigeBtn.onClick.AddListener(OnPrestigeClicked);
        }

        private void HookEvents()
        {
            if (GameManager.Instance != null && GameManager.Instance.Economy != null)
            {
                GameManager.Instance.Economy.OnGoldChanged += _ => RefreshUI();
                GameManager.Instance.Economy.OnTargetLevelUp += _ => RefreshUI();
                GameManager.Instance.Economy.OnUpgradePurchased += (_, __) => RefreshUI();
                GameManager.Instance.Economy.OnPrestigeActivated += _ => RefreshUI();
            }

            var target = FindFirstObjectByType<TargetCore>();
            if (target != null)
            {
                target.OnHealthChanged += HandleHealthChanged;
            }
        }

        private void HandleHealthChanged(double current, double max, float ratio)
        {
            if (_healthSlider != null)
            {
                _healthSlider.value = ratio;
            }

            if (_healthText != null)
            {
                _healthText.text = $"{NumberFormatter.Format(current)} / {NumberFormatter.Format(max)}";
            }
        }

        public void RefreshAll()
        {
            var target = GameManager.Instance != null ? GameManager.Instance.CurrentTarget : FindFirstObjectByType<TargetCore>();
            if (target != null)
            {
                HandleHealthChanged(target.CurrentHealth, target.MaxHealth, target.HealthRatio);
            }

            RefreshUI();
        }

        private void RefreshUI()
        {
            if (GameManager.Instance == null || GameManager.Instance.Economy == null) return;

            var econ = GameManager.Instance.Economy;
            var state = GameManager.Instance.EconomyState;
            var upgradeMgr = UpgradeManager.Instance;

            // 1. Altın & Seviye
            if (_goldText != null)
                _goldText.text = $"GOLD: {NumberFormatter.Format(state.gold)}";

            if (_levelText != null)
                _levelText.text = $"SEVİYE {state.currentTargetLevel + 1}";

            // 2. DPS ve Tıklama Gücü
            if (_dpsText != null)
                _dpsText.text = $"Toplam DPS: {NumberFormatter.FormatDps(econ.GetEstimatedTotalDps())}";

            if (_clickDamageText != null)
                _clickDamageText.text = $"Tıklama: {NumberFormatter.Format(econ.GetCurrentClickDamage())} Hasar";

            // 3. Prestige Çarpanı
            if (_prestigeText != null)
                _prestigeText.text = $"Prestige #{state.prestigeCount} (x{econ.PrestigeMultiplier:F2})";

            // 4. Yükseltme Butonları
            if (upgradeMgr != null)
            {
                // Tıklama Gücü
                double clickCost = upgradeMgr.GetClickUpgradeCost();
                bool canAffordClick = upgradeMgr.CanAffordClickUpgrade();
                if (_clickUpgradeBtn != null) _clickUpgradeBtn.interactable = canAffordClick;
                if (_clickUpgradeText != null)
                    _clickUpgradeText.text = $"Silahı Güçlendir (Lv.{state.clickUpgradeLevel + 1})\nMaliyet: {NumberFormatter.FormatCost(clickCost)}";

                // Yeni Taret Al
                double turretCost = upgradeMgr.GetTurretBuyCost();
                bool canAffordTurret = upgradeMgr.CanAffordTurretBuy();
                bool maxTurrets = state.turretsOwned >= GameManager.Instance.Balance.maxTurrets;
                if (_buyTurretBtn != null) _buyTurretBtn.interactable = canAffordTurret && !maxTurrets;
                if (_buyTurretText != null)
                    _buyTurretText.text = maxTurrets
                        ? "Maksimum Taret!"
                        : $"Taret Satın Al ({state.turretsOwned}/{GameManager.Instance.Balance.maxTurrets})\nMaliyet: {NumberFormatter.FormatCost(turretCost)}";

                // Taret Hasarını Artır
                double tDpsCost = upgradeMgr.GetTurretUpgradeCost();
                bool canAffordTDps = upgradeMgr.CanAffordTurretUpgrade();
                if (_turretDpsBtn != null) _turretDpsBtn.interactable = canAffordTDps;
                if (_turretDpsText != null)
                    _turretDpsText.text = $"Taretleri Yükselt (Lv.{state.turretUpgradeLevel + 1})\nMaliyet: {NumberFormatter.FormatCost(tDpsCost)}";

                // Prestige Butonu
                bool canPrestige = upgradeMgr.CanPrestige();
                if (_prestigeBtn != null) _prestigeBtn.interactable = canPrestige;
                if (_prestigeBtnText != null)
                {
                    _prestigeBtnText.text = canPrestige
                        ? $"PRESTIGE YAP!\n(Çarpan: {PrestigeManager.Instance?.GetNextMultiplierFormatted() ?? "x1.50"})"
                        : $"Prestige (Kilit: Seviye {GameManager.Instance.Balance.prestigeUnlockLevel})";
                }
            }
        }

        private void OnClickUpgradeClicked()
        {
            UpgradeManager.Instance?.BuyClickUpgrade();
            RefreshUI();
        }

        private void OnBuyTurretClicked()
        {
            if (ShopTerminal.Instance != null && ShopTerminal.Instance.IsOpen)
            {
                ShopTerminal.Instance.CloseShop();
            }

            if (Combat.TurretPlacementSystem.Instance != null)
            {
                Combat.TurretPlacementSystem.Instance.StartPlacement();
            }
        }

        private void OnTurretDpsClicked()
        {
            UpgradeManager.Instance?.UpgradeTurretDps();
            RefreshUI();
        }

        private void OnPrestigeClicked()
        {
            UpgradeManager.Instance?.ExecutePrestige();
            RefreshAll();
        }
    }
}
