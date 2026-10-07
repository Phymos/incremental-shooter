// ─────────────────────────────────────────────────────────────────────────────
// TurretPlacementSystem.cs  –  Serbest 3D Taret İnşaat & Yerleştirme Sistemi
// ─────────────────────────────────────────────────────────────────────────────
// Oyuncunun odanın istediği yerine serbestçe taret koymasını sağlar.
// Yeşil/Kırmızı holografik önizleme (Ghost preview), zemin Raycast tespiti,
// mesafe ve çakışma kontrolleri içerir.
// ─────────────────────────────────────────────────────────────────────────────

using System;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif
using IncrementalShooter.Core;
using IncrementalShooter.Player;
using IncrementalShooter.Utility;

namespace IncrementalShooter.Combat
{
    public class TurretPlacementSystem : MonoBehaviour
    {
        public static TurretPlacementSystem Instance { get; private set; }

        [Header("── Prefab Referansları ──")]
        [Tooltip("Zemine yerleştirilecek gerçek Taret prefab'ı.")]
        [SerializeField] private TurretController _turretPrefab;

        [Tooltip("Yerleştirme anında gösterilecek şeffaf hayalet taret (Ghost).")]
        [SerializeField] private GameObject _ghostObject;

        [Header("── Yerleştirme Ayarları ──")]
        [Tooltip("Taretin yerleştirilebileceği zemin katmanı (Ground).")]
        [SerializeField] private LayerMask _groundLayer = ~0;

        [Tooltip("Maksimum yerleştirme menzili (metre).")]
        [SerializeField] private float _maxPlacementDistance = 14f;

        [Tooltip("Taretler ve objeler arası minimum mesafe yarıçapı.")]
        [SerializeField] private float _collisionCheckRadius = 0.8f;

        [Header("── Renkler ──")]
        [SerializeField] private Color _validColor = new Color(0.2f, 1f, 0.3f, 0.45f);
        [SerializeField] private Color _invalidColor = new Color(1f, 0.2f, 0.2f, 0.45f);

        // ── Durum ──
        private bool _isPlacing = false;
        private bool _isValidPosition = false;
        private Vector3 _currentPlacementPos;
        private Camera _mainCamera;
        private PlayerWeapon _playerWeapon;
        private Renderer[] _ghostRenderers;
        private MaterialPropertyBlock _propBlock;

        public bool IsPlacing => _isPlacing;

        // ── Olaylar ──
        public static event Action<TurretController> OnTurretPlaced;
        public static event Action<bool> OnPlacementModeChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            _mainCamera = Camera.main;
            _playerWeapon = FindFirstObjectByType<PlayerWeapon>();
            _propBlock = new MaterialPropertyBlock();

            if (_ghostObject != null)
            {
                _ghostRenderers = _ghostObject.GetComponentsInChildren<Renderer>(true);
                _ghostObject.SetActive(false);
            }
        }

        private void Update()
        {
            HandleToggleInput();

            if (_isPlacing)
            {
                UpdateGhostPosition();
                HandlePlacementInput();
            }
        }

        private void HandleToggleInput()
        {
            if (FirstPersonController.Instance != null && FirstPersonController.Instance.IsInputPaused)
            {
                return;
            }

            bool toggleTriggered = false;

#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null)
            {
                toggleTriggered = Keyboard.current.bKey.wasPressedThisFrame;
            }
#else
            toggleTriggered = Input.GetKeyDown(KeyCode.B);
#endif

            if (toggleTriggered)
            {
                if (_isPlacing)
                {
                    CancelPlacement();
                }
                else
                {
                    StartPlacement();
                }
            }
        }

        private float _canPlaceAfterTime = 0f;

        public void StartPlacement()
        {
            if (GameManager.Instance == null || GameManager.Instance.Economy == null) return;

            // Maksimum taret ve bakiye kontrolü
            bool maxTurrets = GameManager.Instance.EconomyState.turretsOwned >= GameManager.Instance.Balance.maxTurrets;
            if (maxTurrets)
            {
                UI.InGameHUD.ShowNotification("Maksimum Taret Sayısına Ulaşıldı!");
                return;
            }

            double cost = GameManager.Instance.Economy.GetTurretBuyCost();
            if (!GameManager.Instance.Economy.CanAfford(cost))
            {
                UI.InGameHUD.ShowNotification($"Yetersiz Altın! (Gereken: {NumberFormatter.FormatCost(cost)})");
                return;
            }

            _isPlacing = true;
            // Dükkan butonuna tıklandığı an aynı karenin taret dikmesini engelleyen debounce koruması
            _canPlaceAfterTime = Time.time + 0.35f;

            if (_ghostObject != null) _ghostObject.SetActive(true);
            if (_playerWeapon != null) _playerWeapon.IsFiringBlocked = true;

            OnPlacementModeChanged?.Invoke(true);
            UI.InGameHUD.ShowNotification("Taret Yerleştirme Modu (Sol Tık: Yerleştir | Sağ Tık/ESC: İptal)");
        }

        public void CancelPlacement()
        {
            _isPlacing = false;
            if (_ghostObject != null) _ghostObject.SetActive(false);
            if (_playerWeapon != null) _playerWeapon.IsFiringBlocked = false;

            OnPlacementModeChanged?.Invoke(false);
        }

        private void UpdateGhostPosition()
        {
            if (_mainCamera == null) _mainCamera = Camera.main;
            if (_mainCamera == null) return;

            Ray ray = _mainCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));

            if (Physics.Raycast(ray, out RaycastHit hit, _maxPlacementDistance, _groundLayer, QueryTriggerInteraction.Ignore))
            {
                _currentPlacementPos = hit.point;
                _isValidPosition = CheckPlacementValidity(_currentPlacementPos, hit.normal, hit.collider.gameObject);

                if (_ghostObject != null)
                {
                    _ghostObject.transform.position = _currentPlacementPos;

                    // Monolit'e baksın
                    var target = GameManager.Instance?.CurrentTarget;
                    if (target != null)
                    {
                        Vector3 lookDir = target.transform.position - _currentPlacementPos;
                        lookDir.y = 0f;
                        if (lookDir.sqrMagnitude > 0.001f)
                        {
                            _ghostObject.transform.rotation = Quaternion.LookRotation(lookDir);
                        }
                    }

                    UpdateGhostColor(_isValidPosition ? _validColor : _invalidColor);
                }
            }
            else
            {
                _isValidPosition = false;
                if (_ghostObject != null) UpdateGhostColor(_invalidColor);
            }
        }

        private bool CheckPlacementValidity(Vector3 position, Vector3 hitNormal, GameObject hitObject)
        {
            // 1. Eğim Kontrolü: Yalnızca yukarı bakan düz zeminlere konulabilir (Duvar veya tavan yasak)
            if (hitNormal.y < 0.7f) return false;

            // 2. Dükkan tezgahı veya terminali üzerine konulamaz!
            if (hitObject != null && hitObject.GetComponentInParent<UI.ShopTerminal>() != null) return false;

            // 3. Yakında başka engel, taret veya monolit var mı kontrol et
            Collider[] colliders = Physics.OverlapSphere(position + Vector3.up * 0.4f, _collisionCheckRadius);
            for (int i = 0; i < colliders.Length; i++)
            {
                if (!colliders[i].isTrigger && colliders[i].gameObject != _ghostObject)
                {
                    if (colliders[i].GetComponentInParent<TurretController>() != null ||
                        colliders[i].GetComponentInParent<TargetCore>() != null ||
                        colliders[i].GetComponentInParent<UI.ShopTerminal>() != null)
                    {
                        return false;
                    }
                }
            }
            return true;
        }

        private void UpdateGhostColor(Color color)
        {
            if (_ghostRenderers == null) return;

            for (int i = 0; i < _ghostRenderers.Length; i++)
            {
                var r = _ghostRenderers[i];
                if (r == null) continue;

                r.GetPropertyBlock(_propBlock);
                _propBlock.SetColor("_BaseColor", color);
                _propBlock.SetColor("_Color", color);
                r.SetPropertyBlock(_propBlock);
            }
        }

        private void HandlePlacementInput()
        {
            bool cancelTriggered = false;

#if ENABLE_INPUT_SYSTEM
            if (Mouse.current != null)
            {
                cancelTriggered = Mouse.current.rightButton.wasPressedThisFrame;
            }
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                cancelTriggered = true;
            }
#else
            cancelTriggered = Input.GetMouseButtonDown(1) || Input.GetKeyDown(KeyCode.Escape);
#endif

            if (cancelTriggered)
            {
                CancelPlacement();
                return;
            }

            // Tıklama gecikmesi (Debounce): Dükkan butonuna tıklandığı ilk anda hemen taret dikmesini engelle
            if (Time.time < _canPlaceAfterTime) return;

            bool placeTriggered = false;
#if ENABLE_INPUT_SYSTEM
            if (Mouse.current != null)
            {
                placeTriggered = Mouse.current.leftButton.wasPressedThisFrame;
            }
#else
            placeTriggered = Input.GetMouseButtonDown(0);
#endif

            if (placeTriggered && _isValidPosition)
            {
                ConfirmPlacement();
            }
        }

        private void ConfirmPlacement()
        {
            if (GameManager.Instance == null || GameManager.Instance.Economy == null) return;

            // Ekonomiden parayı düş ve sayacı artır
            bool bought = GameManager.Instance.Economy.TryBuyTurret();
            if (!bought)
            {
                CancelPlacement();
                return;
            }

            // Gerçek tareti spawn et
            Quaternion spawnRot = _ghostObject != null ? _ghostObject.transform.rotation : Quaternion.identity;
            TurretController newTurret = Instantiate(_turretPrefab, _currentPlacementPos, spawnRot);

            OnTurretPlaced?.Invoke(newTurret);
            UI.InGameHUD.ShowNotification("Taret Başarıyla Kuruldu!");

            // Ardışık yerleştirmeyi hemen tetikleme (Debounce)
            _canPlaceAfterTime = Time.time + 0.3f;

            // Başka taret alabiliyorsa yerleştirmeye devam etsin mi yoksa çıksın mı?
            if (GameManager.Instance.Economy.CanAfford(GameManager.Instance.Economy.GetTurretBuyCost()) &&
                GameManager.Instance.EconomyState.turretsOwned < GameManager.Instance.Balance.maxTurrets)
            {
                // Yerleştirmeye devam edebilir
            }
            else
            {
                CancelPlacement();
            }
        }
    }
}
