// ─────────────────────────────────────────────────────────────────────────────
// ShopTerminal.cs  –  Fiziksel Oyun İçi Alışveriş & Geliştirme Terminali
// ─────────────────────────────────────────────────────────────────────────────
// Oyuncu odanın köşesindeki bu terminale yaklaşıp [E] tuşuna bastığında
// imleç serbest kalır ve yükseltme dükkanı açılır. Çıkınca FPS moduna döner.
// ─────────────────────────────────────────────────────────────────────────────

using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif
using IncrementalShooter.Player;
using IncrementalShooter.Combat;

namespace IncrementalShooter.UI
{
    public class ShopTerminal : MonoBehaviour
    {
        public static ShopTerminal Instance { get; private set; }

        [Header("── UI Referansları ──")]
        [Tooltip("Açılıp kapanacak olan yükseltme paneli.")]
        [SerializeField] private GameObject _shopPanel;

        [Tooltip("Oyuncu yaklaştığında ekranda çıkacak [E] etkileşim yazısı.")]
        [SerializeField] private GameObject _interactionPrompt;

        [Header("── İpucu / Durum ──")]
        [SerializeField] private bool _isOpen = false;
        private bool _isPlayerNearby = false;

        public bool IsOpen => _isOpen;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;

            if (_shopPanel != null) _shopPanel.SetActive(false);
            if (_interactionPrompt != null) _interactionPrompt.SetActive(false);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.CompareTag("Player") || other.GetComponent<FirstPersonController>() != null)
            {
                _isPlayerNearby = true;
                if (!_isOpen && _interactionPrompt != null)
                {
                    _interactionPrompt.SetActive(true);
                }
            }
        }

        private void OnTriggerExit(Collider other)
        {
            if (other.CompareTag("Player") || other.GetComponent<FirstPersonController>() != null)
            {
                _isPlayerNearby = false;
                if (_interactionPrompt != null) _interactionPrompt.SetActive(false);

                if (_isOpen)
                {
                    CloseShop();
                }
            }
        }

        private void Update()
        {
            if (!_isPlayerNearby) return;

            bool interactPressed = false;
            bool escapePressed = false;

#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null)
            {
                interactPressed = Keyboard.current.eKey.wasPressedThisFrame;
                escapePressed = Keyboard.current.escapeKey.wasPressedThisFrame;
            }
#else
            interactPressed = Input.GetKeyDown(KeyCode.E);
            escapePressed = Input.GetKeyDown(KeyCode.Escape);
#endif

            if (interactPressed)
            {
                if (_isOpen) CloseShop();
                else OpenShop();
            }
            else if (escapePressed && _isOpen)
            {
                CloseShop();
            }
        }

        public void OpenShop()
        {
            _isOpen = true;
            if (_shopPanel != null) _shopPanel.SetActive(true);
            if (_interactionPrompt != null) _interactionPrompt.SetActive(false);

            // FPS kamerasını ve imleci serbest bırak
            if (FirstPersonController.Instance != null)
            {
                FirstPersonController.Instance.SetCursorLock(false);
            }

            // Silah ateşini engelle
            var weapon = FindFirstObjectByType<PlayerWeapon>();
            if (weapon != null)
            {
                weapon.IsFiringBlocked = true;
            }
        }

        public void CloseShop()
        {
            _isOpen = false;
            if (_shopPanel != null) _shopPanel.SetActive(false);
            if (_isPlayerNearby && _interactionPrompt != null)
            {
                _interactionPrompt.SetActive(true);
            }

            // FPS moduna geri dön ve imleci kilitle
            if (FirstPersonController.Instance != null)
            {
                FirstPersonController.Instance.SetCursorLock(true);
            }

            // Silah ateşini serbest bırak
            var weapon = FindFirstObjectByType<PlayerWeapon>();
            if (weapon != null)
            {
                weapon.IsFiringBlocked = false;
            }
        }
    }
}
