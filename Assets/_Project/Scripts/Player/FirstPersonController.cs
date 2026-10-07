// ─────────────────────────────────────────────────────────────────────────────
// FirstPersonController.cs  –  Birinci Şahıs Karakter Kontrolcüsü
// ─────────────────────────────────────────────────────────────────────────────
// Akıcı WASD hareketi, fareyle bakış (Mouse Look), yerçekimi ve imleç kilidi.
// New Input System ile tam uyumludur. Dükkan açıkken kontrolü durdurabilir.
// ─────────────────────────────────────────────────────────────────────────────

using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace IncrementalShooter.Player
{
    [RequireComponent(typeof(CharacterController))]
    public class FirstPersonController : MonoBehaviour
    {
        public static FirstPersonController Instance { get; private set; }

        [Header("── Kamera & Bakış Ayarları ──")]
        [SerializeField] private Transform _cameraHolder;
        [SerializeField] private float _mouseSensitivity = 2.2f;
        [SerializeField] private float _minPitch = -85f;
        [SerializeField] private float _maxPitch = 85f;

        [Header("── Hareket Ayarları ──")]
        [SerializeField] private float _walkSpeed = 6f;
        [SerializeField] private float _sprintSpeed = 10f;
        [SerializeField] private float _gravity = -18f;

        [Header("── Zıplama Ayarları ──")]
        [SerializeField] private float _jumpHeight = 1.6f;

        // ── Bileşenler & Durum ──
        private CharacterController _characterController;
        private float _cameraPitch = 0f;
        private Vector3 _velocity;
        private bool _isInputPaused = false;
        private int _jumpCount = 0;

        public bool IsInputPaused => _isInputPaused;
        public Transform CameraHolder => _cameraHolder;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            _characterController = GetComponent<CharacterController>();

            if (_cameraHolder == null)
            {
                Camera cam = GetComponentInChildren<Camera>();
                if (cam != null) _cameraHolder = cam.transform;
            }
        }

        private void Start()
        {
            SetCursorLock(true);
        }

        private void Update()
        {
            if (_isInputPaused) return;

            HandleMouseLook();
            HandleMovement();
        }

        private void HandleMouseLook()
        {
            if (_cameraHolder == null) return;

            Vector2 lookInput = Vector2.zero;

#if ENABLE_INPUT_SYSTEM
            if (Mouse.current != null)
            {
                lookInput = Mouse.current.delta.ReadValue() * 0.08f;
            }
#else
            lookInput = new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y"));
#endif

            float mouseX = lookInput.x * _mouseSensitivity;
            float mouseY = lookInput.y * _mouseSensitivity;

            // Yatay dönüş (Gövde döner)
            transform.Rotate(Vector3.up * mouseX);

            // Dikey dönüş (Kamera eğilir)
            _cameraPitch -= mouseY;
            _cameraPitch = Mathf.Clamp(_cameraPitch, _minPitch, _maxPitch);
            _cameraHolder.localRotation = Quaternion.Euler(_cameraPitch, 0f, 0f);
        }

        private void HandleMovement()
        {
            Vector2 moveInput = Vector2.zero;
            bool isSprinting = false;
            bool jumpPressed = false;

#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null)
            {
                if (Keyboard.current.wKey.isPressed) moveInput.y += 1f;
                if (Keyboard.current.sKey.isPressed) moveInput.y -= 1f;
                if (Keyboard.current.aKey.isPressed) moveInput.x -= 1f;
                if (Keyboard.current.dKey.isPressed) moveInput.x += 1f;

                isSprinting = Keyboard.current.leftShiftKey.isPressed;
                jumpPressed = Keyboard.current.spaceKey.wasPressedThisFrame;
            }
#else
            moveInput = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
            isSprinting = Input.GetKey(KeyCode.LeftShift);
            jumpPressed = Input.GetKeyDown(KeyCode.Space);
#endif

            // Ekonomi hız yükseltmesi
            float speedMult = 1f;
            bool doubleJumpUnlocked = false;

            if (IncrementalShooter.Core.GameManager.Instance != null && IncrementalShooter.Core.GameManager.Instance.EconomyState != null)
            {
                var state = IncrementalShooter.Core.GameManager.Instance.EconomyState;
                speedMult = 1f + (state.speedUpgradeLevel * 0.12f);
                doubleJumpUnlocked = state.doubleJumpUnlocked;
            }

            moveInput = moveInput.normalized;
            float currentSpeed = (isSprinting ? _sprintSpeed : _walkSpeed) * speedMult;

            Vector3 moveDirection = (transform.forward * moveInput.y + transform.right * moveInput.x);
            _characterController.Move(moveDirection * (currentSpeed * Time.deltaTime));

            // Zemin Kontrolü & Zıplama
            bool isGrounded = _characterController.isGrounded;
            if (isGrounded)
            {
                _jumpCount = 0;
                if (_velocity.y < 0)
                {
                    _velocity.y = -2f;
                }
            }

            int maxJumps = doubleJumpUnlocked ? 2 : 1;

            if (jumpPressed)
            {
                if (isGrounded)
                {
                    _velocity.y = Mathf.Sqrt(_jumpHeight * -2f * _gravity);
                    _jumpCount = 1;
                }
                else if (_jumpCount < maxJumps)
                {
                    // Çift Zıplama
                    _velocity.y = Mathf.Sqrt(_jumpHeight * -2f * _gravity);
                    _jumpCount++;
                }
            }

            // Yerçekimi
            _velocity.y += _gravity * Time.deltaTime;
            _characterController.Move(_velocity * Time.deltaTime);
        }

        /// <summary>
        /// Karakteri belirli bir noktaya anında ışınlar (Koşu başı / sıfırlama).
        /// </summary>
        public void TeleportTo(Vector3 position, Quaternion rotation)
        {
            if (_characterController != null)
            {
                _characterController.enabled = false;
                transform.position = position;
                transform.rotation = rotation;
                _velocity = Vector3.zero;
                _jumpCount = 0;
                _characterController.enabled = true;
            }
            else
            {
                transform.position = position;
                transform.rotation = rotation;
            }
        }

        /// <summary>
        /// İmleç kilidini ayarlar (Dükkan/Menü açıldığında serbest bırakılır).
        /// </summary>
        public void SetCursorLock(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
            _isInputPaused = !locked;
        }
    }
}
