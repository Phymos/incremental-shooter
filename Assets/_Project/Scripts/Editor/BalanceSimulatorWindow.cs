// ─────────────────────────────────────────────────────────────────────────────
// BalanceSimulatorWindow.cs  –  Unity Editor penceresi: Denge simülasyonu
// ─────────────────────────────────────────────────────────────────────────────
// Menü: Tools → Incremental Shooter → Balance Simulator
// GameBalanceData asset'ini sürükleyip test senaryolarını anında görebilirsin.
// ─────────────────────────────────────────────────────────────────────────────

#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using IncrementalShooter.Data;
using IncrementalShooter.Utility;

namespace IncrementalShooter.Editor
{
    public class BalanceSimulatorWindow : EditorWindow
    {
        private GameBalanceData _data;
        private Vector2         _scroll;

        // Simülasyon parametreleri
        private int   _simLevel            = 0;
        private int   _simClickUpgrade     = 0;
        private int   _simTurretUpgrade    = 0;
        private int   _simTurretsOwned     = 0;
        private int   _simPrestigeCount    = 0;
        private float _simClicksPerSec     = 5f;
        private int   _simTableLevelCount  = 20;

        [MenuItem("Tools/Incremental Shooter/Balance Simulator")]
        private static void Open()
        {
            var win = GetWindow<BalanceSimulatorWindow>("Balance Simulator");
            win.minSize = new Vector2(420, 500);
        }

        private void OnGUI()
        {
            EditorGUILayout.Space(6);
            _data = (GameBalanceData)EditorGUILayout.ObjectField(
                "Balance Data", _data, typeof(GameBalanceData), false);

            if (_data == null)
            {
                EditorGUILayout.HelpBox(
                    "Bir GameBalanceData asset'i sürükleyin.", MessageType.Info);
                return;
            }

            EditorGUILayout.Space(8);
            _scroll = EditorGUILayout.BeginScrollView(_scroll);

            // ── Parametre girdileri ──
            EditorGUILayout.LabelField("Simülasyon Parametreleri",
                EditorStyles.boldLabel);

            _simLevel         = EditorGUILayout.IntSlider("Hedef Seviye",
                _simLevel, 0, 200);
            _simClickUpgrade  = EditorGUILayout.IntSlider("Tıklama Yükseltme",
                _simClickUpgrade, 0, 200);
            _simTurretUpgrade = EditorGUILayout.IntSlider("Taret Yükseltme",
                _simTurretUpgrade, 0, 200);
            _simTurretsOwned  = EditorGUILayout.IntSlider("Aktif Taretler",
                _simTurretsOwned, 0, _data.maxTurrets);
            _simPrestigeCount = EditorGUILayout.IntSlider("Prestige Sayısı",
                _simPrestigeCount, 0, 50);
            _simClicksPerSec  = EditorGUILayout.Slider("Tahmini CPS",
                _simClicksPerSec, 1f, 20f);

            EditorGUILayout.Space(10);

            // ── Anlık hesaplamalar ──
            double prestige = _data.GetPrestigeMultiplier(_simPrestigeCount);

            DrawResult("Hedef Can",
                NumberFormatter.Format(_data.CalculateTargetHealth(_simLevel)));
            DrawResult("Tıklama Hasar",
                NumberFormatter.Format(_data.GetClickDamage(_simClickUpgrade, prestige)));
            DrawResult("Kritik Hasar",
                NumberFormatter.Format(
                    _data.GetClickDamage(_simClickUpgrade, prestige)
                    * _data.baseCritMultiplier));
            DrawResult("Taret DPS (tek)",
                NumberFormatter.FormatDps(_data.GetTurretDps(_simTurretUpgrade, prestige)));
            DrawResult("Taret Ateş Hızı",
                $"{_data.GetTurretFireRate(_simTurretUpgrade):F2}/s");
            DrawResult("Toplam DPS",
                NumberFormatter.FormatDps(_data.EstimateTotalDps(
                    _simClickUpgrade, _simTurretUpgrade,
                    _simTurretsOwned, prestige, _simClicksPerSec)));
            DrawResult("Tahmini TTK",
                $"{_data.EstimateTimeToKill(_simLevel, _simClickUpgrade, _simTurretUpgrade, _simTurretsOwned, prestige, _simClicksPerSec):F1}s");
            DrawResult("Altın Ödülü",
                NumberFormatter.FormatCost(_data.GetGoldReward(_simLevel, prestige)));
            DrawResult("Prestige Çarpanı",
                $"×{prestige:F2}");

            EditorGUILayout.Space(6);

            // ── Maliyetler ──
            EditorGUILayout.LabelField("Mevcut Maliyetler", EditorStyles.boldLabel);
            DrawResult("Tıklama Yükseltme",
                NumberFormatter.FormatCost(_data.GetClickUpgradeCost(_simClickUpgrade)));
            DrawResult("Taret Satın Al",
                NumberFormatter.FormatCost(_data.GetTurretBuyCost(_simTurretsOwned)));
            DrawResult("Taret DPS Yükselt",
                NumberFormatter.FormatCost(_data.GetTurretUpgradeCost(_simTurretUpgrade)));

            EditorGUILayout.Space(10);

            // ── Seviye bazlı tablo ──
            _simTableLevelCount = EditorGUILayout.IntSlider("Tablo Satır Sayısı",
                _simTableLevelCount, 5, 100);

            if (GUILayout.Button("Seviye Tablosu Yazdır (Console)"))
                PrintLevelTable();

            EditorGUILayout.EndScrollView();
        }

        private void DrawResult(string label, string value)
        {
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.PrefixLabel(label);
            EditorGUILayout.SelectableLabel(value,
                GUILayout.Height(EditorGUIUtility.singleLineHeight));
            EditorGUILayout.EndHorizontal();
        }

        private void PrintLevelTable()
        {
            double prestige = _data.GetPrestigeMultiplier(_simPrestigeCount);
            string header = string.Format(
                "{0,-5} {1,-14} {2,-14} {3,-14} {4,-14} {5,-14} {6,-10}",
                "Lv", "HP", "Reward", "ClickDmg", "TurretDPS", "TotalDPS", "TTK");
            UnityEngine.Debug.Log($"══════════ BALANCE TABLE (Prestige ×{prestige:F2}) ══════════\n{header}");

            for (int i = 0; i <= _simTableLevelCount; i++)
            {
                double hp   = _data.CalculateTargetHealth(i);
                double rw   = _data.GetGoldReward(i, prestige);
                double cd   = _data.GetClickDamage(_simClickUpgrade, prestige);
                double td   = _data.GetTurretDps(_simTurretUpgrade, prestige);
                double dps  = _data.EstimateTotalDps(
                    _simClickUpgrade, _simTurretUpgrade,
                    _simTurretsOwned, prestige, _simClicksPerSec);
                double ttk  = hp / (dps > 0 ? dps : 1);

                UnityEngine.Debug.Log($"{i,-5} {NumberFormatter.Format(hp),-14} " +
                          $"{NumberFormatter.Format(rw),-14} " +
                          $"{NumberFormatter.Format(cd),-14} " +
                          $"{NumberFormatter.FormatDps(td),-14} " +
                          $"{NumberFormatter.FormatDps(dps),-14} " +
                          $"{ttk:F1}s");
            }
        }
    }
}
#endif
