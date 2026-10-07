// ─────────────────────────────────────────────────────────────────────────────
// GhostData.cs  –  Klon & Replay Veri Yapıları (POCO)
// ─────────────────────────────────────────────────────────────────────────────
// Oyuncunun en iyi koşusunu milisaniyelik hassasiyetle kaydeder.
// Pozisyon, rotasyon ve ateş etme zamanlamalarını tutar.
// ─────────────────────────────────────────────────────────────────────────────

using System;
using System.Collections.Generic;
using UnityEngine;

namespace IncrementalShooter.Speedrun
{
    [Serializable]
    public struct GhostFrame
    {
        public float timestamp;
        public Vector3 position;
        public Quaternion rotation;
        public bool fired;
        public Vector3 hitPoint;

        public GhostFrame(float timestamp, Vector3 position, Quaternion rotation, bool fired = false, Vector3 hitPoint = default)
        {
            this.timestamp = timestamp;
            this.position = position;
            this.rotation = rotation;
            this.fired = fired;
            this.hitPoint = hitPoint;
        }
    }

    [Serializable]
    public class RecordedRunData
    {
        public float clearTime;
        public List<GhostFrame> frames = new List<GhostFrame>();

        public bool IsValid => clearTime > 0.1f && frames != null && frames.Count > 1;

        public RecordedRunData Clone()
        {
            var copy = new RecordedRunData
            {
                clearTime = this.clearTime,
                frames = new List<GhostFrame>(this.frames)
            };
            return copy;
        }
    }
}
