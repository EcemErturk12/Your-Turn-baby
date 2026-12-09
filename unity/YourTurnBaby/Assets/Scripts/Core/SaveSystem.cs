// ============================================================================
// SaveSystem.cs  -  Oyunu kaydet ve yükle
// ----------------------------------------------------------------------------
// Web oyunundaki karşılığı: save() ve load(), localStorage ile.
//
// Unity'de dosyayı Application.persistentDataPath klasörüne yazıyoruz.
// Bu klasör her cihazda uygulamaya özel ve kalıcıdır (Android'de de).
// Bilgisayarında nerede olduğunu görmek için Console'daki "Kayıt yeri" satırına bak.
//
// JsonUtility: Unity'nin hazır JSON aracı. [Serializable] sınıfları çevirir.
// ============================================================================
using System.IO;
using UnityEngine;

namespace YourTurnBaby.Core
{
    public static class SaveSystem
    {
        const int CurrentVersion = 1;
        static string FilePath => Path.Combine(Application.persistentDataPath, "kayit.json");

        public static void Save(GameState s)
        {
            s.version = CurrentVersion;
            string json = JsonUtility.ToJson(s, true); // true = okunaklı biçim
            File.WriteAllText(FilePath, json);
        }

        // Kayıt varsa ve sürümü uyuyorsa onu döner, yoksa null
        public static GameState Load()
        {
            Debug.Log("Kayıt yeri: " + FilePath);
            if (!File.Exists(FilePath)) return null;
            try
            {
                var s = JsonUtility.FromJson<GameState>(File.ReadAllText(FilePath));
                if (s == null || s.version != CurrentVersion) return null;
                return s;
            }
            catch (System.Exception ex)
            {
                // Dosya bozuksa oyun çökmesin, yeni oyun başlasın
                Debug.LogWarning("Kayıt okunamadı: " + ex.Message);
                return null;
            }
        }

        public static void Delete()
        {
            if (File.Exists(FilePath)) File.Delete(FilePath);
        }
    }
}
