// ============================================================================
// SchoolSystem.cs  -  Okul dönemi kuralları (6 yaş ve sonrası)
// ----------------------------------------------------------------------------
// Web oyunundaki karşılıkları (www/index.html):
//   enterSchool  -> EnterSchool      okula başlama, ilk haftanın programı
//   buildWeek    -> BuildWeek        haftalık program: 5 ödev + veli toplantısı
//   addLessons   -> AddLessons       seçilen kursun dersleri + hafta sonu gösterisi
//   schoolStep   -> SchoolStep       her oyun dakikası: uyarılar, kaçırılanlar, sorular
//   resolveEv    -> ResolveQuestion  çocuğun sorusu cevaplanınca
//   finishGame   -> FinishItem       ödev/kurs/toplantı yapılınca
//   missItem     -> MissItem         kaçırılınca
//   resolveShow  -> ResolveShow      gösteri bitince
//   vote/setCourse/burnout/kidChooses -> kurs seçimi ve iki kurs yorgunluğu
//   sitterItem   -> SitterItem       bakıcı ödevi/servisi yapar
//   meetResult   -> MeetingResult    veli toplantısı sonucu
//   camMode      -> CamMode          kamera nereyi gösteriyor
//   act(...)     -> Answer, Claim, ShowGo, QualityTime ... (oyuncu eylemleri)
// Arkadaşlarla ilgili kısım (yatı, misafir, dışarı çıkma, bakım ricası,
// beslenme) SchoolFriends.cs dosyasında.
//
// TEK KİŞİLİK MOD: Web'deki gibi "Ben alırım" (üstlenme) yok, her iş zaten
// oyuncunun. İşler sahipsiz kalır ama oyuncu hepsini yapabilir; ceza ve puan
// web oyunundaki tek kişilik modla birebir aynı.
// ============================================================================
using System;
using System.Collections.Generic;

namespace YourTurnBaby.Core
{
    // Bir okul işinin tarifi (JS: ITEMS[id] = {type, sk, c})
    public class SchoolItemDef
    {
        public readonly string type;  // "quiz", "mc", "read", "drive", "attend"
        public readonly string sk;    // etkilediği not: "math".."soc", "act" (kurs), "school", "show"
        public readonly string color;
        public SchoolItemDef(string type, string sk, string color) { this.type = type; this.sk = sk; this.color = color; }
    }

    // Bir cevabın etkisi (JS: EVEFF[i][j] = {kh, rest, all, act})
    public class EvEffect
    {
        public readonly int kh, rest, all, act;
        public EvEffect(int kh = 0, int rest = 0, int all = 0, int act = 0) { this.kh = kh; this.rest = rest; this.all = all; this.act = act; }
    }

    // Ödev oyunundaki tek soru (JS: game.q[i])
    public class HomeworkQ
    {
        public string txt;          // test sorusu; matematikte boş
        public int a, b;            // matematik: a + b
        public string right;        // doğru cevap
        public List<string> opts = new List<string>();
    }

    public partial class GameRules
    {
        // ---------------------------------------------------------------
        // Sabitler (web ile birebir)
        // ---------------------------------------------------------------
        public static readonly string[] Subjects = { "math", "lang", "sci", "eng", "soc" };

        public static readonly Dictionary<string, SchoolItemDef> Items = new Dictionary<string, SchoolItemDef>
        {
            { "math", new SchoolItemDef("quiz", "math", "#5e5ce6") },
            { "lang", new SchoolItemDef("read", "lang", "#ff9f0a") },
            { "sci", new SchoolItemDef("mc", "sci", "#30b0c7") },
            { "eng", new SchoolItemDef("mc", "eng", "#ff453a") },
            { "soc", new SchoolItemDef("mc", "soc", "#a2845e") },
            { "swim", new SchoolItemDef("drive", "act", "#64d2ff") },
            { "foot", new SchoolItemDef("drive", "act", "#30d158") },
            { "piano", new SchoolItemDef("drive", "act", "#bf5af2") },
            { "art", new SchoolItemDef("drive", "act", "#ff6482") },
            { "meet", new SchoolItemDef("attend", "school", "#8e8e93") },
            { "pick", new SchoolItemDef("drive", "act", "#ffd60a") },
            { "guitar", new SchoolItemDef("drive", "act", "#d9822b") },
            { "violin", new SchoolItemDef("drive", "act", "#a0522d") },
            { "ballet", new SchoolItemDef("drive", "act", "#ff6fa8") },
            { "basket", new SchoolItemDef("drive", "act", "#ff8a3d") },
            { "tennis", new SchoolItemDef("drive", "act", "#8fb339") },
            { "chess", new SchoolItemDef("drive", "act", "#5b6770") },
            { "custom", new SchoolItemDef("drive", "act", "#8e7cc3") },
            { "show", new SchoolItemDef("attend", "show", "#e0a526") },
        };

        // Her soru için cevapların etkisi (sıra Loc.Ev ile aynı)
        public static readonly EvEffect[][] EvEffects =
        {
            new[] { new EvEffect(kh: 10, rest: 10), new EvEffect(kh: -5) },
            new[] { new EvEffect(kh: 8), new EvEffect(kh: -5, all: -3), new EvEffect(kh: 6) },
            new[] { new EvEffect(kh: 12, all: -5), new EvEffect(kh: -6, all: 3), new EvEffect(kh: 5) },
            new[] { new EvEffect(kh: 8), new EvEffect(kh: -2) },
            new[] { new EvEffect(act: 6, kh: 2), new EvEffect(kh: 5, act: -6) },
            new[] { new EvEffect(all: 4, kh: -2), new EvEffect(all: -6, kh: 3) },
            new[] { new EvEffect(kh: 10, rest: 8), new EvEffect(kh: -4) },
            new[] { new EvEffect(kh: 8), new EvEffect(kh: -3) },
            new[] { new EvEffect(kh: 8, act: 2), new EvEffect(kh: -3) },
            new[] { new EvEffect(kh: 7, act: 2), new EvEffect(kh: -3) },
            new[] { new EvEffect(kh: 10), new EvEffect(kh: -3) },
        };

        // Haftalık ödevler: [ders, gün, dakika] (JS: WEEK). 930 = 15:30, 1140 = 19:00
        static readonly (string id, int d, int m)[] Week =
        {
            ("math", 0, 930), ("lang", 1, 930), ("sci", 2, 930), ("eng", 3, 930), ("soc", 4, 930), ("meet", 4, 1140),
        };
        static readonly (int d, int m)[] Lessons = { (0, 1020), (2, 1080) };   // 1. kursun dersleri
        static readonly (int d, int m)[] Lessons2 = { (1, 1020), (3, 1080) };  // 2. kursun dersleri
        public static readonly string[] Courses = { "swim", "piano", "art", "foot", "guitar", "violin", "ballet", "basket", "tennis", "chess" };

        // Okul işlerinin yorgunluk bedeli (JS: REST)
        public static float RestOf(string type)
        {
            switch (type)
            {
                case "drive": return 15;
                case "quiz": case "mc": case "read": case "attend": return 10;
            }
            return 8;
        }

        const int SleepEv = 3, HostEv = 6;                       // yatı ve misafir soruları
        static readonly int[] OutEv = { 7, 8, 9, 10 };           // dışarı çıkma soruları
        static readonly int[] OutMin = { 30, 45, 30, 120 };      // en az kaç dakika gerekir
        static bool IsOutEv(int i) => Array.IndexOf(OutEv, i) >= 0;

        // ---------------------------------------------------------------
        // Kısa yardımcılar
        // ---------------------------------------------------------------
        public bool InSchoolStage => S.stage == 3;
        SchoolState Sch => S.school;
        static int Pid(ParentId p) => (int)p;
        static string PidS(ParentId p) => p == ParentId.A ? "A" : "B";

        public static SchoolItemDef ItemDef(string id) => Items.TryGetValue(id, out var d) ? d : Items["custom"];
        public static string ItemKey(SchoolItem it) => it.id == "show" ? "sh_" + it.c : "i_" + it.id; // JS: ikey
        public static bool IsLesson(SchoolItem it) => ItemDef(it.id).type == "drive" && it.id != "pick";
        static bool IsHomework(string type) => type == "quiz" || type == "read" || type == "mc";

        float MinOfDay => S.minute % 1440;
        int HourNow => (int)(S.minute / 60) % 24;

        public bool Bedtime() { int h = HourNow; return h >= 21 || h < 7; }

        public float AvgGrade()
        {
            float t = 0;
            foreach (var k in Subjects) t += Sch.Grade(k);
            return (float)Math.Round(t / 5);
        }

        void KidHappy(float d) => Sch.kh = Clamp(Sch.kh + d, 0, 100);

        // Çocuk konuşma balonu (JS: kidSay)
        public void KidSay(string key, float dur = 120, int from = -1, string item = "")
        {
            if (S.stage != 3) return;
            var b = Sch.bub;
            b.on = true; b.key = key; b.from = from; b.item = item; b.until = S.minute + dur;
        }

        // Çocuk ebeveynine nasıl seslenir: "Anne", "Baba" ya da ismiyle (JS: addr)
        public string Addr(ParentId pid, string kind)
        {
            var p = S.Parent(pid);
            string rl = p.look != null ? p.look.r : "n";
            var o = S.Parent(Other(pid)); // tek kişide Other = kendisi, o yüzden hep ismiyle
            string ro = o.look != null ? o.look.r : "n";
            if (rl == "n" || rl == ro) return p.name;
            return Loc.Get(kind + "_" + rl);
        }

        // Bildirim, değişkenlerle: NotifyV(p, "nDid", from, "item", "i_math")
        public void NotifyV(ParentId pid, string key, int from, params string[] kv)
        {
            if (S.solo && (pid == ParentId.B || from == (int)pid)) return;
            var e = new Notification { key = key, from = from, at = S.minute };
            for (int i = 0; i + 1 < kv.Length; i += 2) e.v.Add(new NVar { k = kv[i], val = kv[i + 1] });
            var inbox = S.Parent(pid).inbox;
            inbox.Insert(0, e);
            if (inbox.Count > 6) inbox.RemoveRange(6, inbox.Count - 6);
            Notified?.Invoke(pid, e);
        }

        public void BothV(string key, int from, params string[] kv)
        {
            foreach (var p in Parents()) NotifyV(p, key, from, kv);
        }

        void ApplyEff(EvEffect e, IEnumerable<ParentId> pids)
        {
            var s = Sch;
            if (e.kh != 0) s.kh += e.kh;
            if (e.act != 0) s.act = Clamp(s.act + e.act, 0, 100);
            if (e.all != 0) foreach (var k in Subjects) s.SetGrade(k, s.Grade(k) + e.all);
            if (e.rest != 0) foreach (var p in pids) Tire(p, e.rest);
        }

        // ---------------------------------------------------------------
        // Okula başlama ve haftalık program
        // ---------------------------------------------------------------
        SchoolItem Mk(string id, float at, string k) => new SchoolItem { k = k, id = id, at = at };

        void SortItems() => Sch.items.Sort((a, b) => a.at.CompareTo(b.at));

        void AddLessons()
        {
            var s = Sch;
            if (s.course != "")
            {
                float at = (s.d0 + 5) * 1440 + 14 * 60; // cumartesi 14:00 gösteri
                if (at > S.minute && s.Item("S-" + s.d0) == null)
                {
                    var sh = Mk("show", at, "S-" + s.d0);
                    sh.c = s.course;
                    s.items.Add(sh);
                }
            }
            for (int i = 0; i < Lessons.Length; i++)
            {
                float at = (s.d0 + Lessons[i].d) * 1440 + Lessons[i].m;
                if (at > S.minute) s.items.Add(Mk(s.course, at, "L" + i + "-" + s.d0));
            }
            if (s.course2 != "" && !s.burnOut)
                for (int i = 0; i < Lessons2.Length; i++)
                {
                    float at = (s.d0 + Lessons2[i].d) * 1440 + Lessons2[i].m;
                    if (at > S.minute) s.items.Add(Mk(s.course2, at, "M" + i + "-" + s.d0));
                }
            SortItems();
        }

        void BuildWeek(int d0)
        {
            var s = Sch;
            s.d0 = d0;
            s.items = new List<SchoolItem>();
            for (int i = 0; i < Week.Length; i++)
                s.items.Add(Mk(Week[i].id, (d0 + Week[i].d) * 1440 + Week[i].m, i + "-" + d0));
            if (s.course != "" && !s.burnOut) AddLessons();
        }

        // auto = true: 6. yaş gününde kendiliğinden. false: Ayarlar'daki "Okula geç" butonu.
        public void EnterSchool(bool auto)
        {
            S.stage = 3;
            S.sick = false;
            foreach (var t in S.tasks) t.isOpen = false;
            S.minute = (Today + 1) * 1440 + 420; // ertesi sabah 07:00
            var s = new SchoolState();
            var offers = new List<string>(Courses);
            Shuffle(offers);
            s.offers = offers.GetRange(0, 5);
            S.school = s;
            KidSay("kHi", 120);
            BuildWeek(Today);
            NotifyBoth("nBday", "", -1, 6);
            if (!auto)
            {
                S.born = S.minute - 6 * GameConstants.Year - 60;
                S.age = 6;
                S.gift.active = false;
                BirthdayReached?.Invoke(new BirthdayResult { age = 6, fromStage = 2, toStage = 3, demo = true });
            }
        }

        // Ayarlar: "Bebeğe dön" (sadece deneme için)
        public void LeaveSchoolDemo()
        {
            S.stage = 2;
            S.school = new SchoolState();
            S.born = S.minute - 2 * GameConstants.Year - 60;
            S.age = 2;
            S.gift.active = false;
            foreach (var t in S.tasks) t.nextAt = S.minute + 10;
        }

        // ---------------------------------------------------------------
        // Kamera nereyi gösteriyor (JS: camMode)
        // "school" okulda, "out" dışarıda, "away" arkadaşında, "host" misafir var,
        // "bed" uyku saati, "desk" ödev başında, "room" odasında
        // ---------------------------------------------------------------
        public bool SchoolDay()
        {
            int i = Today - Sch.d0;
            return S.stage == 3 && i >= 0 && i <= 4;
        }

        public bool InSchool() { float mm = MinOfDay; return SchoolDay() && mm >= 450 && mm < 870; } // 07:30-14:30

        public SchoolItem HomeworkOpen()
        {
            if (S.stage != 3 || Bedtime()) return null;
            foreach (var it in Sch.items)
                if (it.open && !it.done && !it.missed && IsHomework(ItemDef(it.id).type)) return it;
            return null;
        }

        public string CamMode()
        {
            if (S.stage != 3) return "baby";
            var s = Sch;
            if (s.outing.on && S.minute >= s.outing.from) return "out";
            if (InSchool() && !(s.sleep.on && S.minute >= s.sleep.from)) return "school";
            if ((s.sleep.on && S.minute >= s.sleep.from) || CareOn()) return "away";
            if ((s.host.on && S.minute >= s.host.from) || VisitOn()) return "host";
            if (Bedtime()) return "bed";
            if (HomeworkOpen() != null) return "desk";
            return "room";
        }

        public bool KidHome()
        {
            if (S.stage < 3) return true;
            string m = CamMode();
            return m == "room" || m == "desk" || m == "bed" || m == "host";
        }

        // Bakıcı bu işi yapabilir mi (JS: sitCan) - toplantı ve gösteri hariç
        public static bool SitterCan(SchoolItem it)
        {
            string t = ItemDef(it.id).type;
            return t == "drive" || t == "quiz" || t == "read" || t == "mc";
        }

        // ---------------------------------------------------------------
        // ANA DÖNGÜ (JS: schoolStep). Step() okul döneminde bunu çağırır.
        // ---------------------------------------------------------------
        void SchoolStep(float dg)
        {
            var s = Sch;
            SleepStep();
            OutStep();
            if (s.talk.on && S.minute > s.talk.until) s.talk.on = false;
            if (s.burnOut && S.minute >= s.burnAt + 120) KidChooses();

            // Oy verilmezse bir gün sonra ilk oy geçerli olur
            if (s.course == "" && s.vote.on && s.vote.at > 0 && S.minute >= s.vote.at + 1440)
            {
                var w = s.vote.A != "" ? ParentId.A : ParentId.B;
                string c = s.vote.Of(w);
                SetCourse(c);
                BothV("nVoteTimeout", (int)w, "item", "c_" + c);
            }

            // İlgilenmezsen bağ her gün biraz düşer
            foreach (var pid in Parents()) Bond(pid, -0.012f * dg);

            // Çocuğun sorusu
            if (s.nextEv == 0) s.nextEv = S.minute + 90;
            if (!s.ev.on && S.minute >= s.nextEv && !Bedtime() && !InSchool()) NewQuestion();
            if (s.ev.on && Bedtime()) s.ev.at = S.minute; // gece soru beklemede kalır
            if (s.ev.on && S.minute >= s.ev.at + (IsOutEv(s.ev.i) ? 30 : 120)) ResolveQuestion();

            // Haftanın işleri
            foreach (var it in s.items.ToArray())
            {
                if (it.done || it.missed) continue;
                if (it.id == "show")
                {
                    if (!it.warn && S.minute >= it.at - 60) { it.warn = true; BothV("nSoon", -1, "item", ItemKey(it)); }
                    if (!it.open && S.minute >= it.at) { it.open = true; BothV("nShowNow", -1, "item", ItemKey(it)); }
                    if (S.minute >= it.at + 120) ResolveShow(it);
                    continue;
                }
                // Evde misafir varken kurs/servis iptal
                if (ItemDef(it.id).type == "drive" && S.minute >= it.at - 30
                    && (VisitOn() || (s.host.on && S.minute >= s.host.from && S.minute < s.host.to)))
                {
                    it.missed = true;
                    it.cx = true;
                    if (IsLesson(it)) BothV("nCxGuest", -1, "item", ItemKey(it));
                    continue;
                }
                // Sahibi işteyse partnere geçer
                if (!S.solo && S.minute >= it.at - 30)
                {
                    ParentId? w = it.owner >= 0 ? (ParentId)it.owner : (AtWork(ParentId.A) ? ParentId.A : AtWork(ParentId.B) ? ParentId.B : (ParentId?)null);
                    if (w.HasValue && AtWork(w.Value) && !AtWork(Other(w.Value)))
                    {
                        it.owner = (int)Other(w.Value);
                        it.ho = true;
                        NotifyV((ParentId)it.owner, "nHandOverI", (int)w.Value, "item", ItemKey(it));
                    }
                }
                // Bakıcı varsa 5 dakika sonra yapar
                bool sit = SitterOn() && SitterCan(it);
                if (it.open && sit)
                {
                    if (it.sitAt == 0) it.sitAt = S.minute + 5;
                    if (S.minute >= it.sitAt) { SitterItem(it); continue; }
                }
                if (!it.warn && S.minute >= it.at - 30)
                {
                    it.warn = true;
                    if (!sit) ForWho(it, p => NotifyV(p, "nSoon", -1, "item", ItemKey(it)));
                }
                if (!it.open && S.minute >= it.at)
                {
                    it.open = true;
                    if (!sit) ForWho(it, p => NotifyV(p, it.owner >= 0 ? "nNow" : "nNowFree", -1, "item", ItemKey(it)));
                }
                if (S.minute >= it.at + (it.id == "pick" ? 30 : 60)) MissItem(it);
            }

            // Hafta bitti: yenisini kur
            if (s.items.Count > 0 && s.items.TrueForAll(i => i.done || i.missed)) BuildWeek(Today + 1);

            // Biri hiç ilgilenmiyorsa çocuk söyler
            int cA = 0, cB = 0;
            foreach (var i in s.items) { if (i.owner == 0) cA++; else if (i.owner == 1) cB++; }
            int n = cA + cB;
            if (n >= 3 && !s.bub.on && !S.solo)
            {
                var lo = cA < cB ? ParentId.A : ParentId.B;
                if ((lo == ParentId.A ? cA : cB) / (float)n <= 0.3f) KidSay("kUnfair", 180, (int)lo);
            }
            if (s.bub.on && S.minute > s.bub.until) s.bub.on = false;
        }

        void ForWho(SchoolItem it, Action<ParentId> f)
        {
            if (it.owner >= 0) f((ParentId)it.owner);
            else foreach (var p in Parents()) f(p);
        }

        // ---------------------------------------------------------------
        // Çocuğun soruları
        // ---------------------------------------------------------------
        void NewQuestion()
        {
            var s = Sch;
            int wn = PickWhen();
            var ow = OutWin();
            Func<int, bool> can = i =>
                IsOutEv(i) ? ow != null && ow.dur >= OutMin[Array.IndexOf(OutEv, i)]
                : i == HostEv ? (FriendsOk().Count > 0 && !s.host.on && wn >= 0)
                : i == SleepEv ? (!s.sleep.on && wn >= 0)
                : true;
            var pool = new List<int>();
            for (int i = 0; i < EvEffects.Length; i++) if (can(i) && !s.evUsed.Contains(i)) pool.Add(i);
            if (pool.Count == 0)
            {
                s.evUsed.RemoveAll(i => !can(i));
                for (int i = 0; i < EvEffects.Length; i++) if (can(i)) pool.Add(i);
            }
            if (pool.Count == 0) { s.nextEv = S.minute + 60; return; }

            int q = pool[rng.Next(pool.Count)];
            s.evUsed.Add(q);
            var e = new KidQuestion { on = true, i = q, at = S.minute };
            if (q == SleepEv || q == HostEv)
            {
                e.hasFr = true;
                e.fr = PickFr(q == HostEv);
                e.fr.when = wn;
            }
            if (IsOutEv(q))
            {
                float mx = q == 10 ? 150 : 120;
                e.hasFr = true;
                e.fr = PickFr(false);
                e.fr.dur = Math.Min(ow.dur, mx);
                e.fr.nx = ow.nx;
                e.fr.nt = ow.nt;
                e.fr.back = S.minute + e.fr.dur;
            }
            // İşte olan ebeveyne sorulmaz (ikisi de işteyse ikisine de sorulur)
            bool homeA = !AtWork(ParentId.A), homeB = !S.solo && !AtWork(ParentId.B);
            if (!homeA && !homeB) { homeA = true; homeB = !S.solo; }
            e.askA = homeA; e.askB = homeB;
            s.ev = e;
            KidSay("kQ", 60);
            foreach (var p in Parents()) if (e.Asks(p)) Notify(p, "nEv");
        }

        // Soru bu ebeveyne soruluyor mu ve henüz cevaplamadı mı
        public bool QuestionFor(ParentId pid) => Sch.ev.on && Sch.ev.Asks(pid) && !Bedtime();

        // Soruyu cevapla (JS: act "ans")
        public void Answer(ParentId pid, int opt)
        {
            var e = Sch.ev;
            if (S.stage != 3 || !e.on || e.Ans(pid) >= 0) return;
            e.SetAns(pid, opt);
            bool all = true;
            if (S.solo) all = true;
            else foreach (var q in Parents()) if (e.Asks(q) && e.Ans(q) < 0) all = false;
            if (all) ResolveQuestion();
            else Notify(Other(pid), "nAns", "", (int)pid);
        }

        void ResolveQuestion()
        {
            var s = Sch;
            var e = s.ev;
            int a = e.ansA, b = S.solo ? -1 : e.ansB;
            string key;
            int opt = -1, who = -1, upset = -1;
            s.talk.on = false;

            var ask = new List<ParentId>();
            foreach (var p in Parents())
                if (S.solo ? e.Ans(p) >= 0 : e.Asks(p)) ask.Add(p);
            foreach (var p in ask) Bond(p, e.Ans(p) >= 0 ? (a >= 0 && a == b ? 10 : 4) : -5);

            if (a >= 0 && b >= 0)
            {
                if (a == b)
                {
                    key = "evAgree";
                    opt = a;
                    ApplyEff(EvEffects[e.i][a], Parents());
                    s.kh += 5;
                    NotifyBoth("nEvAgree");
                }
                else
                {
                    key = "evDis";
                    s.kh -= 5;
                    int ka = EvEffects[e.i][a].kh, kb = EvEffects[e.i][b].kh;
                    if (ka != kb)
                    {
                        var up = ka < kb ? ParentId.A : ParentId.B; // daha az sevdiği cevabı verene küser
                        upset = (int)up;
                        Bond(up, -8);
                        Bond(Other(up), 3);
                        KidSay("kUpset", 300, upset);
                    }
                    s.talk = new ParentTalk { on = true, i = e.i, hasFr = e.hasFr, fr = e.fr.Copy(), aA = a, aB = b, until = S.minute + 480 };
                    NotifyBoth("nEvDis");
                }
            }
            else if (a >= 0 || b >= 0)
            {
                var w = a >= 0 ? ParentId.A : ParentId.B;
                who = (int)w;
                opt = e.Ans(w);
                key = S.solo ? "evSolo" : ask.Count == 1 ? "evHome" : "evOne";
                ApplyEff(EvEffects[e.i][opt], new[] { w });
            }
            else
            {
                key = "evNone";
                s.kh -= 10;
                NotifyBoth("nEvNone");
            }
            s.kh = Clamp(s.kh, 0, 100);
            s.evRes = new KidAnswer { on = true, i = e.i, hasFr = e.hasFr, fr = e.fr.Copy(), key = key, opt = opt, who = who, upset = upset };
            if (opt >= 0) AfterDecision(e.i, opt, e.hasFr ? e.fr.Copy() : null);
            s.ev = new KidQuestion();
            s.nextEv = S.minute + 200 + rng.Next(120);
        }

        // Farklı cevap verince ortak karar (JS: tprop, trej, tacc)
        public void TalkPropose(ParentId pid, int opt)
        {
            var t = Sch.talk;
            if (S.stage != 3 || !t.on || t.prop >= 0) return;
            t.prop = opt;
            t.by = (int)pid;
            Notify(Other(pid), "nTalkProp", "", (int)pid);
        }

        public void TalkReject(ParentId pid)
        {
            var t = Sch.talk;
            if (S.stage != 3 || !t.on || t.by < 0 || t.by == (int)pid) return;
            t.on = false;
            Notify(Other(pid), "nTalkNo", "", (int)pid);
        }

        public void TalkAccept(ParentId pid)
        {
            var s = Sch;
            var t = s.talk;
            if (S.stage != 3 || !t.on || t.by < 0 || t.by == (int)pid) return;
            int j = t.prop;
            ApplyEff(EvEffects[t.i][j], Parents());
            s.kh = Math.Min(100, s.kh + 5);
            foreach (var q in Parents()) Bond(q, s.evRes.on && s.evRes.upset == (int)q ? 8 : 4);
            s.evRes = new KidAnswer { on = true, i = t.i, hasFr = t.hasFr, fr = t.fr.Copy(), key = "evTalk", opt = j };
            AfterDecision(t.i, j, t.hasFr ? t.fr.Copy() : null);
            s.talk = new ParentTalk();
            KidSay("kTalked", 240);
            NotifyBoth("nTalkOk");
        }

        // ---------------------------------------------------------------
        // Ödev, kurs, toplantı
        // ---------------------------------------------------------------

        // Üstlen / vazgeç (sadece iki kişilik modda; tek kişide buton yok)
        public bool CanClaim(ParentId pid, SchoolItem it) => !S.solo && it != null && it.owner < 0 && !it.open && !it.done && !it.missed && it.id != "show";

        public void Claim(ParentId pid, string k)
        {
            var it = Sch.Item(k);
            if (!CanClaim(pid, it)) return;
            it.owner = (int)pid;
            NotifyV(Other(pid), "nClaim", (int)pid, "item", ItemKey(it));
        }

        public void Unclaim(ParentId pid, string k)
        {
            var it = Sch.Item(k);
            if (it != null && it.owner == (int)pid && !it.open) it.owner = -1;
        }

        // Bu ebeveyn bu işi şu an yapabilir mi (JS: act "sdo" şartı)
        public bool CanDoItem(ParentId pid, SchoolItem it) =>
            S.stage == 3 && it != null && it.id != "show" && it.open && !it.done && !it.missed
            && (it.owner < 0 || it.owner == (int)pid)
            && !(!S.solo && AtWork(pid) && !AtWork(Other(pid)));

        // Araba ya da toplantı: hemen tamamlanır (ekranda 3 sn araba animasyonu)
        // Ödevler: arayüz mini oyunu açar, bitince FinishItem çağırır.
        public void FinishItem(ParentId pid, string k)
        {
            var s = Sch;
            var it = s.Item(k);
            if (it == null || it.done || it.missed || it.id == "show") return;
            it.done = true;
            it.by = PidS(pid);
            var def = ItemDef(it.id);
            string sk = def.sk;

            // İki kursa gidiyorsa her ders yorgunluğu artırır
            if (IsLesson(it) && s.course2 != "")
            {
                s.burn += 25;
                if (s.burn >= 100) Burnout();
                else if (s.burn >= 50) KidSay("kTiredC", 240);
            }
            // Kursa götürdün: 1,5 saat sonra almaya gitmek gerekir
            if (def.type == "drive" && it.id != "pick")
            {
                var pk = Mk("pick", it.at + 90, "P" + it.k);
                pk.owner = (int)pid;
                s.items.Add(pk);
                SortItems();
            }
            if (it.id == "meet") MeetingResult(true);
            if (s.HasGrade(sk)) s.SetGrade(sk, s.Grade(sk) + (S.Parent(pid).bond < 30 ? 5 : 10));
            Bond(pid, 8);
            float b4 = s.act;
            if (sk == "act")
            {
                s.act = Math.Min(100, s.act + 12);
                if (b4 < 50 && s.act >= 50) BothV("nMile50", -1, "item", "c_" + s.course);
                if (b4 < 100 && s.act >= 100) BothV("nMile100", -1, "item", "c_" + s.course);
            }
            s.kh = Math.Min(100, s.kh + 8);
            AddPoints(pid, 15);
            Tire(pid, RestOf(def.type));
            KidSay("kThanks", 120, (int)pid);
            NotifyV(Other(pid), "nDid", (int)pid, "item", ItemKey(it));
        }

        // Ödev mini oyunu için sorular (JS: startGame içindeki quiz/mc)
        public List<HomeworkQ> MakeQuestions(SchoolItem it)
        {
            var list = new List<HomeworkQ>();
            if (ItemDef(it.id).type == "quiz")
            {
                for (int n = 0; n < 3; n++)
                {
                    int a = 2 + rng.Next(8), b = 2 + rng.Next(8), r = a + b;
                    var o = new List<int> { r };
                    while (o.Count < 3)
                    {
                        int x = r + rng.Next(7) - 3;
                        if (x == 0) x = r + 4;
                        if (!o.Contains(x)) o.Add(x);
                    }
                    Shuffle(o);
                    var q = new HomeworkQ { a = a, b = b, right = r.ToString() };
                    foreach (var x in o) q.opts.Add(x.ToString());
                    list.Add(q);
                }
            }
            else if (Loc.QuestionBank.TryGetValue(it.id, out var bank))
            {
                var all = new List<string[]>(bank);
                Shuffle(all);
                for (int n = 0; n < 3 && n < all.Count; n++)
                {
                    var row = all[n];
                    var q = new HomeworkQ { txt = row[0], right = row[1] };
                    q.opts.AddRange(new[] { row[1], row[2], row[3] });
                    Shuffle(q.opts);
                    list.Add(q);
                }
            }
            return list;
        }

        void MissItem(SchoolItem it)
        {
            var s = Sch;
            var def = ItemDef(it.id);
            int o = it.owner;
            it.missed = true;
            if (def.type == "drive")
            {
                // Çocuğu götürmeyi/almayı unutmak: ağır ceza
                if (o >= 0)
                {
                    Bond((ParentId)o, -20);
                    LosePoints((ParentId)o, 30);
                    Bond(Other((ParentId)o), -5);
                }
                else
                    foreach (var p in Parents()) { Bond(p, -12); LosePoints(p, 15); }
                s.kh = Math.Max(0, s.kh - 30);
                s.act = Math.Max(0, s.act - 10);
                KidSay(it.id == "pick" ? "kForgotPick" : "kForgotGo", 300, o);
                foreach (var p in Parents())
                    NotifyV(p, it.id == "pick" ? "nForgotPick" : "nForgotGo", o >= 0 ? o : (int)p, "item", ItemKey(it));
            }
            else if (def.type == "attend")
            {
                if (o >= 0) Bond((ParentId)o, -6);
                s.kh = Math.Max(0, s.kh - 15);
                KidSay("kMissed");
                BothV("nMissed", -1, "item", ItemKey(it));
                MeetingResult(false);
            }
            else
            {
                // Ödev: hafif ceza
                if (o >= 0) Bond((ParentId)o, -2);
                s.kh = Math.Max(0, s.kh - 3);
                if (s.HasGrade(def.sk)) s.SetGrade(def.sk, s.Grade(def.sk) - 5);
                KidSay("kHwMiss");
                BothV("nMissed", -1, "item", ItemKey(it));
            }
        }

        void SitterItem(SchoolItem it)
        {
            var s = Sch;
            bool miss = rng.NextDouble() < 0.2;
            it.done = true;
            it.by = "sitter";
            if (IsLesson(it))
            {
                s.act = Math.Min(100, s.act + (miss ? 4 : 10));
                s.items.Add(Mk("pick", it.at + 90, "P" + it.k));
                SortItems();
            }
            var def = ItemDef(it.id);
            bool hw = def.type != "drive";
            if (hw && s.HasGrade(def.sk)) s.SetGrade(def.sk, s.Grade(def.sk) + (miss ? -2 : 6));
            if (miss && !hw)
            {
                if (it.id == "pick") s.kh = Math.Max(0, s.kh - 8);
                else s.act = Math.Max(0, s.act - 5);
            }
            BothV(miss ? "nSitMissI" : "nSitDidI", -1, "item", ItemKey(it),
                  "m", miss ? (hw ? "sm_hw" : it.id == "pick" ? "sm_pick" : "sm_drive") : "");
        }

        void MeetingResult(bool att)
        {
            var s = Sch;
            float avg = 0;
            foreach (var k in Subjects) avg += s.Grade(k);
            avg /= 5;
            string weak = "math";
            foreach (var k in Subjects) if (s.Grade(k) < s.Grade(weak)) weak = k;
            float gw = s.Grade(weak);
            string res = avg >= 75 && gw >= 55 ? "Good" : avg >= 55 && gw >= 40 ? "Ok" : "Bad";
            if (!att && res != "Bad") res = res == "Good" ? "Ok" : "Bad";
            s.meet = new MeetResult { on = true, res = res, weak = weak, att = att };
            s.kh = Clamp(s.kh + (res == "Good" ? 10 : res == "Bad" ? -10 : 0), 0, 100);
            if (res != "Ok") KidSay(res == "Good" ? "kGoodMeet" : "kBadMeet", 240);
            BothV("nMeet" + res, -1, "item", "s_" + weak);
        }

        // ---------------------------------------------------------------
        // Gösteri (her hafta sonu, kurs seçildiyse)
        // ---------------------------------------------------------------
        public bool CanGoShow(ParentId pid, SchoolItem it) =>
            S.stage == 3 && it != null && it.id == "show" && it.open && !it.done && !it.missed && !it.Att(pid);

        public void ShowGo(ParentId pid, string k)
        {
            var it = Sch.Item(k);
            if (!CanGoShow(pid, it)) return;
            it.SetAtt(pid);
            Tire(pid, 10);
            NotifyV(Other(pid), "nShowGo", (int)pid, "item", ItemKey(it));
        }

        void ResolveShow(SchoolItem it)
        {
            var s = Sch;
            var at = new List<ParentId>();
            foreach (var q in Parents()) if (it.Att(q)) at.Add(q);
            int n = at.Count;
            double r = s.act + rng.NextDouble() * 40;
            string res = Loc.T(r >= 95 ? "r1" : r >= 55 ? "r2" : "r3", ("baby", S.babyName));
            it.done = n > 0;
            it.missed = n == 0;
            it.by = n > 0 ? PidS(at[0]) : "";
            s.act = Math.Min(100, s.act + 5);
            if (n == 2 || (S.solo && n == 1))
            {
                s.kh = Math.Min(100, s.kh + 15);
                if (S.solo)
                {
                    Bond(ParentId.A, 10);
                    KidSay("kShow1", 240, 0);
                    BothV("nShow", -1, "item", ItemKey(it), "res", res + " " + Loc.T("nShowSolo", ("baby", S.babyName)));
                    return;
                }
                foreach (var q in Parents()) Bond(q, 10);
                KidSay("kShow2", 240);
                BothV("nShow", -1, "item", ItemKey(it), "res", res + " " + Loc.T("nShowBoth", ("baby", S.babyName)));
            }
            else if (n == 1)
            {
                var q = at[0];
                s.kh = Math.Min(100, s.kh + 8);
                Bond(q, 10);
                Bond(Other(q), -4);
                KidSay("kShow1", 240, (int)q);
                BothV("nShow", -1, "item", ItemKey(it), "res", res + " " + Loc.T("nShowOne", ("name", S.Parent(q).name)));
            }
            else
            {
                s.kh = Math.Max(0, s.kh - 20);
                foreach (var q in Parents()) Bond(q, -8);
                KidSay("kShow0", 300);
                BothV("nShowNone", -1, "item", ItemKey(it));
            }
        }

        // ---------------------------------------------------------------
        // Kurs seçimi
        // ---------------------------------------------------------------
        void SetCourse(string id, string id2 = "")
        {
            var s = Sch;
            s.course = id;
            s.course2 = id2 ?? "";
            s.burn = 0;
            s.burnOut = false;
            s.vote = new CourseVote();
            AddLessons();
        }

        // Kurs seç (JS: vote). Tek kişide direkt seçilir.
        public void Vote(ParentId pid, string id)
        {
            var s = Sch;
            if (S.stage != 3 || s.course != "") return;
            if (S.solo)
            {
                SetCourse(id);
                AddPoints(pid, 5);
                KidSay("kAgreeC", 240, -1, "c_" + id);
                return;
            }
            var v = s.vote;
            if (!v.on) { v.on = true; v.A = v.B = ""; v.at = 0; }
            var o = Other(pid);
            bool first = v.Of(o) == "";
            v.Set(pid, id);
            if (first)
            {
                v.at = S.minute;
                NotifyV(o, "nVote", (int)pid, "item", "c_" + id);
                return;
            }
            if (v.A == v.B)
            {
                SetCourse(id);
                foreach (var p in Parents()) { Bond(p, 5); AddPoints(p, 10); }
                s.kh = Math.Min(100, s.kh + 5);
                KidSay("kAgreeC", 240, -1, "c_" + id);
                BothV("nCourseAgree", -1, "item", "c_" + id);
                return;
            }
            // Farklı seçtiniz: çocuk ikisine de gider, zamanla yorulur
            string a = v.A, b = v.B;
            SetCourse(a, b);
            KidSay("kBoth", 300);
            NotifyV(ParentId.A, "nBoth", -1, "item", "c_" + a, "sub", "c_" + b);
            NotifyV(ParentId.B, "nBoth", -1, "item", "c_" + b, "sub", "c_" + a);
        }

        // "Tüm kursları göster"
        public void ShowAllCourses()
        {
            var s = Sch;
            s.offers = new List<string>(Courses);
            if (s.cust != "") s.offers.Add("custom");
        }

        // Kendi kursunu yaz (JS: cadd). En az 2, en fazla 20 harf.
        public bool AddCustomCourse(ParentId pid, string name)
        {
            var s = Sch;
            if (S.stage != 3 || s.course != "") return false;
            name = (name ?? "").Trim();
            if (name.Length > 20) name = name.Substring(0, 20);
            if (name.Length < 2) return false;
            s.cust = name;
            Loc.Custom = name;
            if (!s.offers.Contains("custom")) s.offers.Add("custom");
            Vote(pid, "custom");
            return true;
        }

        void Burnout()
        {
            var s = Sch;
            s.burnOut = true;
            KidSay("kBurn", 120);
            s.kh = Math.Max(0, s.kh - 25);
            s.act = Math.Max(0, s.act - 15);
            foreach (var k in Subjects) s.SetGrade(k, s.Grade(k) - 10);
            NotifyBoth("nBurn");
            s.burnAt = S.minute;
        }

        // Tükendikten 2 saat sonra çocuk daha çok sevdiği kursu seçer (rastgele)
        void KidChooses()
        {
            var s = Sch;
            if (s.course2 == "") return;
            string keep = rng.NextDouble() < 0.5 ? s.course : s.course2;
            string drop = keep == s.course ? s.course2 : s.course;
            s.items.RemoveAll(i => IsLesson(i) && !i.done && !i.missed);
            s.course = keep;
            s.course2 = "";
            s.burn = 0;
            s.burnOut = false;
            s.lastDrop = drop;
            AddLessons();
            s.kh = Math.Min(100, s.kh + 10);
            KidSay("kKeep", 360, -1, "c_" + keep);
            BothV("nKeep", -1, "item", "c_" + keep, "sub", "c_" + drop);
        }

        // ---------------------------------------------------------------
        // Diğer eylemler
        // ---------------------------------------------------------------

        // "Birlikte vakit geçir" (JS: act "qt"), günde bir kez
        public bool CanQualityTime(ParentId pid) =>
            S.stage == 3 && S.Parent(pid).qtDay != Today && KidHome() && !AtWork(pid);

        public void QualityTime(ParentId pid)
        {
            if (!CanQualityTime(pid)) return;
            S.Parent(pid).qtDay = Today;
            Bond(pid, 15);
            Tire(pid, 10);
        }

        // Okul çağında yatmadan masal (JS: act "lull", stage 3). 9 yaşından sonra yok.
        public bool CanBedtimeStory(ParentId pid) =>
            S.stage == 3 && S.age < 9 && !(S.Parent(pid).lullAt > S.minute - 600);

        public void BedtimeStory(ParentId pid)
        {
            if (!CanBedtimeStory(pid)) return;
            S.Parent(pid).lullAt = S.minute;
            Sch.kh = Math.Min(100, Sch.kh + 3);
            Bond(pid, 2);
            Notify(Other(pid), "nStory", "", (int)pid);
        }

        public void ToggleLamp() => S.lamp = !S.lamp;

        // Çocuğun yüz ifadesi okul döneminde (JS: mood, stage 3)
        string SchoolMood() => Night ? "sleep" : Sch.kh < 35 ? "fussy" : "happy";

        // Okul mağaza ödülleri: özel ders, ödev yardımı, kantin (JS: reward)
        bool SchoolReward(ParentId pid, string item)
        {
            var s = Sch;
            if (item.StartsWith("tutor:"))
            {
                string k = item.Substring(6);
                s.SetGrade(k, s.Grade(k) + 20);
                BothV("nTutor", -1, "item", "s_" + k);
                return true;
            }
            if (item.StartsWith("tutorhw:"))
            {
                var it = s.Item(item.Substring(8));
                if (it != null && it.open && !it.done && !it.missed)
                {
                    it.done = true;
                    it.by = "tutor";
                    string sk = ItemDef(it.id).sk;
                    if (s.HasGrade(sk)) s.SetGrade(sk, s.Grade(sk) + 10);
                    BothV("nTutorHw", -1, "item", ItemKey(it));
                }
                return true;
            }
            if (item == "lunch")
            {
                if (S.stage == 3 && s.lunch.st == "none")
                {
                    s.lunch.st = "canteen";
                    NotifyBoth("nLunchBuy", "", (int)pid);
                }
                return true;
            }
            return false;
        }
    }
}
