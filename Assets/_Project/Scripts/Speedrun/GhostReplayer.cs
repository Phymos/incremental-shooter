// ─────────────────────────────────────────────────────────────────────────────
// GhostReplayer.cs  –  Holografik Klon Oynatıcı
// ─────────────────────────────────────────────────────────────────────────────
// Oyuncunun en iyi rekorunu kusursuz bir döngüde (loop) tekrarlar.
// Parkuru bitirdiği her turda ekonomi sistemine pasif altın kazandırır.
// ─────────────────────────────────────────────────────────────────────────────

using System;
using System.Collections.Generic;
using UnityEngine;
using IncrementalShooter.Core;

namespace IncrementalShooter.Speedrun
{
    public class GhostReplayer : MonoBehaviour
    {
        [Header("── Görsel & Efekt Referansları ──")]
        [SerializeField] private Transform _visualModel;
        [SerializeField] private Transform _ghostVisor;
        [SerializeField] private LineRenderer _laserTracer;
        [SerializeField] private TrailRenderer _trailRenderer;

        public int CloneIndex { get; set; } = 0;
        public event Action<int, double> OnLapCompleted;

        private RecordedRunData _runData;
        private float _playbackTime = 0f;
        private int _lastFiredFrameIndex = -1;
        private bool _isPlaying = false;

        public bool IsPlaying => _isPlaying;

        public void Initialize(RecordedRunData runData, float startOffsetSeconds = 0f)
        {
            _runData = runData;
            _playbackTime = Mathf.Repeat(startOffsetSeconds, Mathf.Max(0.1f, runData != null ? runData.clearTime : 1f));
            _lastFiredFrameIndex = -1;
            _isPlaying = runData != null && runData.IsValid;

            if (_trailRenderer != null)
            {
                _trailRenderer.Clear();
            }

            gameObject.SetActive(_isPlaying);
        }

        public void UpdateData(RecordedRunData newRunData)
        {
            _runData = newRunData;
            _playbackTime = 0f;
            _lastFiredFrameIndex = -1;
            _isPlaying = newRunData != null && newRunData.IsValid;

            if (_trailRenderer != null)
            {
                _trailRenderer.Clear();
            }

            gameObject.SetActive(_isPlaying);
        }

        private void Update()
        {
            if (!_isPlaying || _runData == null || _runData.frames.Count < 2) return;

            _playbackTime += Time.deltaTime;

            if (_playbackTime >= _runData.clearTime)
            {
                // Tur tamamlandı!
                _playbackTime -= _runData.clearTime;
                _lastFiredFrameIndex = -1;
                TriggerLapReward();
            }

            UpdateTransformAtTime(_playbackTime);
        }

        private void UpdateTransformAtTime(float t)
        {
            var frames = _runData.frames;
            int count = frames.Count;

            // t anına denk gelen iki kareyi bul
            int prevIdx = 0;
            int nextIdx = 1;

            for (int i = 0; i < count - 1; i++)
            {
                if (frames[i].timestamp <= t && frames[i + 1].timestamp >= t)
                {
                    prevIdx = i;
                    nextIdx = i + 1;
                    break;
                }
            }

            var f0 = frames[prevIdx];
            var f1 = frames[nextIdx];

            float span = Mathf.Max(0.0001f, f1.timestamp - f0.timestamp);
            float progress = Mathf.Clamp01((t - f0.timestamp) / span);

            transform.position = Vector3.Lerp(f0.position, f1.position, progress);
            transform.rotation = Quaternion.Slerp(f0.rotation, f1.rotation, progress);

            // Ateşleme olaylarını tara
            for (int i = 0; i < count; i++)
            {
                var f = frames[i];
                if (f.fired && f.timestamp <= t && i > _lastFiredFrameIndex)
                {
                    _lastFiredFrameIndex = i;
                    SimulateGhostFire(f.hitPoint);
                }
            }
        }

        private void SimulateGhostFire(Vector3 hitPoint)
        {
            if (_laserTracer == null || hitPoint == Vector3.zero) return;

            Vector3 startPos = transform.position + transform.forward * 0.4f + Vector3.up * 0.2f;
            _laserTracer.positionCount = 2;
            _laserTracer.SetPosition(0, startPos);
            _laserTracer.SetPosition(1, hitPoint);
            _laserTracer.enabled = true;

            CancelInvoke(nameof(HideLaser));
            Invoke(nameof(HideLaser), 0.05f);
        }

        private void HideLaser()
        {
            if (_laserTracer != null)
            {
                _laserTracer.enabled = false;
            }
        }

        private void TriggerLapReward()
        {
            if (GameManager.Instance != null && GameManager.Instance.Economy != null)
            {
                double reward = GameManager.Instance.Economy.GetRoomClearReward();
                GameManager.Instance.Economy.AddGold(reward);
                OnLapCompleted?.Invoke(CloneIndex, reward);
            }
        }
    }
}
