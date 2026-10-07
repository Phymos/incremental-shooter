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

        [Tooltip("Üst veya ana TargetCore referansı (boş bırakılırsa parent'ta aranır).")]
        [SerializeField] private TargetCore _targetCore;

        public float DamageMultiplier => _damageMultiplier;
        public bool IsAlive => _targetCore != null && _targetCore.IsAlive;
        public Transform Transform => transform;

        private void Awake()
        {
            if (_targetCore == null)
            {
                _targetCore = GetComponentInParent<TargetCore>();
            }

            if (_targetCore == null)
            {
                UnityEngine.Debug.LogError($"[Weakspot] {gameObject.name} üzerinde parent TargetCore bulunamadı!", this);
            }
        }

        public void TakeDamage(DamageInfo damageInfo)
        {
            if (_targetCore == null || !_targetCore.IsAlive) return;

            // Zayıf nokta çarpanını ekle ve IsWeakspot bayrağını işaretle
            damageInfo.Amount *= _damageMultiplier;
            damageInfo.IsWeakspot = true;

            _targetCore.TakeDamage(damageInfo);
        }
    }
}
