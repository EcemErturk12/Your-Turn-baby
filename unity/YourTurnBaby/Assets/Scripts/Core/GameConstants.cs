// ============================================================================
// GameConstants.cs  -  Oyunun sabit sayıları ve görev tanımları
// ----------------------------------------------------------------------------
// Web oyunundaki karşılığı (www/index.html):
//   const TASKS=[...], const REST={...}, TIRED=25, YEAR=7*1440, SPEEDS=[...]
//   ve küçük yardımcılar: fmt(), isNight(), morning()
//
// "static" ne demek? Bir sınıfın static üyesi o sınıftan nesne üretmeden
// kullanılır: GameConstants.Tired gibi. Sabit değerler için idealdir.
// ============================================================================
namespace YourTurnBaby.Core
{
    // Bir bakım görevinin "tarifi". Değişmeyen bilgiler burada,
    // oyun sırasında değişen bilgiler (kimde, ne kadar süredir açık) TaskState'te.
    public class CareTaskDef
    {
        public string id;      // "feed", "diaper", "sleep", "play", "talk"
        public int basePts;    // zamanında yapılınca kazanılan puan (JS: base)
        public int dayEvery;   // gündüz kaç oyun dakikasında bir gelir (JS: day)
        public int nightEvery; // gece kaç dakikada bir gelir, -1 = gece gelmez (JS: night:null)
        public int fromStage;  // hangi evreden itibaren var (JS: st). Konuşma 2 yaştan sonra.
        public string color;   // arayüzde kullanılacak renk

        public CareTaskDef(string id, int basePts, int dayEvery, int nightEvery, int fromStage, string color)
        {
            this.id = id;
            this.basePts = basePts;
            this.dayEvery = dayEvery;
            this.nightEvery = nightEvery;
            this.fromStage = fromStage;
            this.color = color;
        }
    }

    // Bir doğum günü hediyesinin tarifi (JS: GIFTS içindeki [emoji, fiyat, ilgi, çocuk])
    public class GiftDef
    {
        public string id;
        public int cost;      // kaç puan
        public string like;   // hangi ilgiye uyuyor (bebek bunu seviyorsa bayılır)
        public bool kidAge;   // 3 yaş ve üstü için mi

        public GiftDef(string id, int cost, string like, bool kidAge)
        {
            this.id = id; this.cost = cost; this.like = like; this.kidAge = kidAge;
        }
    }

    public static class GameConstants
    {
        // Bir oyun yılı = 7 oyun günü (JS: YEAR=7*1440). 1 gün = 1440 dakika.
        public const int MinutesPerDay = 1440;
        public const int Year = 7 * MinutesPerDay;

        // Dinlenmişlik bu değerin altındaysa ebeveyn "yorgun" sayılır (JS: TIRED=25)
        public const float Tired = 25f;

        // Kaç dakikada bir puan kaybı başlar, kaçta partner kapabilir
        public const float WarnAfter = 20f;  // 20 dk sonra "10 dk kaldı" uyarısı
        public const float StealAfter = 30f; // 30 dk sonra partner kapabilir

        // Görevin yorgunluk bedeli (JS: REST)
        public const float RestOwn = 8f;
        public const float RestSteal = 20f;
        public const float RestTalk = 8f;

        // ---- Kurulum ekranı verileri (JS: SKIN, HAIR, TH, HSLEN, HSCU, HSOF) ----
        // Ten renkleri: [açık, orta, gölge]. Avatarda orta ton kullanılır.
        public static readonly string[][] Skin =
        {
            new[] { "#ffe6d2", "#f6c7a6", "#e7a985" },
            new[] { "#f3cfae", "#e0a87c", "#c98b5e" },
            new[] { "#d9a67a", "#b97f52", "#9c6641" },
            new[] { "#a8754f", "#83563a", "#65402a" },
        };
        // Saç renkleri: [ana, koyu]
        public static readonly string[][] Hair =
        {
            new[] { "#3a3a3a", "#1f1f1f" },
            new[] { "#8a5a3c", "#5b3a26" },
            new[] { "#b88a5a", "#8a6238" },
            new[] { "#f2d38a", "#c9a24f" },
            new[] { "#d26b3a", "#9d4422" },
        };
        // Saç şekli (hs, 0-5) = boy (0 kısa, 1 uzun, 2 topuz) + düz/kıvırcık (0/1)
        public static readonly int[] HairLen = { 0, 1, 0, 2, 1, 2 };   // JS: HSLEN
        public static readonly int[] HairCurl = { 0, 0, 1, 0, 1, 1 };  // JS: HSCU
        public static readonly int[,] HairOf = { { 0, 2 }, { 1, 4 }, { 3, 5 } }; // JS: HSOF[boy][kıvırcık]

        // Oda temaları: id, vurgu rengi (butonlar), duvar, zemin, mobilya
        public static readonly ThemeDef[] Themes =
        {
            new ThemeDef("bulut",   "#5b8ec9", "#d9e5f0", "#cdb193", "#e8d7bf"),
            new ThemeDef("orman",   "#5f8f50", "#dfe7d2", "#c49d76", "#b8885c"),
            new ThemeDef("seftali", "#d9745a", "#f6dccd", "#dcc0a2", "#f1e7dc"),
        };
        public static ThemeDef FindTheme(string id)
        {
            foreach (var t in Themes) if (t.id == id) return t;
            return Themes[0];
        }

        // 6 karakterlik aile kodu, ör. "K7M-2QX" (JS: gcode). Karışan harfler (I, L, O, 0, 1) yok.
        public static string NewFamilyCode()
        {
            const string c = "ABCDEFGHJKMNPQRSTUVWXYZ23456789";
            var rnd = new System.Random();
            var x = new char[6];
            for (int i = 0; i < 6; i++) x[i] = c[rnd.Next(c.Length)];
            return new string(x, 0, 3) + "-" + new string(x, 3, 3);
        }

        // Oyun hızları: gerçek 1 saniye = kaç oyun dakikası (JS: SPEEDS)
        public static readonly float[] Speeds = { 1f / 60f, 1f, 10f };

        // Beş bakım görevi. Sayılar web oyunuyla birebir aynı.
        public static readonly CareTaskDef[] Tasks =
        {
            new CareTaskDef("feed",   10, 180, 300,  0, "#ff9f0a"),
            new CareTaskDef("diaper", 10, 210, 360,  0, "#64d2ff"),
            new CareTaskDef("sleep",  15, 240, 480,  0, "#5e5ce6"),
            new CareTaskDef("play",    5, 240,  -1,  0, "#ff375f"),
            new CareTaskDef("talk",   15, 300,  -1,  2, "#30d158"),
        };

        // Bebeğin öğrendiği kelimeler (konuşma görevi her yapıldığında sıradaki)
        public static readonly string[] Words =
            { "anne", "baba", "mama", "su", "top", "kedi", "ay", "hav hav", "seni seviyorum" };

        // Bebeğin sevebileceği şeyler (JS: INTR)
        public static readonly string[] Interests =
            { "art", "animals", "puzzle", "sport", "music", "cars", "space", "books" };

        // Doğum günü hediyeleri (JS: GIFTS). kidAge: false = 1-2 yaş, true = 3 yaş ve üstü
        public static readonly GiftDef[] Gifts =
        {
            new GiftDef("plush",     30, "animals", false),
            new GiftDef("blocks",    30, "puzzle",  false),
            new GiftDef("picbook",   25, "books",   false),
            new GiftDef("softball",  25, "sport",   false),
            new GiftDef("musicbox",  35, "music",   false),
            new GiftDef("toycar",    30, "cars",    false),
            new GiftDef("mobile",    35, "space",   false),
            new GiftDef("crayons",   25, "art",     false),
            new GiftDef("artset",    50, "art",     true),
            new GiftDef("football",  40, "sport",   true),
            new GiftDef("puppy",     45, "animals", true),
            new GiftDef("rccar",     60, "cars",    true),
            new GiftDef("telescope", 60, "space",   true),
            new GiftDef("keyboard",  55, "music",   true),
            new GiftDef("puzzle",    35, "puzzle",  true),
            new GiftDef("storybooks",35, "books",   true),
        };

        public static GiftDef FindGift(string id)
        {
            foreach (var g in Gifts)
                if (g.id == id) return g;
            return null;
        }

        // Mesaj ekranındaki hazır cevaplar (JS: mq1..mq6)
        public static readonly string[] QuickMessages =
        {
            "Ben hallederim", "Sen bakabilir misin?", "Teşekkürler",
            "Çok yoruldum", "Seni seviyorum", "Eve geliyorum",
        };

        // id ile görev tanımını bulur. Bulamazsa null döner.
        public static CareTaskDef FindTask(string id)
        {
            foreach (var t in Tasks)
                if (t.id == id) return t;
            return null;
        }
    }

    // Zamanla ilgili küçük yardımcılar
    public static class TimeUtil
    {
        // 510 -> "08:30"   (JS: fmt)
        public static string Format(float minute)
        {
            int total = (int)minute;
            int h = (total / 60) % 24;
            int m = total % 60;
            return h.ToString("00") + ":" + m.ToString("00");
        }

        // Saat 00:00-06:59 arası gece (JS: isNight)
        public static bool IsNight(float minute)
        {
            return ((int)(minute / 60f)) % 24 < 7;
        }

        // Verilen andan sonraki ilk sabah 07:00 (JS: morning)
        public static float Morning(float minute)
        {
            float t = (int)(minute / GameConstants.MinutesPerDay) * GameConstants.MinutesPerDay + 420;
            if (t <= minute) t += GameConstants.MinutesPerDay;
            return t;
        }

        // Kaçıncı oyun günündeyiz (JS: today)
        public static int Day(float minute)
        {
            return (int)(minute / GameConstants.MinutesPerDay);
        }

        // Günün saati, ondalıklı: 13:30 -> 13.5 (JS: hourF)
        public static float HourOfDay(float minute)
        {
            return (minute / 60f) % 24f;
        }
    }

    public class ThemeDef
    {
        public readonly string id, accent, wall, floor, wood;
        public ThemeDef(string id, string accent, string wall, string floor, string wood)
        {
            this.id = id; this.accent = accent; this.wall = wall; this.floor = floor; this.wood = wood;
        }
    }
}
