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
    public static partial class Loc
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


            // Bölüm 3c: Mağaza
            { "shopT", "Mağaza" },
            { "restInfo", "Bakım yaptıkça yorulursun; partnerin çalışırken ve gece dinlenirsin. Dinlenmen 25'in altına düşerse partnerinin görevini kapamazsın ve puanların yarıya iner. Yükü paylaşan çift kazanır." },
            { "it_coffee", "Kahve" },
            { "it_coffee_d", "Dinlenmene +40 ekler." },
            { "it_sitter", "Bakıcı çağır" },
            { "it_sitter_d", "Şu an sırası sende olan görevi senin yerine yapar. Yorulmazsın ama puan da almazsın." },
            { "it_fz", "Zaman dondurma" },
            { "it_fz_d", "Açık görevlerin sayacını 2 saat durdurur." },
            { "it_heal", "Hızlı iyileştirme" },
            { "it_heal_d", "Doktoru beklemeden iyileştirir." },
            { "it_prem", "Premium çift aboneliği" },
            { "it_prem_d", "Reklamsız, her gün 1 bedava kahve, tüm temalar, ikinci çocuk, fotoğraf albümü." },
            { "it_hire", "Bakıcı (bugün)" },
            { "it_unl", "2 gün sınırsız enerji" },
            { "watch", "Video izle ({n} hak)" },
            { "buy", "Satın al · {p}" },
            { "soonBtn", "Yakında" },
            { "ad", "Reklam" },
            { "adS", "Ödül {n} sn sonra" },
            { "adP", "Video bitene kadar oyun duraklatıldı" },
            { "demo", "Demo: ücret alınmaz." },
            { "useF", "Dondur ({n})" },
            { "frozen", "Donduruldu: {m} dk" },
            { "nFreeze", "{name} zamanı 2 saat dondurdu" },
            { "nReward", "Ödül alındı: {item}" },
            { "unlT", "2 gün sınırsız enerji" },
            { "unlS", "1 dakikalık video izle, 2 gün boyunca hiç yorulma. Kahveye gerek yok!" },
            { "unlV", "1 dk video izle" },
            { "unlNo", "Şimdi değil" },
            { "unlOn", "Sınırsız enerji · {t}'a kadar" },
            { "nUnl", "{name} 2 gün sınırsız enerji aldı" },
            { "napT", "Uyuyakaldın" },
            { "napS", "Dinlenmen bitti. {m} dk sonra uyanacaksın; bu sürede görevlerin partnerine kalabilir." },
            { "napWake", "Kahveyle hemen uyan" },
            { "hireV", "Bakıcı tut · 30 sn video" },

            // Bölüm 3d: Arkadaşlar
            { "frT", "Arkadaş aileler" },
            { "frCodeS", "Bu kodu arkadaş ailelerle paylaşın, siz de onların kodunu ekleyin." },
            { "frShare", "Kodu paylaş" },
            { "frAddL", "Arkadaş aile ekle" },
            { "frAddPh", "Ailenin kodu (ör. K7M-42Q)" },
            { "frAdd", "Ekle" },
            { "frDemo", "Örnek aile ekle (demo)" },
            { "frKid", "{kid} · {age} yaş" },
            { "frPend", "İstek gönderildi, onay bekleniyor" },
            { "frSleeps", "{n} kez yatıya kaldılar" },
            { "frRm", "Kaldır" },
            { "frNone", "Henüz arkadaş aileniz yok." },
            { "frInfo", "Arkadaş ailelerin çocukları {baby}'i yatıya davet edebilir, onların çocukları da size gelebilir. {baby} sınıftan başka arkadaşlarında da kalmaya devam eder." },
            { "nFrReq", "{name}, {fam} ailesine arkadaşlık isteği gönderdi" },
            { "nFrOk", "{fam} ailesi arkadaşlık isteğinizi kabul etti" },

            // Bölüm 4: Mini oyunlar (JS: CGL)
            { "cg_close", "Kapat" },
            { "cg_quick", "Hızlıca yap" },
            { "cg_great", "Harika!" },
            { "cg_ok2", "İyi iş!" },
            { "cg_ok1", "Oldu sayılır" },
            { "cg_bonus", "+{n} puan" },
            { "cg_pT", "Oyun zamanı" },
            { "cg_p1", "Göbeğini gıdıkla: parmağını göbeğinde sağa sola gezdir" },
            { "cg_p1b", "Devam! Göbeğini gıdıkla" },
            { "cg_p2", "Şimdi minik ayaklarını gıdıkla! Ayaklara dokun" },
            { "cg_pOver", "Yeter! Biraz nefes" },
            { "cg_pWait", "Dur, {baby} nefesleniyor… bekle" },
            { "cg_pTooMuch", "Çok fazla oldu!" },
            { "cg_pGig", "Hihi!" },
            { "cg_fT", "Mama zamanı" },
            { "cg_f1", "Biberonu sağa sola salla, topaklar erisin" },
            { "cg_f1b", "Telefonu da sallayabilirsin" },
            { "cg_f2", "Sıcaklık yeşil bölgedeyken dokun!" },
            { "cg_fHot", "Çok sıcak!" },
            { "cg_fCold", "Çok soğuk!" },
            { "cg_fGood", "Tam kıvamında!" },
            { "cg_fSwat", "Şişeye vurdu!" },
            { "cg_f3", "{baby} kollarını sallıyor, başını çeviriyor! Kol kalkınca biberonu çek, ağzını takip et" },
            { "cg_fLost", "Kaçırdın!" },
            { "cg_f4", "Gazını çıkar: halka küçülünce tam ortada dokun" },
            { "cg_fBurp", "Gıııık!" },
            { "cg_fTap", "Pat!" },
            { "cg_bSay1", "Acıktım!" },
            { "cg_bSay2", "Mmm" },
            { "cg_dT", "Bez değiştir" },
            { "cg_d0", "Islak mendille temizle" },
            { "cg_d1", "Bezin ön kısmını yukarı kaydır" },
            { "cg_d2", "Sol bandı sağa çekip yapıştır" },
            { "cg_d3", "Sağ bandı sola çekip yapıştır" },
            { "cg_dKick", "Hop! Tekme attı. Bacaklar durunca dene" },
            { "cg_bT", "Banyo zamanı" },
            { "cg_b1", "Saçını köpükle. Gözlerine kaçırma!" },
            { "cg_b2", "Şimdi durula. Gözlerden uzak tut" },
            { "cg_b3", "Mis gibi oldu!" },
            { "cg_bEye", "Gözüne kaçtı!" },
            { "cg_bDuck", "Vak vak!" },
            { "cg_cgMiss", "Hata: {n}" },

            // Duş (okul çağı, JS: cgShower)
            { "cg_sT", "Duş zamanı" },
            { "cg_s1", "{baby} kendi başına yıkanıyor. Havluyu perdeye uzat" },
            { "cg_s2", "Ne giysin? Saate uygun kıyafeti seç" },
            { "cg_s3", "Saçını kurut: fön makinesini ıslak yerlerde gezdir, yüzüne tutma" },
            { "cg_kSay1", "Havlu verir misin?" },
            { "cg_kSay2", "Ne giyeyim?" },
            { "cg_sOk", "Teşekkürler!" },
            { "cg_sNo", "Şimdi bunu giyemem ki" },
            { "cg_sHot", "Ay, sıcak! Yüzüme tutma" },
            { "cg_cPj", "Pijama" },
            { "cg_cOut", "Günlük kıyafet" },
            { "cg_cSwim", "Mayo" },
            // İlk açılış rehberi (JS: tutSteps / CT("h1") ...)
            { "cg_h1", "Hoş geldin" },
            { "cg_u1", "Burada {baby}'e partnerinle sırayla bakıyorsunuz. Sana ekranı parça parça göstereceğim." },
            { "cg_h2", "Kamera" },
            { "cg_u2", "Bu {baby}'in odasındaki kamera. {baby} ağlıyor mu, uyuyor mu, oynuyor mu, buradan görürsün." },
            { "cg_h3", "Mutluluk" },
            { "cg_u3", "{baby}'in ne kadar mutlu olduğunu gösterir. Görevleri geç yaparsan düşer." },
            { "cg_h4", "Tokluk, uyku, hijyen" },
            { "cg_u4", "Bu kutular %50'nin altına düşünce üstünde buton çıkar. Dokununca mini oyun açılır: biberonu sallarsın, bezi katlarsın, saçını köpüklersin." },
            { "cg_h5", "Dinlenme" },
            { "cg_u5", "Bakım yaptıkça yorulursun. Sıfıra inerse uyuklarsın ve partnerin işleri devralır." },
            { "cg_h6", "Görevler" },
            { "cg_u6", "Sıradaki görevler burada. Sıra sendeyse 'Yap' butonu çıkar. Partnerin 30 dakika gecikirse onun yerine yapıp puanı kapabilirsin." },
            { "cg_h7", "Dondur" },
            { "cg_u7", "İşin varsa oyunu kısa süre durdurur. Hakkın sınırlı, sayısı parantezde." },
            { "cg_h8", "Mağaza" },
            { "cg_u8", "Kahve, bakıcı ve diğer yardımlar burada." },
            { "cg_h9", "Arkadaşlar" },
            { "cg_u9", "Arkadaş aileleri ekle; çocuğunuzu birbirinize emanet edin, yatıya gidin." },
            { "cg_h10", "Mesajlar" },
            { "cg_u10", "Partnerinle buradan yazışırsın. Yeni mesaj gelince kırmızı nokta çıkar." },
            { "cg_h11", "Hazırsın" },
            { "cg_u11", "Hepsi bu kadar! Bu rehberi Ayarlar'daki Rehber butonuyla tekrar açabilirsin. İyi eğlenceler" },
            { "cg_tap", "Burası" },
            { "cg_tutSkip", "Geç" },
            { "cg_tutNext", "İleri" },
            { "cg_tutDone", "Başla" },
            { "cg_tutAgain", "Rehber" },
            // Bölüm 3b: Kurulum ekranı
            { "setupT", "Bebeğinizi hazırlayın" },
            { "playL", "Nasıl oynayacaksın?" },
            { "playSolo", "Tek başıma" },
            { "playDuo", "Partnerimle" },
            { "soloInfo", "Tek ebeveyn olarak tüm görevler ve kararlar sende. Sen işteyken bakıcı ücretsiz bakar." },
            { "pairL", "Partnerinle bağlan" },
            { "pairOk", "{a} ve {b} aynı oyunda" },
            { "famCode", "Aile kodunuz" },
            { "pairNew", "Yeni aile kur" },
            { "pairJoin", "Davete katıl" },
            { "shareLink", "Davet linkini paylaş" },
            { "copied", "Link kopyalandı" },
            { "pairDemo", "Partner katıldı (demo)" },
            { "pairWait", "Partnerin uygulamayı açıp “Davete katıl”a dokunsun ve bu kodu girsin ya da linke tıklasın." },
            { "joinPh", "Partnerinin kodu" },
            { "joinBtn", "Katıl" },
            { "joinBad", "Kod 6 karakter olmalı" },
            { "babyName", "Bebeğin adı" },
            { "gender", "Cinsiyet" },
            { "g_f", "Kız" },
            { "g_m", "Erkek" },
            { "g_s", "Sürpriz" },
            { "themeL", "Oda teması" },
            { "th_bulut", "Bulut" },
            { "th_orman", "Orman" },
            { "th_seftali", "Şeftali" },
            { "partnerL", "Partnerin" },
            { "roleL", "Çocuk sana nasıl seslensin?" },
            { "role_m", "Anne" },
            { "role_f", "Baba" },
            { "role_n", "İsmimle" },
            { "skinL", "Ten rengi" },
            { "hairL", "Saç rengi, boyu ve şekli" },
            { "hl_0", "Kısa" },
            { "hl_1", "Uzun" },
            { "hl_2", "Topuz" },
            { "hc_0", "Düz" },
            { "hc_1", "Kıvırcık" },
            { "soloLook", "Bebeğin ten rengi sana benzer; saç rengi ve şekli büyüdükçe değişebilir." },
            { "lookInfo", "Bebeğin ten rengi ikinizin karışımı olur. Saç rengi ve şekli rastgele birinizden gelir ve büyüdükçe değişebilir: sarı saç koyulaşabilir, kıvırcık düzleşebilir." },
            { "save", "Kaydet" },
            { "start", "Başla" },
            { "pairNeed", "Önce partnerinle bağlan" },
            { "helperN", "Bakıcı" },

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

            // Bölüm 3: ana ekran (web oyunundaki metinlerin emojisiz hali)
            { "tt_happy", "{baby} uyanık" }, { "tt_fussy", "{baby} huzursuz" }, { "tt_cry", "{baby} ağlıyor" },
            { "tt_sick", "{baby} hasta" }, { "tt_sleep", "{baby} uyuyor" },
            { "ch_happy", "Sakin" }, { "ch_fussy", "Huzursuz" }, { "ch_cry", "Ağlıyor" },
            { "ch_sick", "Hasta" }, { "ch_sleep", "Uykuda" },
            { "eyeHome", "Yanındasın" },
            { "roomBaby", "Bebek odası · {t}°C" },
            { "dayN", "Gün {n}" },
            { "u_setup", "Kurulum" }, { "u_solo", "Tek kişi" }, { "u_duo", "İki kişi" },
            // Mikrofonu ilk açışta gösterilen not (iPhone/Android izin penceresinden önce)
            { "micWhy", "Söylediğin kelimeyi duymak için telefon şimdi mikrofon izni isteyecek." },
            { "happyL", "Mutluluk" }, { "restL", "Dinlenme" }, { "hunL", "Tokluk" }, { "slpL", "Uyku" },
            { "hygL", "Hijyen" }, { "pts", "puan" }, { "growL", "Doğum gününe" }, { "dLeft", "{n} gün" },
            { "bondB", "{baby} ile bağın" },
            { "slp_0", "çok uykulu" }, { "slp_1", "uykulu" }, { "slp_2", "dinç" }, { "slp_z", "uyuyor" },
            { "sa_feed", "Besle" }, { "sa_sleep", "Uyut" }, { "sa_bath", "Banyo yaptır" },
            { "tasks", "Görevler" }, { "recent", "Son olaylar" }, { "empty", "Henüz olay yok" },
            { "next", "Sıradaki: {name} · {time}" }, { "you", "sen" }, { "locked", "2. doğum gününde açılır" },
            { "yours", "Sıra sende · {m} dk bekliyor" }, { "late", "Geç kaldın: puan yarıya düştü" },
            { "late2", "60 dk geçti: puan yok" }, { "tiredPts", "Yorgunsun: puanın yarıya iner" },
            { "wait", "Sıra {name} için · {m} dk sonra kapabilirsin" },
            { "canSteal", "{name} yetişemedi, kapabilirsin" }, { "costR", "−{n} dinlenme" },
            { "tired", "Çok yorgunsun, kapamazsın" }, { "miss", "Üst üste kaçan: {n}/3" },
            { "do", "Yap +{p}" }, { "steal", "Kap +{p}" }, { "remind", "Hatırlat" }, { "reminded", "Hatırlatıldı" },
            { "popT", "Sıra sende!" }, { "popFast", "Şimdi yaparsan tam puan alırsın" }, { "later", "Sonra" },
            { "sickCard", "{baby} hasta. İkiniz de doktora götür butonuna basınca iyileşir." },
            { "sickSolo", "{baby} hasta. Doktora götürünce iyileşir." },
            { "docBtn", "Doktora götür" }, { "docWait", "Partnerin bekleniyor" },
            { "settleT", "{baby} uykuya dalıyor" }, { "settleS", "Ninni söyle ya da masal oku, daha çabuk dalsın." },
            { "lull", "Ninni" }, { "storyB", "Masal oku" }, { "lullDid", "Mışıl mışıl dalıyor" },
            { "bdSoon", "{baby} yarın {n} yaşına giriyor!" },
            { "giftNeed", "Hediye almayı unutma. Unutursan ilişkiniz ciddi zarar görür." },
            { "giftReady", "Hediyen hazır: {g}" }, { "giftCost", "{g} · {p} puan" },
            { "giftPartnerOk", "{name} hediyesini aldı" }, { "giftPartnerNo", "{name} henüz hediye almadı" },
            { "meT", "Kendine zaman ayır" },
            { "meS", "1 saat boyunca görevlerini {name} devralır. Dinlenmen hızla dolar, dönünce mutluluğun {baby}'e de yansır. Günde 1 kez." },
            { "meB", "1 saat ayır" }, { "meUsed", "Bugünlük kullandın" }, { "meNo", "Şu an olmaz, {name} müsait değil" },
            { "meOn", "Kendine zaman: {t}'e kadar. Dinlenmen hızla doluyor." },
            { "workT", "Bugün kaç saat çalışıyorsun?" }, { "workS", "Gerçek iş saatin dinlenmeni düşürür: saat başı −7." },
            { "wsL", "İşe başlama saati" }, { "whL", "Kaç saat?" },
            { "atWork", "İştesin · {a}–{b}" }, { "workToday", "Bugün iş: {a}–{b}" },
            { "handInfo", "Sen işteyken sıradaki görevlerin partnerine geçer. İkiniz aynı anda çalışırsanız bakıcı tutabilirsiniz." },
            { "bothWork", "İkiniz de {a}–{b} arası işte. Bakıcı tutmazsanız görevler size gelmeye devam eder." },
            { "sitOn", "Bakıcı bugün {a}–{b} arası {baby}'e bakıyor. Puan vermez, ara sıra hata yapabilir." },
            { "soloSit", "Sen işteyken ({a}–{b}) bakıcı {baby}'e bakıyor. Puan vermez, ara sıra hata yapabilir." },
            { "hireB", "Bakıcı tut" },
            { "tabCare", "Bakım" }, { "tabShop", "Mağaza" }, { "tabFr", "Arkadaşlar" }, { "tabMsg", "Mesajlar" },
            { "msgPh", "Mesaj yaz…" }, { "msgSend", "Gönder" }, { "msgEmpty", "Henüz mesaj yok. Partnerine bir şey yaz." },
            { "soon", "Bu bölüm yakında Unity'ye taşınacak." },
        };

        // Anahtarın metnini verir. Yoksa anahtarın kendisini döner (JS'teki gibi).
        public static string Get(string key)
        {
            // Oyuncunun kendi yazdığı kurs adı (JS: applyCustom)
            if (Custom != "")
            {
                if (key == "c_custom" || key == "i_custom") return Custom;
                if (key == "sh_custom") return Custom + Get("shSuf");
            }
            // Seçili dilde varsa onu, yoksa Türkçesini ver
            if (Lang == "en" && en.TryGetValue(key, out var e)) return e;
            if (Lang == "de" && de.TryGetValue(key, out var g)) return g;
            return tr.TryGetValue(key, out var s) ? s : key;
        }

        // ---------------------------------------------------------------
        // Dil: "tr", "en" ya da "de" (JS: lang). Ayarlar'dan değişir,
        // telefon kapanıp açılınca da hatırlanır.
        // ---------------------------------------------------------------
        public static string Lang = "tr";
        public static readonly string[] Langs = { "tr", "en", "de" };

        public static void SetLang(string lang)
        {
            Lang = lang == "en" || lang == "de" ? lang : "tr";
        }

        // Konuşma tanıma için dil kodu
        public static string SpeechLocale => Lang == "en" ? "en-US" : Lang == "de" ? "de-DE" : "tr-TR";

        // Dile göre değişen listeler
        public static EvText[] Ev => Lang == "en" ? EvEn : Lang == "de" ? EvDe : EvTr;
        public static string[] Kids => Lang == "en" ? KidsEn : Lang == "de" ? KidsDe : KidsTr;
        public static string[] Story => Lang == "en" ? StoryEn : Lang == "de" ? StoryDe : StoryTr;
        public static string[] Words => Lang == "en" ? WordsEn : Lang == "de" ? WordsDe : WordsTr;
        public static Dictionary<string, string[][]> QuestionBank => Lang == "en" ? QuestionBankEn : Lang == "de" ? QuestionBankDe : QuestionBankTr;

        // Kendi yazılan kursun adı. GameRules kurs eklenince ve oyun açılınca doldurur.
        public static string Custom = "";

        // Anahtarın metnini verir ve {isim} yerlerine değer koyar.
        // Kullanımı: Loc.T("next", ("name", "Ecem"), ("time", "08:30"))
        // ("name", "Ecem") bir "tuple": iki değeri tek paket olarak taşır.
        public static string T(string key, params (string name, object value)[] values)
        {
            string s = Get(key);
            foreach (var v in values) s = s.Replace("{" + v.name + "}", v.value?.ToString() ?? "");
            return s;
        }

        // Bir bildirimi okunur cümleye çevirir: {task}, {name}, {baby} ... yerine değer koyar
        public static string Format(Notification e, GameState s)
        {
            string text = Get(e.key);
            // Okul bildirimlerindeki değişkenler. item/sub/m dil anahtarıdır, çevrilir.
            if (e.v != null && e.v.Count > 0)
            {
                string item = e.Var("item");
                foreach (var x in e.v)
                {
                    string val = x.val ?? "";
                    if (x.k == "item" || x.k == "sub" || x.k == "m") val = val == "" ? "" : Get(val);
                    text = text.Replace("{" + x.k + "}", val);
                }
                if (item != null) text = text.Replace("{sub}", Get(item));
            }
            text = text.Replace("{task}", Get("t_" + e.task));
            text = text.Replace("{baby}", s.babyName);
            if (e.from >= 0) text = text.Replace("{name}", s.Parent((ParentId)e.from).name);
            text = text.Replace("{n}", e.n.ToString());
            text = text.Replace("{w}", e.n >= 0 && e.n < Loc.Words.Length ? Loc.Words[e.n] : "");
            text = text.Replace("{m}", Get("sm_" + e.task));
            text = text.Replace("{txt}", e.text ?? "");
            text = text.Replace("{fam}", e.text ?? "");
            text = text.Replace("{item}", Get(e.text ?? ""));
            return text;
        }
    }
}
