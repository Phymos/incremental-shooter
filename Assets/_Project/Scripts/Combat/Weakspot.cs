// ─────────────────────────────────────────────────────────────────────────────
// Weakspot.cs  –  Kritik Vuruş Bölgesi Bileşeni
// ─────────────────────────────────────────────────────────────────────────────
// Hedefin alt collider'larına (zayıf noktalar, reaktör çekirdeği vb.) eklenir.
// Gelen hasarı çarpanla katlayarak ana TargetCore'a iletir.
// ─────────────────────────────────────────────────────────────────────────────

using UnityEngine;
using IncrementalShooter.Core;

namespace IncrementalShooter.Combat
{
    [RequireComponent(typeof(Collider))]
    public class Weakspot : MonoBehaviour, IDamageable
    {
        [Header("── Kritik Bölge Ayarları ──")]
        [Tooltip("Bu noktaya yapılan vuruşların hasar çarpanı.")]
        [SerializeField] [Min(1.1f)] private float _damageMultiplier = 2.5f;

        private IDamageable _parentTarget;

        public float DamageMultiplier => _damageMultiplier;
        public bool IsAlive => _parentTarget != null && _parentTarget.IsAlive;
        public Transform Transform => transform;

        private void Awake()
        {
            if (_targetCore != null)
            {
                _parentTarget = _targetCore;
            }
            else
            {
                var damageables = GetComponentsInParent<IDamageable>();
                foreach (var d in damageables)
                {
                    if (d != (IDamageable)this)
                    {
                        _parentTarget = d;
                        break;
                    }
                }
            }
        }

        public void TakeDamage(DamageInfo damageInfo)
        {
            if (_parentTarget == null || !_parentTarget.IsAlive) return;

            // Zayıf nokta çarpanını ekle ve IsWeakspot bayrağını işaretle
            damageInfo.Amount *= _damageMultiplier;
            damageInfo.IsWeakspot = true;

            _parentTarget.TakeDamage(damageInfo);
        }
    }
}
