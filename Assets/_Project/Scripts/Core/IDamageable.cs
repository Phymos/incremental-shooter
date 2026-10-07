// ─────────────────────────────────────────────────────────────────────────────
// DamageInfo.cs & IDamageable.cs  –  Çekirdek Hasar Mimarisi
// ─────────────────────────────────────────────────────────────────────────────
// Oyuncu silahı, taretler ve ilerideki tüm saldırganlar bu standart struct'ı
// kullanarak hedeflere hasar iletir.
// ─────────────────────────────────────────────────────────────────────────────

using UnityEngine;

namespace IncrementalShooter.Core
{
    public enum DamageSource
    {
        PlayerClick,
        Turret,
        Laser,
        Drone,
        Passive
    }

    /// <summary>
    /// Hasar vuruşuna dair tüm verileri kapsayan hafif veri paketi.
    /// Game Feel (sayı renkleri, partikül yönleri, ses tonlaması) bu verileri okur.
    /// </summary>
    public struct DamageInfo
    {
        public double Amount;
        public bool IsCritical;
        public bool IsWeakspot;
        public Vector3 HitPoint;
        public Vector3 HitNormal;
        public DamageSource Source;

        public DamageInfo(
            double amount,
            bool isCritical,
            bool isWeakspot,
            Vector3 hitPoint,
            Vector3 hitNormal,
            DamageSource source)
        {
            Amount = amount;
            IsCritical = isCritical;
            IsWeakspot = isWeakspot;
            HitPoint = hitPoint;
            HitNormal = hitNormal;
            Source = source;
        }
    }

    /// <summary>
    /// Hasar alabilen tüm nesnelerin uyguladığı standart arayüz.
    /// </summary>
    public interface IDamageable
    {
        void TakeDamage(DamageInfo damageInfo);
        bool IsAlive { get; }
        Transform Transform { get; }
    }
}
