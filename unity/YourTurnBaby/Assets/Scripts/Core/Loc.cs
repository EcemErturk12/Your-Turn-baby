// ============================================================================
// Loc.cs  -  Metinler (şimdilik sadece Türkçe)
// ----------------------------------------------------------------------------
// Web oyunundaki karşılığı: L={tr:{...},en:{...},de:{...}} ve T(key, values).
// Metinler web oyunundan birebir kopyalandı.
//
// İleride bunun yerine Unity'nin Localization paketine geçeceğiz (Adım 10).
// O zamana kadar bu basit sözlük yeterli.
//
// Dictionary<string,string>: anahtar -> değer tablosu. JS'teki { a: "b" } nesnesi gibi.
// ============================================================================
using System.Collections.Generic;

namespace YourTurnBaby.Core
{
    public static class Loc
    {
        static readonly Dictionary<string, string> tr = new Dictionary<string, string>
        {
            { "t_feed", "Besleme" },
            { "t_diaper", "Bez değiştirme" },
            { "t_sleep", "Uyutma" },
            { "t_play", "Oyun ve sevme" },
            { "t_talk", "Konuşma öğret" },
            { "t_bath", "Banyo" },

            { "nOpen", "{task}: sıra sende" },
            { "nWarn", "{task}: 10 dk kaldı, sonra {name} kapabilir" },
            { "nSteal", "{task}: {name} yetişemedi, artık sen de yapabilirsin" },
            { "nStolen", "{name} senin {task} görevini kaptı" },
            { "nHandOver", "{name} işte, {task} sana geçti" },
            { "nSick", "{baby} hastalandı! İkiniz de doktora götürmelisiniz" },
            { "nLearn", "{baby} yeni kelime öğrendi: {w}" },
            { "nBday", "{baby} {n} yaşına girdi! Mutlu yıllar" },
            { "nUnlock", "Konuşma öğretme açıldı" },
            { "nFeedX", "{name} bebeği besledi" },
            { "nSleepX", "{name} bebeği uyuttu" },
            { "nHyg", "{baby} kirlendi, banyo zamanı" },
            { "nBath", "{name} banyo yaptırdı" },
            { "nMeGo", "{name} kendine 1 saat ayırdı, görevler sende" },
            { "nMeBack", "{name} dinlenmiş döndü, {baby} de mutlu" },
            { "nNap", "{name} uyuyakaldı, görevler sana kalabilir" },
            { "nWoke", "{name} uyandı" },
            { "nSitDid", "Bakıcı yaptı: {task}" },
            { "nSitMiss", "Bakıcı hata yaptı: {m}" },
            { "sm_feed", "mamayı geç verdi" },
            { "sm_diaper", "bezi ters bağlamış" },
            { "sm_sleep", "uyuturken telefona dalmış" },
            { "sm_play", "oyun yerine TV açmış" },
            { "youL", "Sen" },

            // Bölüm 2
            { "nCured", "{baby} iyileşti" },
            { "nLull", "{name} ninni söyledi" },
            { "nStory", "{name} masal okudu" },
            { "nRemind", "{name} hatırlatıyor: {task}" },
            { "nBdTom", "Yarın {baby}'in doğum günü! Hediyeni almayı unutma" },
            { "nForgotBd", "Doğum günü hediyesini unuttun! Bağ -30, puan -20" },
            { "nLove", "{baby} hediyene bayıldı: {item}! Bağ +20" },
            { "nMeh", "{baby} hediyeyi pek sevmedi: {item}. Bağ +2" },
            { "nGiftB", "{name} doğum günü hediyesini aldı" },
            { "nWork", "{name} bugün {n} saat çalışıyor" },
            { "nHired", "{name} bugün için bakıcı tuttu" },
            { "nMsg", "{name}: {txt}" },
            { "g_plush", "Peluş ayıcık" }, { "g_blocks", "Tahta bloklar" },
            { "g_picbook", "Resimli kitap" }, { "g_softball", "Yumuşak top" },
            { "g_musicbox", "Müzik kutusu" }, { "g_toycar", "Oyuncak araba" },
            { "g_mobile", "Yıldızlı dönence" }, { "g_crayons", "Boya kalemleri" },
            { "g_artset", "Resim seti" }, { "g_football", "Futbol topu" },
            { "g_puppy", "Peluş köpek" }, { "g_rccar", "Uzaktan kumandalı araba" },
            { "g_telescope", "Teleskop" }, { "g_keyboard", "Org" },
            { "g_puzzle", "Yapboz" }, { "g_storybooks", "Hikâye kitapları" },
            { "in_art", "Resim" }, { "in_animals", "Hayvanlar" }, { "in_puzzle", "Yapboz" },
            { "in_sport", "Spor" }, { "in_music", "Müzik" }, { "in_cars", "Arabalar" },
            { "in_space", "Uzay" }, { "in_books", "Kitaplar" },
        };

        // Anahtarın metnini verir. Yoksa anahtarın kendisini döner (JS'teki gibi).
        public static string Get(string key)
        {
            return tr.TryGetValue(key, out var s) ? s : key;
        }

        // Bir bildirimi okunur cümleye çevirir: {task}, {name}, {baby} ... yerine değer koyar
        public static string Format(Notification e, GameState s)
        {
            string text = Get(e.key);
            text = text.Replace("{task}", Get("t_" + e.task));
            text = text.Replace("{baby}", s.babyName);
            if (e.from >= 0) text = text.Replace("{name}", s.Parent((ParentId)e.from).name);
            text = text.Replace("{n}", e.n.ToString());
            text = text.Replace("{w}", e.n >= 0 && e.n < GameConstants.Words.Length ? GameConstants.Words[e.n] : "");
            text = text.Replace("{m}", Get("sm_" + e.task));
            text = text.Replace("{txt}", e.text ?? "");
            text = text.Replace("{item}", Get(e.text ?? ""));
            return text;
        }
    }
}
