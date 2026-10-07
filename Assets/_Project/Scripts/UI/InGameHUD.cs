// ─────────────────────────────────────────────────────────────────────────────
// InGameHUD.cs  –  Kullanıcı Arayüzü (HUD & Speedrun / Klon Kontrolleri)
// ─────────────────────────────────────────────────────────────────────────────
// Altın, en iyi rekor, aktif klonlar, anlık koşu süresi ve geliştirme dükkanını yönetir.
// New Input System ile tam uyumludur.
// ─────────────────────────────────────────────────────────────────────────────

using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using IncrementalShooter.Core;
using IncrementalShooter.Speedrun;
using IncrementalShooter.Utility;

namespace IncrementalShooter.UI
{
    public class InGameHUD : MonoBehaviour
    {
        [Header("── İstatistik & Durum Metinleri ──")]
        [SerializeField] private TMP_Text _goldText;
        [SerializeField] private TMP_Text _bestTimeText;
        [SerializeField] private TMP_Text _clonesInfoText;
        [SerializeField] private TMP_Text _dpsText;
        [SerializeField] private TMP_Text _clickDamageText;
        [SerializeField] private TMP_Text _prestigeText;

        [Header("── Can Barı (Monolit Hedef Varsa) ──")]
        [SerializeField] private TMP_Text _healthText;
        [SerializeField] private Slider _healthSlider;

        [Header("── Anlık Koşu / Speedrun Göstergeleri ──")]
        [SerializeField] private GameObject _speedrunLivePanel;
        [SerializeField] private TMP_Text _liveTimerText;
        [SerializeField] private TMP_Text _remainingTargetsText;
        [SerializeField] private TMP_Text _speedrunPromptText;

        [Header("── Yükseltme Butonları & Etiketleri ──")]
        [SerializeField] private Button _clickUpgradeBtn;
        [SerializeField] private TMP_Text _clickUpgradeText;

        [SerializeField] private Button _buyCloneBtn;
        [SerializeField] private TMP_Text _buyCloneText;

        [SerializeField] private Button _upgradeSpeedBtn;
        [SerializeField] private TMP_Text _upgradeSpeedText;

        [SerializeField] private Button _doubleJumpBtn;
        [SerializeField] private TMP_Text _doubleJumpText;

        [SerializeField] private Button _cloneYieldBtn;
        [SerializeField] private TMP_Text _cloneYieldText;

        [SerializeField] private Button _prestigeBtn;
        [SerializeField] private TMP_Text _prestigeBtnText;

        [Header("── Bildirim / Toast ──")]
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
            _notifCoroutine = StartCoroutine(HideNotificationRoutine(3.0f));
        }

        private IEnumerator HideNotificationRoutine(float delay)
        {
            yield return new WaitForSeconds(delay);
            if (_notificationText != null) _notificationText.gameObject.SetActive(false);
            _notifCoroutine = null;
        }

        private void Start()
        {
            RegisterButtonCallbacks();
            HookEvents();
            HookSpeedrunRoom();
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
            if (_clickUpgradeBtn != null) _clickUpgradeBtn.onClick.AddListener(OnClickUpgradeClicked);
            if (_buyCloneBtn != null) _buyCloneBtn.onClick.AddListener(OnBuyCloneClicked);
            if (_upgradeSpeedBtn != null) _upgradeSpeedBtn.onClick.AddListener(OnUpgradeSpeedClicked);
            if (_doubleJumpBtn != null) _doubleJumpBtn.onClick.AddListener(OnDoubleJumpClicked);
            if (_cloneYieldBtn != null) _cloneYieldBtn.onClick.AddListener(OnCloneYieldClicked);
            if (_prestigeBtn != null) _prestigeBtn.onClick.AddListener(OnPrestigeClicked);
        }

        private void HookEvents()
        {
            if (GameManager.Instance != null && GameManager.Instance.Economy != null)
            {
                GameManager.Instance.Economy.OnGoldChanged += _ => RefreshUI();
                GameManager.Instance.Economy.OnUpgradePurchased += (_, __) => RefreshUI();
                GameManager.Instance.Economy.OnBestTimeUpdated += _ => RefreshUI();
                GameManager.Instance.Economy.OnPrestigeActivated += _ => RefreshUI();
            }
        }

        private void HookSpeedrunRoom()
        {
            var room = SpeedrunRoomController.Instance ?? FindFirstObjectByType<SpeedrunRoomController>();
            if (room != null)
            {
                room.OnRoomStateChanged += HandleRoomStateChanged;
                room.OnRunTimerUpdated += HandleRunTimerUpdated;
                room.OnTargetsCountUpdated += HandleTargetsCountUpdated;
            }
        }

        private void HandleRoomStateChanged(RoomState state)
        {
            if (_speedrunLivePanel != null)
            {
                _speedrunLivePanel.SetActive(state == RoomState.Running);
            }

            if (_speedrunPromptText != null)
            {
                _speedrunPromptText.gameObject.SetActive(state == RoomState.Idle);
            }
        }

        private void HandleRunTimerUpdated(float time)
        {
            if (_liveTimerText != null)
            {
                _liveTimerText.text = $"{time:F2}s";
            }
        }

        private void HandleTargetsCountUpdated(int remaining, int total)
        {
            if (_remainingTargetsText != null)
            {
                _remainingTargetsText.text = $"HEDEFLER: {total - remaining} / {total}";
            }
        }

        public void RefreshAll()
        {
            RefreshUI();
        }

        private void RefreshUI()
        {
            if (GameManager.Instance == null || GameManager.Instance.Economy == null) return;

            var econ = GameManager.Instance.Economy;
            var state = GameManager.Instance.EconomyState;
            var upgradeMgr = UpgradeManager.Instance;

            // 1. Üst Bar: Altın, Rekor, Klonlar
            if (_goldText != null)
                _goldText.text = $"GOLD: {NumberFormatter.Format(state.gold)}";

            if (_bestTimeText != null)
                _bestTimeText.text = state.bestClearTime > 0.05f
                    ? $"REKOR: {state.bestClearTime:F2}s"
                    : "REKOR: Henuz Yok (Parkuru Kos!)";

            if (_clonesInfoText != null)
            {
                double passivePerSec = econ.GetPassiveIncomePerSecond();
                _clonesInfoText.text = state.bestClearTime > 0.05f
                    ? $"KLONLAR: {state.cloneCount} (+{NumberFormatter.FormatDps(passivePerSec)}/s)"
                    : $"KLONLAR: {state.cloneCount} (Rekor Kirilmadi)";
            }

            // 2. Tıklama Hasarı ve Prestige
            if (_clickDamageText != null)
                _clickDamageText.text = $"Silah Hasari: {NumberFormatter.Format(econ.GetCurrentClickDamage())}";

            if (_prestigeText != null)
                _prestigeText.text = $"Prestige #{state.prestigeCount} (x{econ.PrestigeMultiplier:F2})";

            // 3. Yükseltme Butonları
            if (upgradeMgr != null)
            {
                // Silah Hasarı
                double clickCost = upgradeMgr.GetClickUpgradeCost();
                bool canAffordClick = upgradeMgr.CanAffordClickUpgrade();
                if (_clickUpgradeBtn != null) _clickUpgradeBtn.interactable = canAffordClick;
                if (_clickUpgradeText != null)
                    _clickUpgradeText.text = $"Silahi Guclendir (Lv.{state.clickUpgradeLevel + 1})\nMaliyet: {NumberFormatter.FormatCost(clickCost)}";

                // Yeni Klon Satın Al (+1 Hologram Koşucu)
                double cloneCost = upgradeMgr.GetCloneBuyCost();
                bool canAffordClone = upgradeMgr.CanAffordCloneBuy();
                bool maxClones = state.cloneCount >= 20;
                if (_buyCloneBtn != null) _buyCloneBtn.interactable = canAffordClone && !maxClones;
                if (_buyCloneText != null)
                    _buyCloneText.text = maxClones
                        ? "Maksimum Klon!"
                        : $"Yeni Klon Al ({state.cloneCount}/20)\nMaliyet: {NumberFormatter.FormatCost(cloneCost)}";

                // Koşu Hızı Yükseltmesi
                double speedCost = upgradeMgr.GetSpeedUpgradeCost();
                bool canAffordSpeed = upgradeMgr.CanAffordSpeedUpgrade();
                if (_upgradeSpeedBtn != null) _upgradeSpeedBtn.interactable = canAffordSpeed;
                if (_upgradeSpeedText != null)
                    _upgradeSpeedText.text = $"Kosu Hizini Artir (Lv.{state.speedUpgradeLevel + 1})\nMaliyet: {NumberFormatter.FormatCost(speedCost)}";

                // Çift Zıplama Kilidi
                bool isDJUnlocked = upgradeMgr.IsDoubleJumpUnlocked;
                double djCost = upgradeMgr.GetDoubleJumpCost();
                bool canAffordDJ = upgradeMgr.CanAffordDoubleJump();
                if (_doubleJumpBtn != null) _doubleJumpBtn.interactable = !isDJUnlocked && canAffordDJ;
                if (_doubleJumpText != null)
                    _doubleJumpText.text = isDJUnlocked
                        ? "CIFT ZIPLAMA AKTIF!"
                        : $"Cift Ziplama Ac\nMaliyet: {NumberFormatter.FormatCost(djCost)}";

                // Klon Verimi (+%25 Altın / Tur)
                double yieldCost = upgradeMgr.GetCloneYieldCost();
                bool canAffordYield = upgradeMgr.CanAffordCloneYield();
                if (_cloneYieldBtn != null) _cloneYieldBtn.interactable = canAffordYield;
                if (_cloneYieldText != null)
                    _cloneYieldText.text = $"Klon Verimini Artir (+%25 Altin)\nMaliyet: {NumberFormatter.FormatCost(yieldCost)}";

                // Prestige Butonu
                bool canPrestige = upgradeMgr.CanPrestige();
                if (_prestigeBtn != null) _prestigeBtn.interactable = canPrestige;
                if (_prestigeBtnText != null)
                {
                    _prestigeBtnText.text = canPrestige
                        ? $"PRESTIGE YAP!\n(Carpan: {PrestigeManager.Instance?.GetNextMultiplierFormatted() ?? "x1.50"})"
                        : $"Prestige (Kilit: Seviye {GameManager.Instance.Balance.prestigeUnlockLevel})";
                }
            }
        }

        private void OnClickUpgradeClicked()
        {
            UpgradeManager.Instance?.BuyClickUpgrade();
            RefreshUI();
        }

        private void OnBuyCloneClicked()
        {
            UpgradeManager.Instance?.BuyClone();
            RefreshUI();
        }

        private void OnUpgradeSpeedClicked()
        {
            UpgradeManager.Instance?.UpgradePlayerSpeed();
            RefreshUI();
        }

        private void OnDoubleJumpClicked()
        {
            UpgradeManager.Instance?.UnlockDoubleJump();
            RefreshUI();
        }

        private void OnCloneYieldClicked()
        {
            UpgradeManager.Instance?.UpgradeCloneYield();
            RefreshUI();
        }

        private void OnPrestigeClicked()
        {
            UpgradeManager.Instance?.ExecutePrestige();
            RefreshAll();
        }
    }
}
