// ============================================================================
// SchoolFriends.cs  -  Okul döneminde arkadaşlar, yatı, misafir, beslenme
// ----------------------------------------------------------------------------
// Web oyunundaki karşılıkları:
//   pickFr, kidFree, mornEnd, nightBusy, pickWhen   yardımcılar
//   outWin/outStep          arkadaşla dışarı çıkma (dondurma, bisiklet, park, sinema)
//   afterDecision           soruya "evet" denince yatı/misafir/dışarı çıkma planlanır
//   careWin/askCare/careStep  arkadaş aileden "işteyken bakar mısınız" ricası,
//                           onların "bu akşam bakar mısınız" ricası (ask2/visit)
//   sleepStep/fetchKid/calmKid/hangKid  yatıda gece yarısı telefonu
//   warnKids                misafir çocukla gece uyumayınca uyarmak
//   lunchStep, act "lunch"  okul beslenmesi
// Bu dosya da GameRules sınıfının devamı ("partial").
// ============================================================================
using System;
using System.Collections.Generic;

namespace YourTurnBaby.Core
{
    // Dışarı çıkma için uygun zaman (JS: outWin sonucu)
    public class OutWindow
    {
        public float dur, back, nt = -1;
        public string nx = "";
    }

    // Arkadaş ailenin bakabileceği zaman (JS: careWin sonucu)
    public class CareWindow
    {
        public float from, to;
        public int when;
    }

    public partial class GameRules
    {
        // Kabul edilmiş arkadaş aileler (JS: frOk)
        public List<FriendFamily> FriendsOk() => S.friends.FindAll(f => f.pendUntil == 0);

        // Soruda adı geçecek arkadaş: arkadaş ailenin çocuğu ya da rastgele sınıf arkadaşı
        KidFriend PickFr(bool host)
        {
            var ok = FriendsOk();
            if (ok.Count > 0 && (host || rng.NextDouble() < 0.65))
            {
                var f = ok[rng.Next(ok.Count)];
                return new KidFriend { n = f.kid, f = f.id };
            }
            return new KidFriend { n = Loc.Kids[rng.Next(Loc.Kids.Length)], f = "" };
        }

        // from-to arasında çocuğun boş olduğu ilk an (kurs/servis bitince), 15 dk'ya yuvarlanır
        float KidFree(float from, float to)
        {
            float e = from;
            foreach (var it in Sch.items)
            {
                if (it.done || it.missed) continue;
                string t = ItemDef(it.id).type;
                if (t != "drive" && it.id != "show") continue;
                float en = it.at + (it.id == "pick" ? 15 : it.id == "show" ? 120 : IsLesson(it) ? 105 : 15);
                if (it.at < to && en > e) e = en;
            }
            return (float)Math.Ceiling(e / 15) * 15;
        }

        // Yatı ertesi sabah ne zaman biter: okul günü 07:00, hafta sonu 10:00
        float MornEnd(int d)
        {
            int w = (d - Sch.d0) % 7;
            return d * 1440 + (w >= 0 && w < 5 ? 7 * 60 : 10 * 60);
        }

        // O gece zaten yatı ya da misafir var mı
        bool NightBusy(int d)
        {
            var s = Sch;
            return (s.sleep.on && (int)(s.sleep.from / 1440) == d) || (s.host.on && (int)(s.host.from / 1440) == d);
        }

        // Yatı için uygun gece: 0 bu gece, 1 yarın, 2 iki gün sonra, -1 yok
        int PickWhen()
        {
            int d = Today;
            float h = MinOfDay;
            var ok = new List<int>();
            for (int w = 0; w < 3; w++) if (!NightBusy(d + w) && (w > 0 || h < 19 * 60)) ok.Add(w);
            if (ok.Count == 0) return -1;
            if (ok[0] == 0 && rng.NextDouble() < 0.5) return 0;
            var f = ok.FindAll(w => w > 0);
            return f.Count > 0 ? f[rng.Next(f.Count)] : ok[0];
        }

        OutWindow OutWin()
        {
            var s = Sch;
            int d = Today;
            float h = MinOfDay;
            if (h < 10 * 60 || h >= 18 * 60 + 30 || s.outing.on || CamMode() != "room") return null;
            SchoolItem nx = null;
            foreach (var it in s.items)
                if (!it.done && !it.missed && it.at > S.minute && (nx == null || it.at < nx.at)) nx = it;
            bool nxToday = nx != null && nx.at < (d + 1) * 1440;
            float lim = Math.Min(nxToday ? nx.at - 20 : 1e12f, d * 1440 + 19 * 60 + 30);
            float dur = Math.Min(150, (float)Math.Floor((lim - S.minute) / 30) * 30);
            if (dur < 30) return null;
            return new OutWindow { dur = dur, back = S.minute + dur, nx = nxToday ? ItemKey(nx) : "", nt = nx != null ? nx.at : -1 };
        }

        void OutStep()
        {
            var o = Sch.outing;
            if (o.on && S.minute >= o.to)
            {
                o.on = false;
                KidSay("kBack", 180);
                NotifyBoth("nOutBack");
            }
        }

        // Soruya ilk seçenekle ("evet") cevap verilince plan yapılır
        void AfterDecision(int i, int opt, KidFriend fr)
        {
            if (opt != 0 || S.stage != 3) return;
            var s = Sch;
            if (IsOutEv(i))
            {
                if (fr == null || s.outing.on) return;
                float to = Math.Min(S.minute + fr.dur, fr.back);
                if (to - S.minute < 20 || CamMode() != "room") return;
                s.outing = new Outing { on = true, fr = fr, i = i, from = S.minute, to = to };
                Cue("walk"); // ayak sesleri
                BothV("nOutGo", -1, "fr", fr.n, "back", TimeUtil.Format(to));
                return;
            }
            int w = fr != null && fr.when >= 0 ? fr.when : 0;
            if (NightBusy(Today + w) || (w == 0 && MinOfDay >= 22 * 60))
            {
                int w2 = PickWhen();
                if (w2 < 0) return;
                w = w2;
            }
            int d = Today + w;
            float start = w == 0 ? d * 1440 + (MinOfDay < 20 * 60 ? 20 * 60 : MinOfDay + 30) : d * 1440 + 20 * 60;
            float from = KidFree(start, (d + 1) * 1440);
            if (fr == null) fr = PickFr(i == HostEv);
            if (i == HostEv)
            {
                s.host = new HostNight { on = true, fr = fr, from = from, to = MornEnd(d + 1), awake = rng.NextDouble() < 0.5 };
                BothV(w > 0 ? "nHostGoF" : "nHostGo", -1, "fr", fr.n, "when", Loc.Get("wh" + w));
                return;
            }
            if (i != SleepEv) return;
            s.sleep = new Sleepover
            {
                on = true, fr = fr, from = from, to = MornEnd(d + 1),
                call = rng.NextDouble() < 0.45 ? d * 1440 + 23 * 60 + rng.Next(240) : -1,
            };
            BothV(w > 0 ? "nSleepGoF" : "nSleepGo", -1, "when", Loc.Get("wh" + w));
        }

        // Çocuk arkadaş ailede mi (JS: careOn), arkadaşın çocuğu bizde mi (JS: visitOn)
        public bool CareOn() => S.stage == 3 && Sch.care2.on && S.minute >= Sch.care2.from && S.minute < Sch.care2.to;
        public bool VisitOn() => S.stage == 3 && Sch.visit.on && S.minute >= Sch.visit.from && S.minute < Sch.visit.to;
        public bool DateOn() => CareOn() && Sch.care2.kind == "night"; // baş başa akşam

        // Kamerada görünen misafir/ev sahibi arkadaş (JS: awayZ, hostZ)
        public KidFriend AwayFriend() => Sch.sleep.on && S.minute >= Sch.sleep.from ? Sch.sleep.fr : Sch.care2.fr;
        public KidFriend HostFriend() => Sch.host.on && S.minute >= Sch.host.from ? Sch.host.fr : Sch.visit.fr;
        public bool AwayCalling() => Sch.sleep.on && S.minute >= Sch.sleep.from && Sch.sleep.called > 0;

        // Arkadaş aileye ne zaman rica edilebilir (JS: careWin)
        public CareWindow CareWin(string kind)
        {
            int d = Today;
            float mm = MinOfDay;
            if (kind == "night")
            {
                int dd = mm < 18 * 60 + 30 ? d : d + 1;
                float f0 = KidFree(dd * 1440 + 19 * 60, dd * 1440 + 23 * 60);
                return f0 <= dd * 1440 + 21 * 60 ? new CareWindow { from = f0, to = dd * 1440 + 23 * 60, when = dd - d } : null;
            }
            if (!Overlap(out float a, out float b)) return null;
            float from = Math.Max(S.minute + 20, d * 1440 + a * 60), to = d * 1440 + b * 60;
            return to - from >= 60 ? new CareWindow { from = from, to = to, when = 0 } : null;
        }

        public bool CareBusy() => Sch.req.on || Sch.care2.on;

        public bool CanAskCare(string fid, string kind)
        {
            if (S.stage != 3 || CareBusy()) return false;
            var f = FindFriend(fid);
            if (f == null || f.pendUntil > 0) return false;
            var w = CareWin(kind);
            return w != null && !(kind == "night" && NightBusy(Today + w.when));
        }

        // "İşteyken bakar mısınız?" / "Yemeğe çıkıyoruz" (JS: askCare)
        public void AskCare(ParentId pid, string fid, string kind)
        {
            if (!CanAskCare(fid, kind)) return;
            var w = CareWin(kind);
            Sch.req = new FriendCare { on = true, fid = fid, kind = kind, from = w.from, to = w.to, when = w.when, at = S.minute, by = (int)pid };
            BothV("nCareAsk", -1, "fam", FindFriend(fid).FamilyName);
        }

        // Arkadaş ailenin ricası: "bu akşam çocuğumuza bakar mısınız?" (JS: faskY / faskN)
        public void FriendAskYes(ParentId pid)
        {
            var s = Sch;
            if (S.stage != 3 || !s.ask2.on) return;
            var a2 = s.ask2;
            var f = FindFriend(a2.fid);
            s.ask2 = new FriendVisit();
            if (f == null) return;
            s.visit = new FriendVisit { on = true, fr = new KidFriend { n = f.kid, f = f.id }, from = KidFree(a2.from, a2.to), to = a2.to };
            Bond(pid, 2);
            BothV("nFrAskOk", (int)pid, "fam", f.FamilyName, "kid", f.kid);
        }

        public void FriendAskNo(ParentId pid)
        {
            var s = Sch;
            if (S.stage != 3 || !s.ask2.on) return;
            var f = FindFriend(s.ask2.fid);
            s.ask2 = new FriendVisit();
            if (f == null) return;
            f.fav -= 0.5f;
            BothV("nFrAskNo", (int)pid, "fam", f.FamilyName);
        }

        // ---------------------------------------------------------------
        // Beslenme (JS: lunchStep). 05:00-07:30 arası hazırlanmalı.
        // ---------------------------------------------------------------
        void LunchStep()
        {
            var s = Sch;
            int d = Today;
            float mm = MinOfDay;
            if (!SchoolDay()) return;
            if (s.lunch.d != d) s.lunch = new Lunchbox { d = d, st = "todo" };
            var l = s.lunch;
            if (mm >= 870 && mm < 900 && s.bellD != d) { s.bellD = d; Cue("bell"); } // okul zili
            if (l.st == "todo" && mm >= 390 && !l.warn)
            {
                l.warn = true;
                if (SitterOn()) l.sit = true;
                else NotifyBoth("nLunchSoon");
            }
            if (l.st == "todo" && l.sit && mm >= 400) { l.st = "made"; l.by = "sitter"; NotifyBoth("nLunchSit"); }
            if (l.st == "todo" && mm >= 450) { l.st = "none"; NotifyBoth("nLunchMiss"); }
            if (l.st == "none" && mm >= 720 && !l.w2) { l.w2 = true; NotifyBoth("nLunchNow"); }
            if (l.st == "none" && mm >= 795)
            {
                l.st = "hungry";
                s.kh = Math.Max(0, s.kh - 10);
                foreach (var q in Parents()) Bond(q, -3);
                NotifyBoth("nLunchHungry");
            }
            if (l.st == "hungry" && mm >= 870 && !l.said) { l.said = true; KidSay("kHungry", 180); }
        }

        public bool CanMakeLunch() => S.stage == 3 && SchoolDay() && Sch.lunch.d == Today && Sch.lunch.st == "todo";

        public void MakeLunch(ParentId pid)
        {
            if (!CanMakeLunch()) return;
            var l = Sch.lunch;
            l.st = "made";
            l.by = PidS(pid);
            Tire(pid, 3);
            Bond(pid, 2);
            Notify(Other(pid), "nLunchMade", "", (int)pid);
        }

        // ---------------------------------------------------------------
        // Arkadaş aileyle bakım ricaları (JS: careStep)
        // ---------------------------------------------------------------
        void CareStep()
        {
            LunchStep();
            var s = Sch;
            var r = s.req;
            if (r.on && S.minute >= r.at + 15)
            {
                var f = FindFriend(r.fid);
                s.req = new FriendCare();
                if (f != null && S.minute < r.to - 30)
                {
                    // Daha önce iyilik yaptıysanız kabul etme ihtimali artar
                    double p = Math.Max(0.15, Math.Min(0.95, 0.6 + 0.15 * f.fav));
                    if (rng.NextDouble() < p)
                    {
                        s.care2 = new FriendCare { on = true, fr = new KidFriend { n = f.kid, f = f.id }, from = Math.Max(r.from, S.minute), to = r.to, kind = r.kind };
                        BothV("nCareOk", -1, "fam", f.FamilyName, "t", TimeUtil.Format(r.from));
                    }
                    else BothV("nCareNo", -1, "fam", f.FamilyName);
                }
            }
            var c = s.care2;
            if (c.on && !c.gone && S.minute >= c.from && S.minute < c.to) { c.gone = true; Cue("car"); }
            if (c.on && S.minute >= c.to)
            {
                s.care2 = new FriendCare();
                var f = FindFriend(c.fr.f);
                if (f != null) f.fav -= 1;
                KidSay("kBack", 180);
                string fam = f != null ? f.FamilyName : "";
                if (c.kind == "night")
                {
                    foreach (var q in Parents())
                    {
                        S.Parent(q).rest = Math.Min(100, S.Parent(q).rest + 20);
                        Bond(q, 3);
                    }
                    S.happy = Math.Min(100, S.happy + 15);
                    KidSay("kHappy", 180);
                    BothV("nDateBack", -1, "fam", fam);
                }
                else BothV("nCareBack", -1, "fam", fam);
            }
            var a = s.ask2;
            if (a.on && S.minute >= a.from)
            {
                s.ask2 = new FriendVisit();
                var f = FindFriend(a.fid);
                if (f != null)
                {
                    f.fav -= 0.5f;
                    BothV("nFrAskMiss", -1, "fam", f.FamilyName);
                }
            }
            var v = s.visit;
            if (v.on && S.minute >= v.to)
            {
                s.visit = new FriendVisit();
                var f = FindFriend(v.fr.f);
                if (f != null)
                {
                    f.fav += 1;
                    BothV("nVisitThx", -1, "fam", f.FamilyName);
                }
                s.kh = Math.Min(100, s.kh + 5);
            }
            // Arada bir arkadaş aile rica eder (12:00-17:00 arası, 1-2 günde bir)
            int h = HourNow;
            var ok = FriendsOk();
            if (!s.ask2.on && !s.visit.on && ok.Count > 0 && h >= 12 && h < 17 && S.minute >= s.nextAsk)
            {
                if (s.nextAsk > 0)
                {
                    int d = Today;
                    if (!NightBusy(d) && !s.care2.on)
                    {
                        var f = ok[rng.Next(ok.Count)];
                        s.ask2 = new FriendVisit { on = true, fid = f.id, from = d * 1440 + 18 * 60, to = d * 1440 + 22 * 60, at = S.minute };
                        BothV("nFrAsk", -1, "fam", f.FamilyName, "kid", f.kid);
                    }
                }
                s.nextAsk = S.minute + 1440 + rng.Next(1440);
            }
        }

        // ---------------------------------------------------------------
        // Yatı ve misafir geceleri (JS: sleepStep)
        // ---------------------------------------------------------------
        void SleepStep()
        {
            CareStep();
            var s = Sch;
            var z = s.sleep;
            if (z.on && !z.gone && S.minute >= z.from && S.minute < z.to) { z.gone = true; Cue("car"); }

            // Misafir çocukla gece uyumazlarsa
            int hh = HourNow;
            if (s.host.on && s.host.awake && S.minute >= s.host.from && hh >= 1 && hh < 7)
            {
                s.host.awake = false;
                s.host.tired = true;
                BothV("nNoSleep", -1, "fr", s.host.fr.n);
            }
            if (s.host.on && S.minute >= s.host.to)
            {
                var f = FindFriend(s.host.fr.f);
                if (f != null)
                {
                    f.sleepovers++;
                    BothV("nHostThx", -1, "fam", f.FamilyName);
                }
                if (s.host.tired)
                {
                    s.kh = Math.Max(0, s.kh - 10);
                    foreach (var k in Subjects) s.SetGrade(k, s.Grade(k) - 3);
                    KidSay("kSleepy", 240);
                    NotifyBoth("nTired");
                }
                s.host = new HostNight();
            }
            if (!z.on) return;
            if (S.minute >= z.to)
            {
                s.sleep = new Sleepover();
                KidSay("kBack", 180);
                NotifyBoth("nBack");
                var f = FindFriend(z.fr.f);
                if (f != null)
                {
                    f.sleepovers++;
                    BothV("nFrThx", -1, "fam", f.FamilyName);
                }
                return;
            }
            // Gece yarısı "sizi özledim" telefonu
            if (z.call >= 0 && z.called == 0 && S.minute >= z.call)
            {
                z.called = S.minute;
                z.triedA = z.triedB = false;
                NotifyBoth("nCall");
            }
            if (z.called > 0 && S.minute >= z.called + 45)
            {
                z.call = -1;
                z.called = 0;
                s.kh = Math.Max(0, s.kh - 10);
                foreach (var q in Parents()) Bond(q, -4);
                NotifyBoth("nNoFetch");
            }
        }

        public bool KidCalling() => S.stage == 3 && Sch.sleep.on && Sch.sleep.called > 0;

        // Almaya git (JS: fetchKid)
        public void FetchKid(ParentId pid)
        {
            var s = Sch;
            if (!KidCalling()) return;
            s.sleep = new Sleepover();
            Bond(pid, 8);
            Tire(pid, 15);
            s.kh = Math.Min(100, s.kh + 5);
            KidSay("kHomeN", 240, (int)pid);
            Notify(Other(pid), "nFetched", "", (int)pid);
            Cue("car");
        }

        // Telefonda sakinleştir: %60 şans, her ebeveyn bir kez dener (JS: calmKid)
        public void CalmKid(ParentId pid)
        {
            var z = Sch.sleep;
            if (!KidCalling() || z.Tried(pid)) return;
            if (rng.NextDouble() < 0.6)
            {
                z.call = -1;
                z.called = 0;
                Bond(pid, 4);
                Tire(pid, 5);
                BothV("nCalmOk", (int)pid);
            }
            else
            {
                z.SetTried(pid);
                Sch.kh = Math.Max(0, Sch.kh - 3);
                BothV("nCalmNo", (int)pid);
            }
        }

        // Telefonu kapat (JS: hangKid)
        public void HangKid(ParentId pid)
        {
            var z = Sch.sleep;
            if (!KidCalling()) return;
            z.call = -1;
            z.called = 0;
            Sch.kh = Math.Max(0, Sch.kh - 15);
            Bond(pid, -6);
            BothV("nHang", (int)pid);
        }

        // Misafir çocukla fısıldaşıyorlar: "Hadi uyuyun!" (JS: warnKids)
        public bool HostAwake() => S.stage == 3 && Sch.host.on && Sch.host.awake;

        public void WarnKids(ParentId pid)
        {
            var h = Sch.host;
            if (!HostAwake()) return;
            if (h.warned || rng.NextDouble() < 0.6)
            {
                h.awake = false;
                Bond(pid, 2);
                BothV("nWarnOk", (int)pid, "fr", h.fr.n);
            }
            else
            {
                h.warned = true;
                KidSay("kFive", 60);
                BothV("nWarnNo", (int)pid);
            }
        }
    }
}
