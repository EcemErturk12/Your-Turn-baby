// ============================================================================
// GameState.cs  -  Oyunun tüm durumu (kaydedilen her şey)
// ----------------------------------------------------------------------------
// Web oyunundaki karşılığı: tek büyük "S" nesnesi ve onu kuran fresh().
//
// Bu dosyada SADECE veri var, kural yok. Kurallar GameRules.cs içinde.
// Böyle ayırmak şunu sağlar: kaydetmek kolay (sadece veriyi yazarsın),
// kuralları değiştirince kayıt dosyası bozulmaz.
//
// [System.Serializable] etiketi Unity'ye "bu sınıfı JSON'a çevirebilirsin
// ve Inspector'da gösterebilirsin" der. Kaydetmek için şart.
//
// JS'te bir değer "null" olabiliyordu (örn. görev açık değilse open=null).
// Unity'nin JSON aracı null sayıları sevmez, bu yüzden ayrı bir bool
// (isOpen) ya da -1 gibi "yok" anlamına gelen bir değer kullanıyoruz.
// ============================================================================
using System;
using System.Collections.Generic;

namespace YourTurnBaby.Core
{
    // İki ebeveyn. Enum, sabit seçeneklerden birini tutan tiptir.
    public enum ParentId { A, B }

    [Serializable]
    public class Notification
    {
        public string key;      // dil dosyasındaki anahtar, örn. "nOpen"
        public string task;     // ilgili görev, yoksa boş
        public int from = -1;   // kimden geldi: 0 = A, 1 = B, -1 = yok
        public int n;           // ek sayı (yaş, kelime sırası, saat vb.)
        public string text;     // ek metin (mesaj, hediye adı vb.)
        public float at;        // oyun dakikası
        // Okul döneminde bildirimlerde daha çok bilgi var ({item}, {fr}, {fam}, {back}...).
        // Sözlük JSON'a kaydedilemediği için anahtar/değer çiftlerini liste olarak tutuyoruz.
        public List<NVar> v = new List<NVar>();

        public string Var(string key)
        {
            if (v != null) foreach (var x in v) if (x.k == key) return x.val;
            return null;
        }
    }

    // Bildirimdeki tek bir değişken, ör. k="fr", val="Ela"
    [Serializable]
    public class NVar
    {
        public string k, val;
    }

    // Ebeveynin görünüşü (JS: look = {r, sk, hc, hs})
    [Serializable]
    public class Look
    {
        public string r = "n"; // çocuk nasıl seslensin: m = Anne, f = Baba, n = ismiyle
        public int sk;         // ten rengi (GameConstants.Skin sırası)
        public int hc;         // saç rengi (GameConstants.Hair sırası)
        public int hs;         // saç şekli 0-5 (boy + düz/kıvırcık, bkz. GameConstants.HairLen)

        public Look Copy() => (Look)MemberwiseClone();
    }

    // Arkadaş aile (JS: S.friends[] öğesi)
    [Serializable]
    public class FriendFamily
    {
        public string id;       // ailenin kodu, ör. "K7M-42Q"
        public string a, b;     // ebeveynlerin adları
        public string kid;      // çocuğun adı
        public int age;         // çocuğun yaşı
        public Look look = new Look();
        public int sleepovers;  // kaç kez yatıya kaldılar (JS: n)
        public float pendUntil; // 0 değilse istek bekliyor, bu dakikada kabul edilir (JS: pend)
        public float fav;       // ne kadar iyilik borcu var: yardım edince +, rica edince - (JS: fav)

        public string FamilyName => a + " & " + b; // JS: famN
    }

    [Serializable]
    public class ParentState
    {
        public string name;
        public Look look = new Look();
        public int pts;               // puan
        public float rest = 100;      // dinlenmişlik 0-100
        public float napUntil;        // uyuyakaldıysa ne zamana kadar (0 = uyumuyor)  JS: nap
        public float bond = 70;       // çocukla bağ 0-100 (okulda her gün biraz düşer)
        public bool lowBond;          // "aranız açılıyor" bildirimi gitti mi (JS: lowN)
        public int qtDay = -1;        // en son hangi gün birlikte vakit geçirdi (JS: qt)
        public float lullAt = -100000; // en son ne zaman ninni/masal (JS: lull)
        public int workDay = -1;      // hangi gün çalışıyor (JS: wd)
        public float workHours;       // kaç saat (JS: wh)
        public float workStart = 9;   // kaçta başlıyor (JS: ws)
        public float meUntil;         // "kendime zaman" bitişi (JS: me)
        public int meDay = -1;        // en son hangi gün kendine zaman aldı
        public float unlimitedUntil;  // satın alınan sınırsız enerji (JS: unl)
        public bool lowEpisode;       // yorgunluk dönemi başladı mı (JS: lowEp)
        public int chatRead;          // kaç mesajı okudu (JS: rd)
        public int freezes = 1;       // elindeki "zaman dondurma" hakkı (JS: frz)
        public int adDay = -1;        // en son hangi gün reklam izledi (JS: vd)
        public int adCount;           // o gün kaç reklam izledi, günde 3 hak (JS: vn)
        public float offerUnlUntil;   // "2 gün sınırsız enerji" teklifi ne zamana kadar açık (JS: offU)
        public List<Notification> inbox = new List<Notification>();
    }

    [Serializable]
    public class TaskState
    {
        public string id;
        public ParentId owner;       // sıra kimde
        public bool isOpen;          // şu an bekleyen bir görev var mı (JS: open!==null)
        public float openFor;        // kaç dakikadır açık (JS: open)
        public float nextAt = -1;    // ne zaman tekrar açılacak, -1 = henüz planlanmadı
        public int misses;           // üst üste kaçırma (3 olursa bebek hastalanır)
        public int missCount;        // bu açılışta kaç kez kaçırıldı (JS: mc)
        public bool warned;          // uyarı gönderildi mi
        public bool stealNotified;   // partnere "kapabilirsin" dendi mi
        public float sitterAt;       // bakıcı ne zaman yapacak (JS: sitAt)
        public bool reminded;        // partner bu görevi hatırlattı mı (JS: rem)
    }

    // Doğum günü hediyesi seçimi. Doğum gününden 1 gün önce açılır. (JS: S.gift)
    [Serializable]
    public class GiftState
    {
        public bool active;                 // şu an hediye seçimi var mı (JS: S.gift !== null)
        public int forAge;                  // kaç yaş için (JS: n)
        public string giftA = "";           // A'nın aldığı hediye, boş = almadı
        public string giftB = "";
        public List<string> options = new List<string>(); // sunulan 4 hediye

        public string Of(ParentId p) => p == ParentId.A ? giftA : giftB;
        public void Set(ParentId p, string g) { if (p == ParentId.A) giftA = g; else giftB = g; }
    }

    // Partnerler arası mesaj (JS: S.chat içindeki {f, t, at})
    [Serializable]
    public class ChatMessage
    {
        public ParentId from;
        public string text;
        public float at;
    }

    // Ayrılık durumu (JS: S.sep). JsonUtility null tutamadığı için "on" bayrağı var.
    [Serializable]
    public class SepState
    {
        public bool on;              // hiç ayrılık yaşandı mı
        public float at;             // ayrıldıkları dakika
        public float heal;           // çocuğun toparlanması 0-100
        public bool apart = true;    // hâlâ ayrılar mı (ayarlardan "Birlikte" seçilince false)
        public float tA, tB;         // "Vakit geçir" tekrar ne zaman açılır (A ve B için)
    }

    [Serializable]
    public class GameState
    {
        public int version = 1;      // kayıt biçimi değişirse artır

        // Bebek
        public string babyName = "Minik";
        public float born = 480;     // doğduğu oyun dakikası
        public int age;              // yaş
        public int stage;            // 0 bebek, 1 emekleme, 2 konuşma, 3 okul
        public float happy = 80;     // mutluluk 0-100
        public float hunger = 80;    // tokluk 0-100, 100 = tok (JS: hun)
        public float sleep = 80;     // uykusu 0-100, 100 = dinç (JS: slp)
        public float hygiene = 90;   // temizlik 0-100 (JS: hyg)
        public float napUntil;       // bebek ne zamana kadar uyuyor (JS: bnap)
        public bool hygieneNotified; // "banyo zamanı" bildirimi gitti mi (JS: hygN)
        public bool sick;
        public bool doctorA, doctorB; // hasta bebeği doktora götürmek için kim bastı (JS: S.doc)
        public float settleUntil;    // uyutma görevinden sonra bebeğin dalma süresi (JS: settle)
        public bool settleLulled;    // dalarken ninni/masal yapıldı mı (JS: settleL)
        public List<string> likes = new List<string>(); // bebeğin sevdiği 3 şey (JS: likes)
        public GiftState gift = new GiftState();
        public int words;            // öğrendiği kelime sayısı
        public int lastWord = -1;    // en son öğrendiği kelime (konuşma balonu için)
        public float wordBubbleUntil;
        public int care;             // toplam bakım puanı

        // Zaman
        public float minute = 480;   // oyun dakikası. 480 = 1. gün 08:00  (JS: min)
        public int speedIndex = 1;   // GameConstants.Speeds içindeki sıra
        public float frozenUntil = -1; // satın alınan "zamanı dondur" (JS: fz)

        // Kurulum ekranı (JS: started, cfg, fam)
        public bool started;         // ilk kurulum bitti mi
        public string gender = "s";  // f = kız, m = erkek, s = sürpriz (JS: cfg.g)
        public string theme = "bulut"; // oda teması (JS: cfg.th)
        public string famCode = "";  // aile kodu, ör. "K7M-2QX" (JS: fam.code)
        public bool paired;          // partner bağlandı mı (JS: fam.paired)

        // Aile
        public bool solo;            // tek ebeveyn modu
        public int sitterDay = -1;   // hangi gün bakıcı tutuldu (JS: sit)
        public ParentState parentA = new ParentState();
        public ParentState parentB = new ParentState();
        public List<TaskState> tasks = new List<TaskState>();
        public List<ChatMessage> chat = new List<ChatMessage>();
        public List<FriendFamily> friends = new List<FriendFamily>();

        // Okul dönemi (stage 3). Web'de S.sch; stage 3 değilse kullanılmaz.
        public SchoolState school = new SchoolState();
        public bool lamp;            // gece lambası (JS: S.lamp)
        public SepState sep = new SepState(); // ayrılık (SeparationSystem.cs)

        // ---- Kolaylık metotları (veriyi değiştirmez, sadece bulur) ----
        public ParentState Parent(ParentId id)
        {
            return id == ParentId.A ? parentA : parentB;
        }

        // Eski kayıtlarda olmayan alanları doldurur (yeni alan ekledikçe buraya yaz)
        public void Repair()
        {
            if (parentA.look == null) parentA.look = new Look { sk = 0, hc = 1, hs = 1 };
            if (parentB.look == null) parentB.look = new Look { sk = 1, hc = 0, hs = 0 };
            if (string.IsNullOrEmpty(gender)) gender = "s";
            if (string.IsNullOrEmpty(theme)) theme = "bulut";
            if (string.IsNullOrEmpty(famCode)) famCode = GameConstants.NewFamilyCode();
            if (friends == null) friends = new List<FriendFamily>();
            if (school == null) school = new SchoolState();
            if (sep == null) sep = new SepState();
        }

        public TaskState Task(string id)
        {
            foreach (var t in tasks)
                if (t.id == id) return t;
            return null;
        }

        // Yeni oyun (JS: fresh)
        public static GameState CreateNew(string babyName, string nameA, string nameB, bool solo)
        {
            var s = new GameState();
            s.babyName = babyName;
            s.solo = solo;
            s.parentA.name = nameA;
            s.parentB.name = nameB;
            // Varsayılan görünüşler (JS: LOOK0)
            s.parentA.look = new Look { r = "n", sk = 0, hc = 1, hs = 1 };
            s.parentB.look = new Look { r = "n", sk = 1, hc = 0, hs = 0 };
            s.famCode = GameConstants.NewFamilyCode();

            // Bebeğin sevdiği 3 şeyi rastgele seç (JS: likes)
            var pool = new List<string>(GameConstants.Interests);
            var rnd = new Random();
            for (int i = 0; i < 3; i++)
            {
                int j = rnd.Next(pool.Count);
                s.likes.Add(pool[j]);
                pool.RemoveAt(j);
            }

            // Başlangıçta görevler kimde ve ilk kaç dakika sonra gelecek
            // (web oyunundaki o={...} ve first={...} ile aynı)
            var firstOwner = new Dictionary<string, ParentId>
            {
                { "feed", ParentId.A }, { "diaper", ParentId.B }, { "sleep", ParentId.A },
                { "play", ParentId.B }, { "talk", ParentId.A },
            };
            var firstAfter = new Dictionary<string, int>
            {
                { "feed", 5 }, { "diaper", 40 }, { "sleep", 90 }, { "play", 20 }, { "talk", 0 },
            };

            foreach (var def in GameConstants.Tasks)
            {
                var t = new TaskState();
                t.id = def.id;
                t.owner = solo ? ParentId.A : firstOwner[def.id];
                t.nextAt = def.fromStage > 0 ? -1 : 480 + firstAfter[def.id];
                s.tasks.Add(t);
            }
            return s;
        }
    }
}
