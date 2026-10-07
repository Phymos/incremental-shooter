// ─────────────────────────────────────────────────────────────────────────────
// GameManager.cs  –  Merkezi Yönetici & Singleton Yaşam Döngüsü
// ─────────────────────────────────────────────────────────────────────────────
// Para, seviye, oyun akışı ve alt sistemler arasındaki iletişimi koordine eder.
// Sahne başlatıldığında EconomyController'ı ayağa kaldırır.
// ─────────────────────────────────────────────────────────────────────────────

using System;
using UnityEngine;
using IncrementalShooter.Data;
using IncrementalShooter.Combat;

namespace IncrementalShooter.Core
{
    public enum GameState
    {
        Playing,
        TargetRespawning,
        Paused
    }

    [DefaultExecutionOrder(-100)]
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("── Konfigürasyon Verisi ──")]
        [Tooltip("Inspector'dan atanacak GameBalanceData ScriptableObject.")]
        [SerializeField] private GameBalanceData _balanceData;

        [Header("── Runtime Durumu ──")]
        [SerializeField] private GameState _currentState = GameState.Playing;

        // ── Alt Sistemler & Veri ──
        private EconomyState _economyState;
        private EconomyController _economyController;
        private TargetCore _currentTarget;

        // ── Public Erişim Noktaları ──
        public GameBalanceData Balance => _balanceData;
        public EconomyState EconomyState => _economyState;
        public EconomyController Economy => _economyController;
        public TargetCore CurrentTarget => _currentTarget;
        public GameState CurrentState => _currentState;

        // ── Olaylar ──
        public event Action<GameState> OnGameStateChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;

            InitializeEconomy();
        }

        private void Update()
        {
            if (_currentState != GameState.Paused && _economyState != null)
            {
                _economyState.totalPlayTimeSeconds += Time.deltaTime;
            }
        }

        private void InitializeEconomy()
        {
            if (_balanceData == null)
            {
#if UNITY_EDITOR
                string[] guids = UnityEditor.AssetDatabase.FindAssets("t:GameBalanceData");
                if (guids.Length > 0)
                {
                    string path = UnityEditor.AssetDatabase.GUIDToAssetPath(guids[0]);
                    _balanceData = UnityEditor.AssetDatabase.LoadAssetAtPath<GameBalanceData>(path);
                }
#endif
            }

            if (_balanceData == null)
            {
                UnityEngine.Debug.LogWarning("[GameManager] GameBalanceData bulunamadı, varsayılan denge nesnesi oluşturuldu.");
                _balanceData = ScriptableObject.CreateInstance<GameBalanceData>();
            }

            // Aşama 5'te SaveSystem burayı yüklenmiş durum ile doldurabilir.
            _economyState = EconomyState.CreateDefault();
            _economyController = new EconomyController(_balanceData, _economyState);
        }

        /// <summary>
        /// Sahnedeki hedef çekirdeğini yöneticiye kaydeder.
        /// </summary>
        public void RegisterTarget(TargetCore target)
        {
            _currentTarget = target;
        }

        /// <summary>
        /// Hedefin yok edilmesi durumunda durum geçişini yönetir.
        /// </summary>
        public void NotifyTargetDefeated()
        {
            SetGameState(GameState.TargetRespawning);
            if (_economyController != null)
            {
                _economyController.OnTargetDestroyed();
            }
        }

        /// <summary>
        /// Hedef yeniden canlandığında oyun durumunu normale döndürür.
        /// </summary>
        public void NotifyTargetRespawned()
        {
            SetGameState(GameState.Playing);
        }

        public void SetGameState(GameState newState)
        {
            if (_currentState == newState) return;
            _currentState = newState;
            OnGameStateChanged?.Invoke(_currentState);
        }

        /// <summary>
        /// Harici bir EconomyState yüklemek için (Aşama 5: Save/Load).
        /// </summary>
        public void LoadState(EconomyState loadedState)
        {
            if (loadedState == null) return;
            _economyState = loadedState;
            _economyController = new EconomyController(_balanceData, _economyState);

            if (_currentTarget != null)
            {
                _currentTarget.InitializeHealth();
            }

            var turretManager = FindFirstObjectByType<TurretManager>();
            if (turretManager != null)
            {
                turretManager.RefreshActiveTurrets();
            }
        }
    }
}
