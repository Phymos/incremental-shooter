// ─────────────────────────────────────────────────────────────────────────────
// SaveManager.cs  –  JSON Tabanlı Yerel Otomatik Kayıt & Yükleme Sistemi
// ─────────────────────────────────────────────────────────────────────────────
// Oyuncunun ekonomi durumunu (altın, seviyeler, prestige, istatistikler)
// Application.persistentDataPath altına JSON formatında güvenle kaydeder.
// Otomatik kayıt zamanlayıcısı ve uygulama kapanış koruması içerir.
// ─────────────────────────────────────────────────────────────────────────────

using System;
using System.IO;
using UnityEngine;
using IncrementalShooter.Core;

namespace IncrementalShooter.Persistence
{
    [DefaultExecutionOrder(-150)] // GameManager'dan önce veya eşzamanlı çalışabilmesi için
    public class SaveManager : MonoBehaviour
    {
        public static SaveManager Instance { get; private set; }

        [Header("── Otomatik Kayıt Ayarları ──")]
        [Tooltip("Otomatik kayıt aralığı (saniye).")]
        [SerializeField] private float _autoSaveInterval = 15f;

        [Tooltip("Oyundan çıkarken otomatik kaydetsin mi?")]
        [SerializeField] private bool _saveOnQuit = true;

        [Tooltip("Oyun duraklatıldığında (mobilde arka plana atılınca) kaydetsin mi?")]
        [SerializeField] private bool _saveOnPause = true;

        [Tooltip("Kayıt dosyasının adı.")]
        [SerializeField] private string _fileName = "save_data.json";

        // ── Olaylar ──
        public static event Action OnSaveCompleted;
        public static event Action OnLoadCompleted;

        private float _saveTimer;
        private string _saveFilePath;

        public string SaveFilePath => _saveFilePath;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            _saveFilePath = Path.Combine(Application.persistentDataPath, _fileName);
        }

        private void Start()
        {
            LoadGame();
        }

        private void Update()
        {
            _saveTimer += Time.deltaTime;
            if (_saveTimer >= _autoSaveInterval)
            {
                _saveTimer = 0f;
                SaveGame();
            }
        }

        private void OnApplicationQuit()
        {
            if (_saveOnQuit)
            {
                SaveGame();
            }
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus && _saveOnPause)
            {
                SaveGame();
            }
        }

        /// <summary>
        /// Mevcut oyun durumunu JSON dosyasına yazar.
        /// </summary>
        [ContextMenu("Şimdi Kaydet (Save)")]
        public void SaveGame()
        {
            if (GameManager.Instance == null || GameManager.Instance.EconomyState == null)
            {
                return;
            }

            try
            {
                string json = JsonUtility.ToJson(GameManager.Instance.EconomyState, true);
                
                // Atomik güvenli yazım: Önce geçici dosyaya yazıp sonra değiştirerek bozulmayı önler
                string tempPath = _saveFilePath + ".tmp";
                File.WriteAllText(tempPath, json);

                if (File.Exists(_saveFilePath))
                {
                    File.Delete(_saveFilePath);
                }

                File.Move(tempPath, _saveFilePath);

                OnSaveCompleted?.Invoke();
            }
            catch (Exception ex)
            {
                UnityEngine.Debug.LogError($"[SaveManager] Kayıt başarısız: {ex.Message}");
            }
        }

        /// <summary>
        /// Varsa JSON dosyasından durumu yükler, yoksa varsayılan durum oluşturur.
        /// </summary>
        [ContextMenu("Şimdi Yükle (Load)")]
        public void LoadGame()
        {
            if (GameManager.Instance == null) return;

            if (!File.Exists(_saveFilePath))
            {
                // İlk açılış: Varsayılan durum
                return;
            }

            try
            {
                string json = File.ReadAllText(_saveFilePath);
                EconomyState loadedState = JsonUtility.FromJson<EconomyState>(json);

                if (loadedState != null)
                {
                    GameManager.Instance.LoadState(loadedState);
                    OnLoadCompleted?.Invoke();
                }
            }
            catch (Exception ex)
            {
                UnityEngine.Debug.LogError($"[SaveManager] Yükleme başarısız, varsayılan durum kullanılacak: {ex.Message}");
            }
        }

        /// <summary>
        /// Kayıt dosyasını siler (Yeni Oyun testi için).
        /// </summary>
        [ContextMenu("Kayıt Dosyasını Sil (Reset)")]
        public void DeleteSaveFile()
        {
            if (File.Exists(_saveFilePath))
            {
                File.Delete(_saveFilePath);
                UnityEngine.Debug.Log($"[SaveManager] Kayıt dosyası silindi: {_saveFilePath}");
            }
        }

        /// <summary>
        /// Dosya gezgininde kayıt klasörünü açar (Test kolaylığı).
        /// </summary>
        [ContextMenu("Kayıt Klasörünü Aç")]
        public void OpenSaveDirectory()
        {
            string dir = Application.persistentDataPath;
            if (Directory.Exists(dir))
            {
                Application.OpenURL(dir);
            }
        }
    }
}
