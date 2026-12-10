// ============================================================================
// SetupSystem.cs  -  İlk açılış / Ayarlar ekranının kuralları
// ----------------------------------------------------------------------------
// Web oyunundaki karşılığı: openSetup() ile "draft" oluşturma ve
// "Başla" (id="go") butonuna basınca çalışan kod.
//
// Mantık:
// 1. Ekran açılınca oyunun şu anki ayarlarından bir TASLAK (SetupDraft) kopyalanır.
// 2. Oyuncu butonlara bastıkça sadece taslak değişir, oyun değişmez.
// 3. "Başla" ya da "Kaydet"e basınca ApplySetup taslağı oyuna yazar.
// Böylece oyuncu vazgeçerse oyun bozulmaz.
// ============================================================================
using YourTurnBaby.Core;

namespace YourTurnBaby.Core
{
    // Kurulum ekranının taslağı (JS: draft)
    public class SetupDraft
    {
        public bool solo;
        public string pairMode = "new";  // "new" = yeni aile kur, "join" = davete katıl  (JS: pm)
        public bool copied;              // davet linki kopyalandı mı
        public bool joinError;           // girilen kod hatalı mı (JS: perr)
        public string joinCode = "";
        public string baby;
        public string gender;
        public string theme;
        public string nameA, nameB;
        public Look lookA, lookB;
        public bool sep;                 // aile durumu: true = ayrı (sadece oyun başladıktan sonra, iki kişide)

        public Look LookOf(ParentId p) => p == ParentId.A ? lookA : lookB;
    }

    public partial class GameRules
    {
        // Ekran açılınca çağrılır (JS: openSetup)
        public SetupDraft NewDraft()
        {
            return new SetupDraft
            {
                solo = S.solo,
                baby = S.babyName,
                gender = S.gender,
                theme = S.theme,
                nameA = S.parentA.name,
                nameB = S.solo ? "Partner" : S.parentB.name,
                lookA = S.parentA.look.Copy(),
                lookB = S.parentB.look.Copy(),
                sep = Apart(),
            };
        }

        // Saç boyu ya da kıvırcık seçilince saç şeklini (hs) güncelle
        public static void SetHair(Look l, int? len, int? curl)
        {
            int hs = l.hs;
            int newLen = len ?? GameConstants.HairLen[hs];
            int newCurl = curl ?? GameConstants.HairCurl[hs];
            l.hs = GameConstants.HairOf[newLen, newCurl];
        }

        // Davete katıl: kod 6 karakter olmalı (tire ve boşluklar sayılmaz)
        public bool JoinFamily(string code)
        {
            var clean = "";
            foreach (var ch in (code ?? "").ToUpperInvariant())
                if (char.IsLetterOrDigit(ch)) clean += ch;
            if (clean.Length != 6) return false;
            S.famCode = clean.Substring(0, 3) + "-" + clean.Substring(3);
            S.paired = true;
            return true;
        }

        // Partner katıldı (demo). Gerçek eşleşme sunucu gelince yapılacak.
        public void PairDemo() => S.paired = true;

        // "Başla" butonu açık mı? Tek başına ya da partner bağlıysa evet.
        public bool CanStart(SetupDraft d) => d.solo || S.paired;

        // Taslağı oyuna yaz (JS: id="go" tıklaması)
        public void ApplySetup(SetupDraft d)
        {
            S.babyName = string.IsNullOrWhiteSpace(d.baby) ? "Minik" : d.baby.Trim();
            S.gender = d.gender;
            S.theme = d.theme;
            S.parentA.name = string.IsNullOrWhiteSpace(d.nameA) ? "A" : d.nameA.Trim();
            S.parentB.name = string.IsNullOrWhiteSpace(d.nameB) ? "B" : d.nameB.Trim();
            S.parentA.look = d.lookA.Copy();
            S.parentB.look = d.lookB.Copy();
            if (d.solo)
            {
                // Tek başına oynarken B "Bakıcı" olur ve görünüşü A'nınkini kopyalar
                S.parentB.name = Loc.Get("helperN");
                S.parentB.look = d.lookA.Copy();
            }
            SetSolo(d.solo);
            // Oyun zaten başlamışsa ve iki kişiyseniz "Aile durumu" seçimi uygulanır
            if (S.started && !S.solo) ApplySep(d.sep);
            S.started = true;
        }
    }
}
