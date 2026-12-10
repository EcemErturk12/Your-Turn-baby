// ============================================================================
// GameRules.cs  -  Oyunun beyni: zaman geçince ne olur, görev yapılınca ne olur
// ----------------------------------------------------------------------------
// Web oyunundaki karşılıkları (www/index.html):
//   step(dg)     -> Step(dg)       her oyun dakikasında çalışan ana döngü
//   babyStep     -> BabyStep       tokluk ve uyku azalır/artar
//   hygStep      -> HygieneStep    temizlik azalır
//   act("doc")   -> TakeToDoctor   hasta bebeği doktora götürme
//   act("lull")  -> Lullaby        uyurken ninni/masal
//   act("rem")   -> RemindPartner  partnere görevi hatırlatma
//   mood         -> Mood           bebeğin yüz ifadesi (çizimler bunu kullanacak)
//   Doğum günü, iş saatleri, mesajlaşma: Systems/ klasöründe (aynı sınıfın devamı)
//   doTask       -> DoTask         bir ebeveyn görevi yapınca
//   sched        -> Schedule       görev bir sonraki sefer ne zaman gelecek
//   feedX/sleepX -> FeedExtra/SleepExtra  görev gelmeden erken besleme/uyutma
//   doBath       -> DoBath
//   sitterDo     -> SitterDo       bakıcı görevi yapar
//   meGo/meEnd   -> MeTimeStart/MeTimeEnd  "kendime 1 saat"
//   notify/both  -> Notify/NotifyBoth
//   other, tire, addPts, atWork ...
//
// Bu sınıf MonoBehaviour DEĞİL. Yani bir GameObject'e eklenmez, sahneden
// bağımsız düz bir C# sınıfıdır. Avantajı: Unity olmadan bile test edilebilir.
// Onu çalıştıran şey GameClock.cs (o bir MonoBehaviour).
// ============================================================================
using System;
using System.Collections.Generic;

namespace YourTurnBaby.Core
{
    // "partial" demek: bu sınıfın kodu birden fazla dosyaya bölünmüş.
    // Doğum günü, iş saatleri ve mesajlaşma Systems/ klasöründeki dosyalarda,
    // ama hepsi aynı GameRules sınıfının parçası. Böylece tek dosya devleşmiyor.
    public partial class GameRules
    {
        // Tüm veri burada. "public ... { get; private set; }" dışarıdan okunabilir
        // ama sadece bu sınıf değiştirebilir demek.
        public GameState S { get; private set; }

        // OLAYLAR (event): Kurallar "bir şey oldu" diye bağırır, ekranlar dinler.
        // Böylece GameRules hiçbir ekranı tanımak zorunda kalmaz.
        public event Action<ParentId, Notification> Notified;   // bildirim geldi
        public event Action<BirthdayResult> BirthdayReached;     // bebek yaş aldı (doğum günü penceresi için)
        public event Action<string> TaskCompleted;               // bir görev bitti (ses/animasyon için)
        public event Action<string> SoundCue;                    // kurallardan gelen ses: "car", "bell", "walk"
        void Cue(string k) => SoundCue?.Invoke(k);

        readonly Random rng = new Random();

        public GameRules(GameState state)
        {
            S = state;
            Loc.Custom = state.school != null ? state.school.cust ?? "" : "";
        }

        // ---------------------------------------------------------------
        // Küçük yardımcılar
        // ---------------------------------------------------------------

        // Diğer ebeveyn. Tek ebeveyn modunda her zaman A. (JS: other)
        public ParentId Other(ParentId p)
        {
            if (S.solo) return ParentId.A;
            return p == ParentId.A ? ParentId.B : ParentId.A;
        }

        // Tek ebeveyn modunu aç/kapat (JS: setSolo)
        // Tek başına oynarken "sıra kimde", "ben alırım", "partnere hatırlat",
        // "partner kaptı" gibi şeylerin hiçbiri yok: her görev zaten oyuncunun.
        // Bu yüzden açılınca B'deki tüm görevler A'ya geçer ve Other() hep A döner.
        // Okul evresinde (Bölüm 5) de aynı kural geçerli: ders, servis, toplantı
        // gibi işler tek ebeveynde "Ben alırım" butonu olmadan direkt A'ya yazılacak.
        public void SetSolo(bool solo)
        {
            S.solo = solo;
            if (!solo) return;
            foreach (var t in S.tasks)
                if (t.owner == ParentId.B) t.owner = ParentId.A;
            // Okulda B'nin üstlendiği işler de A'ya geçer
            if (S.school != null)
                foreach (var it in S.school.items)
                    if (it.owner == (int)ParentId.B) it.owner = (int)ParentId.A;
        }

        // Oyundaki ebeveynler (JS: PIDS)
        public IEnumerable<ParentId> Parents()
        {
            yield return ParentId.A;
            if (!S.solo) yield return ParentId.B;
        }

        public int Today => TimeUtil.Day(S.minute);
        public bool Night => TimeUtil.IsNight(S.minute);
        public int AgeNow => (int)((S.minute - S.born) / GameConstants.Year);

        public bool WorkOn(ParentId pid)
        {
            var p = S.Parent(pid);
            float h = TimeUtil.HourOfDay(S.minute);
            return p.workDay == Today && p.workHours > 0 && h >= p.workStart && h < p.workStart + p.workHours;
        }

        public bool MeOn(ParentId pid) => !S.solo && S.Parent(pid).meUntil > S.minute;
        public bool AtWork(ParentId pid) => WorkOn(pid) || MeOn(pid);

        // Bakıcı bugün devrede mi (JS: sitOn, okul kısmı hariç)
        public bool SitterOn()
        {
            if (CareOn()) return true; // okulda arkadaş aile bakıyorsa bakıcı gibi sayılır
            if (S.solo) return AtWork(ParentId.A);
            return S.sitterDay == Today && AtWork(ParentId.A) && AtWork(ParentId.B);
        }

        public void AddPoints(ParentId pid, int n) { S.Parent(pid).pts += n; }

        public void LosePoints(ParentId pid, int n)
        {
            var p = S.Parent(pid);
            p.pts = Math.Max(0, p.pts - n);
        }

        // Ebeveyni yorar (JS: tire)
        public void Tire(ParentId pid, float n)
        {
            var p = S.Parent(pid);
            if (p.unlimitedUntil > S.minute) return;
            p.rest = Math.Max(0, p.rest - n);
        }

        static float Clamp(float v, float min, float max) => v < min ? min : (v > max ? max : v);

        float HappyMax => S.sick ? 50 : 100;

        // ---------------------------------------------------------------
        // Bildirimler
        // ---------------------------------------------------------------
        public void Notify(ParentId pid, string key, string task = "", int from = -1, int n = 0, string text = "")
        {
            // Tek ebeveyn modunda B'ye ve kendi kendine bildirim gitmez
            if (S.solo && (pid == ParentId.B || from == (int)pid)) return;

            var e = new Notification { key = key, task = task, from = from, n = n, text = text, at = S.minute };
            var inbox = S.Parent(pid).inbox;
            inbox.Insert(0, e);                 // en yeni en üstte
            if (inbox.Count > 6) inbox.RemoveRange(6, inbox.Count - 6);

            // "?." şu demek: Notified'ı dinleyen biri varsa çağır, yoksa hiçbir şey yapma
            Notified?.Invoke(pid, e);
        }

        public void NotifyBoth(string key, string task = "", int from = -1, int n = 0, string text = "")
        {
            foreach (var p in Parents()) Notify(p, key, task, from, n, text);
        }

        // ---------------------------------------------------------------
        // Görev zamanlaması (JS: sched)
        // Gündüz ve gece farklı aralıklarla gelir. Gece gelmeyen görevler
        // (oyun, konuşma) sabaha ertelenir.
        // ---------------------------------------------------------------
        public float Schedule(CareTaskDef k, float from)
        {
            int every = TimeUtil.IsNight(from) ? k.nightEvery : k.dayEvery;
            if (every < 0) return TimeUtil.Morning(from) + 30;
            float at = from + every;
            if (k.nightEvery < 0 && TimeUtil.IsNight(at)) return TimeUtil.Morning(at) + 30;
            return at;
        }

        // ---------------------------------------------------------------
        // ANA DÖNGÜ: dg kadar oyun dakikası geçti (JS: step)
        // GameClock bunu her oyun dakikasında bir kez çağırır.
        // ---------------------------------------------------------------
        public void Step(float dg)
        {
            S.minute += dg;
            bool frozen = S.minute < S.frozenUntil;
            bool night = Night;

            ParentStep(dg, night);
            FriendStep();
            AgeStep();
            HygieneStep(dg);
            SepStep(dg);   // ayrılık üzüntüsü (SeparationSystem.cs)

            if (S.stage == 3)
            {
                // Okul dönemi: bakım görevleri yok, haftalık program var (SchoolSystem.cs)
                SchoolStep(dg);
                return;
            }

            BabyStep(dg);

            foreach (var k in GameConstants.Tasks)
            {
                var st = S.Task(k.id);
                if (S.stage < k.fromStage) continue;
                if (st.nextAt < 0) st.nextAt = S.minute + 5;

                // Bebek uyurken oyun/konuşma/uyku görevi gelmez, gece de oyun/konuşma gelmez
                bool babyNapping = S.napUntil > S.minute;
                bool paused = babyNapping
                    ? (k.id == "play" || k.id == "talk" || k.id == "sleep")
                    : night && (k.id == "play" || k.id == "talk");
                if (paused)
                {
                    st.isOpen = false;
                    if (st.nextAt <= S.minute)
                        st.nextAt = babyNapping ? S.napUntil + 10 : TimeUtil.Morning(S.minute) + 30;
                    continue;
                }

                // Zamanı geldiyse görevi aç
                if (!st.isOpen && S.minute >= st.nextAt)
                {
                    st.isOpen = true;
                    st.openFor = 0;
                    st.warned = st.stealNotified = false;
                    st.missCount = 0;
                    st.sitterAt = 0;
                    st.reminded = false;
                    var o = Other(st.owner);
                    // Sahibi işteyse ve partner müsaitse görev partnere geçer
                    if (!S.solo && k.id != "talk" && AtWork(st.owner) && !AtWork(o) && S.Parent(o).napUntil == 0)
                        st.owner = o;
                    if (!SitterOn() && !(AtWork(st.owner) && !S.solo))
                        Notify(st.owner, "nOpen", k.id);
                }

                // Açık görevin sahibi işteyse: partnere devret ya da bakıcı yapsın
                if (st.isOpen && k.id != "talk" && AtWork(st.owner))
                {
                    var o = Other(st.owner);
                    if (!AtWork(o) && S.Parent(o).napUntil == 0)
                    {
                        var was = st.owner;
                        st.owner = o;
                        Notify(o, "nHandOver", k.id, (int)was);
                    }
                    else if (SitterOn())
                    {
                        if (st.sitterAt == 0) st.sitterAt = S.minute + 10;
                        if (S.minute >= st.sitterAt) { SitterDo(k); continue; }
                    }
                }

                // Açık görev bekledikçe: uyarı, kapma hakkı, kaçırma, mutsuzluk
                if (st.isOpen && !frozen)
                {
                    st.openFor += dg;

                    if (st.openFor >= GameConstants.WarnAfter && !st.warned)
                    {
                        st.warned = true;
                        if (!SitterOn() && !AtWork(st.owner))
                            Notify(st.owner, "nWarn", k.id, (int)Other(st.owner));
                    }
                    if (st.openFor >= GameConstants.StealAfter && !st.stealNotified)
                    {
                        st.stealNotified = true;
                        if (!SitterOn() && !AtWork(Other(st.owner)))
                            Notify(Other(st.owner), "nSteal", k.id, (int)st.owner);
                    }
                    // Her 2 saatte bir "kaçırıldı" sayılır; 3 kaçırmada bebek hastalanır
                    if (k.id != "talk" && !night && st.openFor >= 30 + 120 * st.missCount)
                    {
                        st.missCount++;
                        st.misses++;
                        if (st.misses >= 3 && !S.sick)
                        {
                            S.sick = true;
                            S.doctorA = S.doctorB = false;
                            NotifyBoth("nSick");
                        }
                    }
                    if (!night && k.id != "talk")
                        S.happy -= (st.openFor > 60 ? 0.15f : st.openFor > 30 ? 0.05f : 0f) * dg;
                }
            }

            if (S.sick) S.happy -= 0.05f * dg;
            S.happy = Clamp(S.happy, 0, 100);
        }

        // Ebeveynlerin yorgunluğu, uyuyakalma, kendine zamanın bitmesi
        void ParentStep(float dg, bool night)
        {
            foreach (var pid in Parents())
            {
                var p = S.Parent(pid);
                if (p.napUntil > 0 && S.minute >= p.napUntil)
                {
                    p.napUntil = 0;
                    Notify(Other(pid), "nWoke", "", (int)pid);
                }
                else if (p.napUntil == 0 && p.rest < 1)
                {
                    // Enerjisi biten ebeveyn 90 dakika uyuyakalır
                    p.napUntil = S.minute + 90;
                    Notify(Other(pid), "nNap", "", (int)pid);
                }
                if (p.meUntil > 0 && S.minute >= p.meUntil) MeTimeEnd(pid);

                float gain = p.napUntil > 0 ? 1f
                           : MeOn(pid) || DateOn() ? 1.2f
                           : WorkOn(pid) ? 0f
                           : night ? 0.5f
                           : 0.04f;
                p.rest = Math.Min(100, p.rest + gain * dg);

                if (p.unlimitedUntil > S.minute)
                {
                    p.rest = 100;
                    if (p.napUntil > 0) { p.napUntil = 0; Notify(Other(pid), "nWoke", "", (int)pid); }
                }

                if (!p.lowEpisode && (p.napUntil > 0 || p.rest < GameConstants.Tired))
                {
                    p.lowEpisode = true;
                    // Yorgunluk dönemi başlayınca %30 ihtimalle 4 saatlik "sınırsız enerji" teklifi
                    p.offerUnlUntil = rng.NextDouble() < 0.3 ? S.minute + 240 : 0;
                }
                else if (p.lowEpisode && p.napUntil == 0 && p.rest >= 60) p.lowEpisode = false;
            }
        }

        // Tokluk ve uyku (JS: babyStep)
        void BabyStep(float dg)
        {
            bool night = Night;
            bool anyCareOpen = false;
            foreach (var t in S.tasks)
                if (t.id != "talk" && t.isOpen) anyCareOpen = true;
            bool asleep = S.napUntil > S.minute || (night && !anyCareOpen);

            S.hunger = Math.Max(0, S.hunger - (asleep ? 0.25f : 0.5f) * dg);
            S.sleep = asleep
                ? Math.Min(100, S.sleep + (night ? 0.35f : 1f) * dg)
                : Math.Max(0, S.sleep - 0.4f * dg);

            // Çok acıktıysa/yorulduysa görevi hemen aç
            var f = S.Task("feed");
            if (!f.isOpen && S.hunger < 25 && f.nextAt > S.minute) f.nextAt = S.minute;
            var sl = S.Task("sleep");
            if (!sl.isOpen && S.sleep < 25 && !asleep && sl.nextAt > S.minute) sl.nextAt = S.minute;

            if (S.hunger < 20) S.happy = Math.Max(0, S.happy - 0.05f * dg);
            if (S.sleep < 15) S.happy = Math.Max(0, S.happy - 0.03f * dg);
        }

        // Temizlik (JS: hygStep, okul kısmı hariç)
        void HygieneStep(float dg)
        {
            // Okulda dışarıdayken (park, bisiklet) daha hızlı kirlenir
            float drop = S.stage == 3 && CamMode() == "out" ? 0.12f : Night ? 0.03f : S.stage < 3 ? 0.07f : 0.06f;
            S.hygiene = Math.Max(0, S.hygiene - drop * dg);
            if (S.hygiene < 25)
            {
                if (S.stage == 3) S.school.kh = Math.Max(0, S.school.kh - 0.03f * dg);
                else S.happy = Math.Max(0, S.happy - 0.03f * dg);
            }

            if (S.hygiene < 50 && !S.hygieneNotified)
            {
                S.hygieneNotified = true;
                foreach (var q in Parents())
                    if (S.solo || !AtWork(q)) Notify(q, "nHyg");
            }
            else if (S.hygiene >= 50) S.hygieneNotified = false;
        }

        // ---------------------------------------------------------------
        // OYUNCU EYLEMLERİ (butonlara basınca çağrılır)
        // ---------------------------------------------------------------

        // Bu ebeveyn bu görevi şu an yapabilir mi? (buton aktif mi)
        public bool CanDoTask(ParentId pid, string id)
        {
            var st = S.Task(id);
            if (st == null || !st.isOpen) return false;
            if (!S.solo && AtWork(pid)) return false;
            if (pid == st.owner) return true;
            // Sıra partnerdeyse 30 dakika sonra ve yorgun değilsen kapabilirsin
            return st.openFor >= GameConstants.StealAfter && S.Parent(pid).rest >= GameConstants.Tired;
        }

        // Görevi yap (JS: doTask)
        public void DoTask(ParentId pid, string id, bool bySitter = false)
        {
            var k = GameConstants.FindTask(id);
            var st = S.Task(id);
            if (k == null || st == null || !st.isOpen) return;

            float e = st.openFor;
            bool own = pid == st.owner;
            var p = S.Parent(pid);
            bool tired = p.rest < GameConstants.Tired;

            float pts;
            if (own)
            {
                // Zamanında: tam puan, 30-60 dk geç: yarım, daha geç: 0
                pts = (e < 30 || Night) ? k.basePts : e < 60 ? k.basePts / 2f : 0;
                if (tired) pts /= 2;
            }
            else
            {
                if (e < GameConstants.StealAfter || tired) return; // henüz kapamazsın
                pts = k.basePts + 5;                                // kapan bonus alır
                Notify(st.owner, "nStolen", id, (int)pid);
            }

            if (bySitter) pts = 0;
            else Tire(pid, own ? (id == "talk" ? GameConstants.RestTalk : GameConstants.RestOwn) : GameConstants.RestSteal);

            AddPoints(pid, (int)Math.Round(pts));
            S.care += k.basePts;
            SepHeal(2);    // her görev çocuğun toparlanmasına biraz yardım eder
            S.happy = Math.Min(HappyMax, S.happy + 8);
            if (own && st.missCount == 0) st.misses = 0;

            if (id == "talk")
            {
                int w = S.words % GameConstants.Words.Length;
                S.words++;
                S.lastWord = w;
                S.wordBubbleUntil = S.minute + 90;
                NotifyBoth("nLearn", "", -1, w);
            }

            // Görev kapanır, sıra diğer ebeveyne geçer
            st.isOpen = false;
            st.sitterAt = 0;
            st.owner = Other(pid);
            st.nextAt = Schedule(k, S.minute);
            CareEffect(id);
            TaskCompleted?.Invoke(id);
        }

        // Görevin bebeğe etkisi (JS: careFx)
        void CareEffect(string id)
        {
            if (S.stage >= 3) return;
            if (id == "feed") S.hunger = 100;
            if (id == "sleep")
            {
                S.sleep = Math.Max(S.sleep, 40);
                S.settleUntil = S.minute + 15;   // 15 dakika "dalıyor", huysuz
                S.settleLulled = false;
                S.napUntil = S.minute + 15 + (Night ? 150 : 90);
            }
        }

        // Görev gelmeden aç bebeği besle (JS: feedX)
        public bool CanFeedExtra(ParentId pid) =>
            S.stage < 3 && S.hunger < 50 && !S.Task("feed").isOpen && (S.solo || !AtWork(pid));

        public void FeedExtra(ParentId pid)
        {
            if (!CanFeedExtra(pid)) return;
            S.hunger = 100;
            Tire(pid, 4);
            AddPoints(pid, 3);
            S.happy = Math.Min(HappyMax, S.happy + 4);
            S.Task("feed").nextAt = Schedule(GameConstants.Tasks[0], S.minute);
            Notify(Other(pid), "nFeedX", "", (int)pid);
        }

        // Görev gelmeden uykulu bebeği uyut (JS: sleepX)
        public bool CanSleepExtra(ParentId pid) =>
            S.stage < 3 && !(S.napUntil > S.minute) && !Night && S.sleep < 50
            && !S.Task("sleep").isOpen && (S.solo || !AtWork(pid));

        public void SleepExtra(ParentId pid)
        {
            if (!CanSleepExtra(pid)) return;
            S.settleUntil = S.minute + 15;
            S.settleLulled = false;
            S.napUntil = S.minute + 105;
            Tire(pid, 6);
            AddPoints(pid, 3);
            S.Task("sleep").nextAt = Schedule(GameConstants.FindTask("sleep"), S.minute + 105);
            Notify(Other(pid), "nSleepX", "", (int)pid);
        }

        // Banyo (JS: bathOK + doBath)
        public bool CanBathe(ParentId pid) =>
            S.hygiene < 50 && KidHome() && (S.solo || !AtWork(pid)) && !(S.stage < 3 && S.sick);

        public void DoBath(ParentId pid)
        {
            if (!CanBathe(pid)) return;
            S.hygiene = 100;
            Tire(pid, 8);
            if (S.stage < 3)
            {
                AddPoints(pid, 5);
                S.happy = Math.Min(100, S.happy + 5);
            }
            else
            {
                Bond(pid, 3);
                S.school.kh = Math.Min(100, S.school.kh + 4);
            }
            Notify(Other(pid), "nBath", "", (int)pid);
            TaskCompleted?.Invoke("bath");
        }

        // Bakıcı görevi yapar, %20 ihtimalle bir hata yapar (JS: sitterDo)
        void SitterDo(CareTaskDef k)
        {
            var st = S.Task(k.id);
            bool mistake = rng.NextDouble() < 0.2;
            CareEffect(k.id);
            st.isOpen = false;
            st.sitterAt = 0;
            st.owner = Other(st.owner);
            st.misses = 0;
            st.nextAt = Schedule(k, S.minute);
            if (mistake && k.id == "diaper") st.nextAt = S.minute + 60;
            S.happy = Clamp(S.happy + (mistake ? -8 : 4), 0, 100);
            NotifyBoth(mistake ? "nSitMiss" : "nSitDid", k.id);
        }

        // "Kendime 1 saat" (JS: meWhy + meGo + meEnd)
        public bool CanTakeMeTime(ParentId pid)
        {
            var p = S.Parent(pid);
            if (S.solo || p.meDay == Today) return false;
            int hour = (int)TimeUtil.HourOfDay(S.minute);
            if (AtWork(pid) || Night || hour >= 22 || p.napUntil > 0) return false;
            var o = Other(pid);
            return !AtWork(o) && S.Parent(o).napUntil == 0;
        }

        public void MeTimeStart(ParentId pid)
        {
            if (!CanTakeMeTime(pid)) return;
            var p = S.Parent(pid);
            p.meUntil = S.minute + 60;
            p.meDay = Today;
            // Açık görevleri partnere devreder
            foreach (var st in S.tasks)
                if (st.isOpen && st.owner == pid) st.owner = Other(pid);
            Notify(Other(pid), "nMeGo", "", (int)pid);
        }

        void MeTimeEnd(ParentId pid)
        {
            S.Parent(pid).meUntil = 0;
            S.happy = Math.Min(HappyMax, S.happy + 10);
            NotifyBoth("nMeBack", "", (int)pid);
        }

        // Hasta bebeği doktora götür. İki ebeveyn de basınca iyileşir,
        // tek ebeveyn modunda bir kişi yeter. (JS: act "doc")
        public bool CanTakeToDoctor(ParentId pid) =>
            S.sick && !(pid == ParentId.A ? S.doctorA : S.doctorB) && S.Parent(pid).napUntil == 0;

        public void TakeToDoctor(ParentId pid)
        {
            if (!S.sick) return;
            if (pid == ParentId.A) S.doctorA = true; else S.doctorB = true;
            if (S.solo || (S.doctorA && S.doctorB))
            {
                S.sick = false;
                S.happy = Math.Min(100, S.happy + 15);
                foreach (var t in S.tasks) t.misses = 0;
                NotifyBoth("nCured");
            }
        }

        // Bebek uykuya dalarken ninni söyle ya da masal oku (JS: act "lull")
        public bool IsSettling => S.settleUntil > S.minute;

        public bool CanLullaby(ParentId pid) =>
            S.stage < 3 && IsSettling && !S.settleLulled && S.Parent(pid).napUntil == 0;

        public void Lullaby(ParentId pid, bool story)
        {
            if (!CanLullaby(pid)) return;
            S.settleLulled = true;
            S.settleUntil = Math.Min(S.settleUntil, S.minute + 4); // daha çabuk dalar
            S.happy = Math.Min(100, S.happy + 5);
            S.Parent(pid).bond = Math.Min(100, S.Parent(pid).bond + 2);
            AddPoints(pid, 2);
            Notify(Other(pid), story ? "nStory" : "nLull", "", (int)pid);
            TaskCompleted?.Invoke(story ? "story" : "lullaby");
        }

        // Partnere görevini hatırlat (her açılışta bir kez) (JS: act "rem")
        public bool CanRemind(ParentId pid, string id)
        {
            var st = S.Task(id);
            return !S.solo && st != null && st.isOpen && !st.reminded && st.owner != pid;
        }

        public void RemindPartner(ParentId pid, string id)
        {
            if (!CanRemind(pid, id)) return;
            var st = S.Task(id);
            st.reminded = true;
            Notify(st.owner, "nRemind", id, (int)pid);
        }

        // Bebeğin yüz ifadesi: "sick", "cry", "fussy", "sleep" ya da "happy" (JS: mood)
        // Tasarımcının çizdiği göz/ağız çizimleri bu değere göre seçilecek.
        public string Mood()
        {
            if (S.stage == 3) return SchoolMood();
            bool night = Night;
            bool anyOpen = false, open30 = false, open60 = false;
            foreach (var t in S.tasks)
            {
                if (t.id == "talk" || !t.isOpen) continue;
                anyOpen = true;
                if (t.openFor > 30) open30 = true;
                if (t.openFor > 60) open60 = true;
            }
            if (S.sick) return "sick";
            if (S.hunger < 12) return "cry";
            if (IsSettling) return S.settleLulled ? "happy" : "fussy";
            if (S.napUntil > S.minute) return "sleep";
            if (!night && open60) return "cry";
            if ((!night && open30) || S.happy < 40 || S.hunger < 40 || S.sleep < 20) return "fussy";
            if (night && !anyOpen) return "sleep";
            return "happy";
        }
    }
}
