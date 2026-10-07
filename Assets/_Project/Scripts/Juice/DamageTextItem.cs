// ─────────────────────────────────────────────────────────────────────────────
// DamageTextItem.cs  –  Tekil Yüzen Hasar Metni (TextMeshPro)
// ─────────────────────────────────────────────────────────────────────────────
// Vuruş noktasında belirir, kameraya bakar (Billboard), yay çizerek havaya
// fırlar, büyüyüp söner ve havuza (Pool) geri döner.
// ─────────────────────────────────────────────────────────────────────────────

using System;
using System.Collections;
using UnityEngine;
using TMPro;
using IncrementalShooter.Core;
using IncrementalShooter.Utility;

namespace IncrementalShooter.Juice
{
    [RequireComponent(typeof(TextMeshPro))]
    public class DamageTextItem : MonoBehaviour
    {
        [Header("── Animasyon Parametreleri ──")]
        [SerializeField] private float _duration = 0.75f;
        [SerializeField] private float _floatSpeed = 2.2f;
        [SerializeField] private float _horizontalSpread = 0.8f;
        [SerializeField] private AnimationCurve _scaleCurve = new AnimationCurve(
            new Keyframe(0f, 0f),
            new Keyframe(0.15f, 1.35f),
            new Keyframe(0.35f, 1f),
            new Keyframe(1f, 0.4f)
        );

        [Header("── Renk Temaları ──")]
        [SerializeField] private Color _normalColor = Color.white;
        [SerializeField] private Color _critColor = new Color(1f, 0.85f, 0.1f);
        [SerializeField] private Color _weakspotColor = new Color(1f, 0.28f, 0.1f);
        [SerializeField] private Color _turretColor = new Color(0.4f, 0.85f, 1f);

        private TextMeshPro _tmpText;
        private Coroutine _animateCoroutine;
        private Action<DamageTextItem> _returnToPoolAction;
        private Camera _mainCamera;

        private void Awake()
        {
            _tmpText = GetComponent<TextMeshPro>();
            _mainCamera = Camera.main;
        }

        /// <summary>
        /// Hasar bilgisini metne ve renge dönüştürüp animasyonu başlatır.
        /// </summary>
        public void Launch(DamageInfo info, Action<DamageTextItem> returnAction)
        {
            _returnToPoolAction = returnAction;

            if (_mainCamera == null)
            {
                _mainCamera = Camera.main;
            }

            // Metin ve Stil belirleme
            string formattedAmount = NumberFormatter.Format(info.Amount);
            Color chosenColor = _normalColor;
            float fontScaleMod = 1f;

            if (info.IsWeakspot)
            {
                _tmpText.text = $"WEAK! {formattedAmount}";
                chosenColor = _weakspotColor;
                fontScaleMod = 1.35f;
            }
            else if (info.IsCritical)
            {
                _tmpText.text = $"CRIT! {formattedAmount}";
                chosenColor = _critColor;
                fontScaleMod = 1.25f;
            }
            else if (info.Source == DamageSource.Turret)
            {
                _tmpText.text = formattedAmount;
                chosenColor = _turretColor;
                fontScaleMod = 0.85f;
            }
            else
            {
                _tmpText.text = formattedAmount;
                chosenColor = _normalColor;
                fontScaleMod = 1f;
            }

            _tmpText.color = chosenColor;

            // Kameraya bak (Billboard)
            if (_mainCamera != null)
            {
                transform.rotation = _mainCamera.transform.rotation;
            }

            if (_animateCoroutine != null) StopCoroutine(_animateCoroutine);
            _animateCoroutine = StartCoroutine(AnimateRoutine(fontScaleMod, chosenColor));
        }

        private IEnumerator AnimateRoutine(float scaleModifier, Color baseColor)
        {
            float elapsed = 0f;
            Vector3 startPos = transform.position;

            // Rastgele hafif sağ/sol sapma
            Vector2 randomSpread = UnityEngine.Random.insideUnitCircle * _horizontalSpread;
            Vector3 velocity = new Vector3(randomSpread.x, _floatSpeed, randomSpread.y);

            Vector3 baseScale = Vector3.one * scaleModifier;

            while (elapsed < _duration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / _duration;

                // Konum güncellemesi
                transform.position = startPos + velocity * elapsed + Vector3.up * (Mathf.Sin(t * Mathf.PI * 0.5f) * 0.5f);

                // Ölçeklendirme (Curve)
                float currentScale = _scaleCurve.Evaluate(t) * scaleModifier;
                transform.localScale = Vector3.one * currentScale;

                // Opaklık (Fade out son %40'ta)
                if (t > 0.6f)
                {
                    float alpha = Mathf.Lerp(1f, 0f, (t - 0.6f) / 0.4f);
                    _tmpText.color = new Color(baseColor.r, baseColor.g, baseColor.b, alpha);
                }

                yield return null;
            }

            _animateCoroutine = null;
            _returnToPoolAction?.Invoke(this);
        }
    }
}
