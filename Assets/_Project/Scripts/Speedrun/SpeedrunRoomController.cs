// ─────────────────────────────────────────────────────────────────────────────
// SpeedrunRoomController.cs  –  Parkur & Klon Yöneticisi
// ─────────────────────────────────────────────────────────────────────────────
// Hedefleri yönetir, koşu süresini tutar, en iyi rekorları belirler
// ve klonların sahnedeki holografik döngüsünü senkronize eder.
// ─────────────────────────────────────────────────────────────────────────────

using System;
using System.Collections.Generic;
using UnityEngine;
using IncrementalShooter.Core;
using IncrementalShooter.Player;
using IncrementalShooter.UI;
using IncrementalShooter.Juice;

namespace IncrementalShooter.Speedrun
{
    public enum RoomState
    {
        Idle,
        Running,
        Completed
    }

    public class SpeedrunRoomController : MonoBehaviour
    {
        public static SpeedrunRoomController Instance { get; private set; }

        [Header("── Parkur Referansları ──")]
        [Tooltip("Koşunun başlayacağı ve oyuncunun ışınlanacağı başlangıç noktası.")]
        [SerializeField] private Transform _startSpawnPoint;

        [Tooltip("Parkur içindeki vurulacak tüm hedefler.")]
        [SerializeField] private SpeedrunTarget[] _targets;

        [Tooltip("Klon prefab'ı (GhostReplayer).")]
        [SerializeField] private GhostReplayer _ghostPrefab;

        [Tooltip("Klonların sahnede toplanacağı ebeveyn obje.")]
        [SerializeField] private Transform _clonesContainer;

        // ── Durum Değişkenleri ──
        private RoomState _state = RoomState.Idle;
        private float _runStartTime;
        private float _currentRunTime;
        private int _aliveTargetCount;
        private RecordedRunData _bestRunData;
        private readonly List<GhostReplayer> _activeReplayers = new List<GhostReplayer>();
        private GhostRecorder _playerRecorder;

        // ── Olaylar (UI & Gözlemciler için) ──
        public event Action<RoomState> OnRoomStateChanged;
        public event Action<float> OnRunTimerUpdated;
        public event Action<int, int> OnTargetsCountUpdated; // Kalan, Toplam
        public event Action<float, bool> OnRunCompleted; // Süre, Yeni Rekor mu?

        public RoomState State => _state;
        public float CurrentRunTime => _currentRunTime;
        public int RemainingTargets => _aliveTargetCount;
        public int TotalTargets => _targets != null ? _targets.Length : 0;
        public RecordedRunData BestRunData => _bestRunData;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;

            if (_clonesContainer == null)
            {
                var go = new GameObject("_ActiveClones");
                _clonesContainer = go.transform;
            }
        }

        private void Start()
        {
            // Oyuncudaki GhostRecorder'ı bul
            if (FirstPersonController.Instance != null)
            {
                _playerRecorder = FirstPersonController.Instance.GetComponent<GhostRecorder>();
                if (_playerRecorder == null)
                {
                    _playerRecorder = FirstPersonController.Instance.gameObject.AddComponent<GhostRecorder>();
                }
            }

            // Hedefleri dinle
            if (_targets != null)
            {
                foreach (var target in _targets)
                {
                    if (target != null)
                    {
                        target.OnTargetKilled += HandleTargetKilled;
                    }
                }
            }

            // Ekonomi güncellemelerini dinle
            if (GameManager.Instance != null && GameManager.Instance.Economy != null)
            {
                GameManager.Instance.Economy.OnUpgradePurchased += HandleUpgradePurchased;
            }

            ResetRoomToIdle();
            SyncClones();
        }

        private void OnDestroy()
        {
            if (_targets != null)
            {
                foreach (var target in _targets)
                {
                    if (target != null)
                    {
                        target.OnTargetKilled -= HandleTargetKilled;
                    }
                }
            }

            if (GameManager.Instance != null && GameManager.Instance.Economy != null)
            {
                GameManager.Instance.Economy.OnUpgradePurchased -= HandleUpgradePurchased;
            }
        }

        private void HandleUpgradePurchased(UpgradeType type, int level)
        {
            if (type == UpgradeType.CloneBuy)
            {
                SyncClones();
            }
        }

        private void Update()
        {
            // R tuşuna basarak hızlı koşu başlatma
#if ENABLE_INPUT_SYSTEM
            if (UnityEngine.InputSystem.Keyboard.current != null &&
                UnityEngine.InputSystem.Keyboard.current.rKey.wasPressedThisFrame &&
                _state == RoomState.Idle)
            {
                StartRun();
            }
#else
            if (Input.GetKeyDown(KeyCode.R) && _state == RoomState.Idle)
            {
                StartRun();
            }
#endif

            if (_state == RoomState.Running)
            {
                _currentRunTime = Time.time - _runStartTime;
                OnRunTimerUpdated?.Invoke(_currentRunTime);
            }
        }

        /// <summary>
        /// Koşuyu başlatır: hedefleri resetler, sayacı sıfırlar ve kaydı başlatır.
        /// </summary>
        public void StartRun()
        {
            if (_state == RoomState.Running) return;

            // Oyuncuyu başlangıç noktasına yerleştir
            if (_startSpawnPoint != null && FirstPersonController.Instance != null)
            {
                FirstPersonController.Instance.TeleportTo(_startSpawnPoint.position, _startSpawnPoint.rotation);
            }

            // Hedefleri canlandır
            if (_targets != null)
            {
                _aliveTargetCount = _targets.Length;
                foreach (var t in _targets)
                {
                    if (t != null) t.ResetTarget();
                }
            }
            else
            {
                _aliveTargetCount = 0;
            }

            _state = RoomState.Running;
            _runStartTime = Time.time;
            _currentRunTime = 0f;

            // Kaydı başlat
            if (_playerRecorder != null)
            {
                _playerRecorder.StartRecording();
            }

            OnRoomStateChanged?.Invoke(_state);
            OnTargetsCountUpdated?.Invoke(_aliveTargetCount, TotalTargets);
            InGameHUD.ShowNotification("GO! Parkurdaki tum hedefleri yok et!");
        }

        private void HandleTargetKilled(SpeedrunTarget target)
        {
            if (_state != RoomState.Running) return;

            _aliveTargetCount = Mathf.Max(0, _aliveTargetCount - 1);
            OnTargetsCountUpdated?.Invoke(_aliveTargetCount, TotalTargets);

            if (_aliveTargetCount <= 0)
            {
                CompleteRun();
            }
        }

        private void CompleteRun()
        {
            _state = RoomState.Completed;
            _currentRunTime = Time.time - _runStartTime;

            // Kaydı durdur
            RecordedRunData run = null;
            if (_playerRecorder != null)
            {
                run = _playerRecorder.StopRecording(_currentRunTime);
            }

            // Rekor kontrolü
            bool isNewRecord = false;
            if (GameManager.Instance != null && GameManager.Instance.Economy != null)
            {
                isNewRecord = GameManager.Instance.Economy.RecordRunTime(_currentRunTime);

                // Koşu tamamlama ödülü
                double reward = GameManager.Instance.Economy.GetRoomClearReward();
                GameManager.Instance.Economy.AddGold(reward);
            }

            if (isNewRecord && run != null && run.IsValid)
            {
                _bestRunData = run;
                UpdateReplayersWithNewRecord();

                if (CameraShake.Instance != null)
                {
                    CameraShake.Instance.AddTrauma(0.35f);
                }

                InGameHUD.ShowNotification($"YENİ REKOR! {_currentRunTime:F2}s! Klonlar artik daha hizli kazandiriyor!");
            }
            else
            {
                InGameHUD.ShowNotification($"Parkur Tamamlandi! Sure: {_currentRunTime:F2}s");
            }

            OnRunCompleted?.Invoke(_currentRunTime, isNewRecord);
            OnRoomStateChanged?.Invoke(_state);

            // Kısa bir bekleme sonrası odayı Idle'a al
            Invoke(nameof(ResetRoomToIdle), 1.2f);
        }

        public void ResetRoomToIdle()
        {
            _state = RoomState.Idle;
            _currentRunTime = 0f;

            if (_targets != null)
            {
                _aliveTargetCount = _targets.Length;
                foreach (var t in _targets)
                {
                    if (t != null) t.ResetTarget();
                }
            }

            OnRoomStateChanged?.Invoke(_state);
            OnTargetsCountUpdated?.Invoke(_aliveTargetCount, TotalTargets);
        }

        /// <summary>
        /// Ekonomi durumundaki klon sayısına göre sahnedeki holografik klonları günceller.
        /// </summary>
        public void SyncClones()
        {
            if (_ghostPrefab == null) return;

            int desiredCount = 1;
            if (GameManager.Instance != null && GameManager.Instance.EconomyState != null)
            {
                desiredCount = Mathf.Clamp(GameManager.Instance.EconomyState.cloneCount, 1, 25);
            }

            // Eksik varsa klon üret
            while (_activeReplayers.Count < desiredCount)
            {
                int index = _activeReplayers.Count;
                GhostReplayer clone = Instantiate(_ghostPrefab, _clonesContainer);
                clone.name = $"HoloClone_{index + 1}";
                clone.CloneIndex = index;
                _activeReplayers.Add(clone);
            }

            // Fazla varsa kapat
            for (int i = 0; i < _activeReplayers.Count; i++)
            {
                bool shouldBeActive = i < desiredCount;
                _activeReplayers[i].gameObject.SetActive(shouldBeActive);
            }

            UpdateReplayersWithNewRecord();
        }

        private void UpdateReplayersWithNewRecord()
        {
            if (_bestRunData == null || !_bestRunData.IsValid) return;

            int activeCount = 0;
            foreach (var r in _activeReplayers)
            {
                if (r.gameObject.activeSelf) activeCount++;
            }

            float clearTime = Mathf.Max(0.1f, _bestRunData.clearTime);

            for (int i = 0; i < _activeReplayers.Count; i++)
            {
                if (_activeReplayers[i].gameObject.activeSelf)
                {
                    // Klonları parkura aralıklı (staggered) dağıt ki üst üste binmesinler!
                    float offset = (clearTime / Mathf.Max(1, activeCount)) * i;
                    _activeReplayers[i].Initialize(_bestRunData, offset);
                }
            }
        }
    }
}
