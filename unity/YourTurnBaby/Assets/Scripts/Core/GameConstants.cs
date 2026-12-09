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
}
