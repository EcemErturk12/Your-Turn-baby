// ============================================================================
// PhoneUI.School.cs  -  Okul döneminin ekranı (PhoneUI'nin devamı)
// ----------------------------------------------------------------------------
// Web oyunundaki karşılıkları (www/index.html):
//   appHTML (sch kısmı) -> RefreshSchoolCare   başlık, kamera, balon, kutular
//   schoolRows          -> okul bölümleri        beslenme, bağ, soru, karne, kurs, hafta
//   lunchHTML, careHTML, sleepHTML, outHTML, hostHTML, talkHTML, evButtons
//   popHTML (stage 3)   -> RefreshSchoolPopup  "Sıra sende", soru, gece telefonu
//   gameHTML            -> ödev penceresi       matematik, test, okuma, araba
//
// NASIL ÇALIŞIR?
//   Okul ekranı birkaç "bölüm"den oluşur. Her bölümün bir imzası (sig) var:
//   bölümü etkileyen verilerden yapılmış kısa bir yazı. İmza değişince
//   bölüm silinip baştan kurulur, değişmezse hiç dokunulmaz. Böylece
//   saniyede 5 kez bütün ekranı çizmek zorunda kalmıyoruz.
//
// TEK KİŞİLİK MOD: "Ben alırım / Vazgeç" butonları ve paylaşım çubuğu yok.
// ============================================================================
using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UIElements;
using YourTurnBaby.Core;

namespace YourTurnBaby.UI
{
    public partial class PhoneUI
    {
        SchoolState Sch => S.school;

        // Bir ekran bölümü: imzası değişince yeniden kurulur
        class Section
        {
            public VisualElement box;
            public Func<string> sig;
            public Action<VisualElement> build;
            public string last;
        }
        readonly List<Section> schSections = new List<Section>();

        VisualElement schoolBox, schNight, tasksSect, tasksList;
        Label schNightTitle, schNightText;
        Button schStoryBtn, schLampBtn, schWarnBtn;
        Tile tCourse, tAvg;
        TextField custInput;
        VisualElement courseCustom;

        // ---------------------------------------------------------------
        // Kurulum: BuildCare bunu çağırır
        // ---------------------------------------------------------------
        void BuildSchool(VisualElement stats)
        {
            // Okulda iki kutu daha: kurs ilerlemesi ve not ortalaması
            tCourse = MakeTile(stats, Loc.Get("courseL"));
            tAvg = MakeTile(stats, Loc.Get("avg"));
            // Web'deki sıra: Mutluluk, Dinlenme, Kurs, Ortalama, Hijyen
            stats.Insert(2, tCourse.root);
            stats.Insert(3, tAvg.root);

            // Gece paneli: uyurken masal/lamba, misafirle uyumuyorlarsa "Hadi uyuyun"
            schNight = E("card");
            schNight.style.backgroundColor = Hex("#1c1c1e");
            schNightTitle = L("", "card-title");
            schNightTitle.style.color = Color.white;
            schNightText = L("", "card-text");
            schNightText.style.color = Hex("#c7c7cc");
            var nr = E("btn-row");
            schStoryBtn = B("", () => { if (R.CanBedtimeStory(current)) SoundManager.Play("page", 0.8f); R.BedtimeStory(current); refreshTimer = 0; }, "pill");
            schWarnBtn = B(Loc.Get("warnBtn"), () => { R.WarnKids(current); refreshTimer = 0; }, "pill");
            schLampBtn = B("", () => { R.ToggleLamp(); SoundManager.Play("r_click", 1f); refreshTimer = 0; }, "pill", "alt");
            nr.Add(schStoryBtn); nr.Add(schWarnBtn); nr.Add(schLampBtn);
            schNight.Add(schNightTitle); schNight.Add(schNightText); schNight.Add(nr);
            careView.Insert(careView.IndexOf(cam) + 1, schNight);

            schoolBox = E();
            AddSection(SigTop, BuildTop);
            AddSection(SigBond, BuildBond);
            AddSection(SigQuestion, BuildQuestion);
            AddSection(SigReport, BuildReport);
            AddSection(SigCourse, BuildCourse);

            // Kendi kursunu yaz: yazı alanı her seferinde silinmesin diye bölümün dışında
            courseCustom = E("card");
            courseCustom.style.marginTop = 0;
            courseCustom.Add(L(Loc.Get("custL"), "card-label"));
            var typ = E("typ");
            custInput = new TextField { maxLength = 20 };
            custInput.AddToClassList("typ-input");
            custInput.textEdition.placeholder = Loc.Get("custPh");
            typ.Add(custInput);
            typ.Add(B(Loc.Get("custAdd"), () =>
            {
                if (R.AddCustomCourse(current, custInput.value)) custInput.value = "";
                refreshTimer = 0;
            }, "pill"));
            courseCustom.Add(typ);
            schoolBox.Add(courseCustom);

            AddSection(SigBurn, BuildBurn);
            AddSection(SigWeek, BuildWeek);
        }

        void AddSection(Func<string> sig, Action<VisualElement> build)
        {
            var s = new Section { box = E(), sig = sig, build = build };
            schoolBox.Add(s.box);
            schSections.Add(s);
        }

        // ---------------------------------------------------------------
        // Her yenilemede (RefreshCare'in sonunda)
        // ---------------------------------------------------------------
        void RefreshSchoolCare()
        {
            bool sch = S.stage == 3;
            Show(schoolBox, sch);
            Show(tasksSect, !sch); Show(tasksList, !sch);
            Show(tCourse.root, sch); Show(tAvg.root, sch);
            Show(tHunger.root, !sch); Show(tSleep.root, !sch);
            Show(tPts.root, !sch); Show(tBday.root, !sch); Show(tBond.root, !sch);
            if (!sch) { Show(schNight, false); return; }

            var s = Sch;
            string mode = R.CamMode();
            string m = R.Mood();
            int h = (int)(S.minute / 60) % 24;
            bool late = h >= 22 || h < 7;
            string km = m;
            KidFriend fr = null;
            bool calling = false, awake = false;
            if (mode == "away") { fr = R.AwayFriend(); calling = R.AwayCalling(); km = calling ? "cry" : late ? "sleep" : "happy"; }
            if (mode == "host") { fr = R.HostFriend(); awake = late && s.host.on && S.minute >= s.host.from && s.host.awake; km = late && !awake ? "sleep" : "happy"; }
            if (mode == "bed") km = "sleep";
            bool helping = hw != null && hw.forPid == current;

            // Başlık
            helloRoom.text = mode == "school" ? Loc.Get("roomSchool") : mode == "out" ? Loc.Get("roomOut")
                : mode == "away" ? Loc.T("roomFr", ("fr", fr != null ? fr.n : "")) : Loc.T("roomKid", ("n", S.age));
            helloTitle.text = mode == "school" ? Loc.T("ttSchool", ("baby", Baby))
                : mode == "out" ? Loc.T("ttOut", ("baby", Baby))
                : mode == "desk" ? (helping ? Loc.Get("ttHwMe") : Loc.T("ttHw", ("baby", Baby)))
                : mode == "away" ? Loc.T("ttAway", ("baby", Baby))
                : mode == "host" ? (awake ? Loc.T("ttAwake", ("baby", Baby), ("fr", fr.n)) : Loc.T(s.visit.on && !s.host.on ? "ttVisit" : "ttHost", ("fr", fr.n)))
                : km == "sleep" ? Loc.T("tt_sleep", ("baby", Baby))
                : km == "happy" ? Loc.T("ttHome", ("baby", Baby))
                : Loc.T("tt_" + km, ("baby", Baby));
            float mm = S.minute % 1440;
            moodChip.text = Loc.Get(mode == "school" ? (mm >= 750 && mm < 795 ? "ch_lunch" : "ch_class")
                : mode == "out" ? "ch_fun"
                : mode == "desk" ? (helping ? "ch_focus" : "ch_stuck")
                : mode == "away" ? (km == "cry" ? "ch_miss" : late ? "ch_sleep" : "ch_fun")
                : mode == "host" ? (awake ? "ch_awake" : late ? "ch_sleep" : "ch_fun")
                : "ch_" + km);

            // Kamera görüntüsü (web çizimleri; tasarımcının çizimleri gelince değişecek)
            string img = mode == "school" ? "kid_school_" + (m == "fussy" ? "fussy" : "happy")
                : mode == "out" ? "kid_out"
                : mode == "away" ? "kid_away_" + km
                : mode == "host" ? (awake ? "kid_host_awake" : late ? "kid_host_sleep" : "kid_host_happy")
                : mode == "bed" ? "kid_bed"
                : mode == "desk" ? "kid_desk_" + (m == "fussy" ? "fussy" : "happy")
                : "kid_room_" + (m == "fussy" ? "fussy" : "happy");
            cam.style.backgroundImage = new StyleBackground(Img(img));
            cam.Q<Label>(className: "cam-badge").text = Loc.Get(mode == "school" ? "schoolTag" : "eyeHome");

            // Konuşma balonu
            string say = null;
            if (mode != "out" && mode != "school")
            {
                if (awake) say = Loc.Get("kWhisper");
                else if (s.bub.on) say = BubbleText(s.bub);
                else if (mode == "desk" && !helping) say = Loc.Get("kStuck");
            }
            bool dk = R.Bedtime() || (mode == "away" && late);
            bool asleep = km == "sleep";
            bubble.style.maxWidth = 220;
            bubble.style.whiteSpace = WhiteSpace.Normal;
            Show(bubble, say != null && !(dk && asleep));
            if (say != null) bubble.text = say;

            // Kutular
            tHappy.root.Q<Label>(className: "st-label").text = Loc.Get("kidHappy");
            tHappy.value.text = Mathf.RoundToInt(s.kh) + "%";
            SetBar(tHappy, s.kh, s.kh > 60 ? "#34c759" : s.kh > 35 ? "#ff9f0a" : "#ff3b30");
            tCourse.root.Q<Label>(className: "st-label").text = s.course != ""
                ? Loc.Get("c_" + s.course) + (s.course2 != "" ? " + " + Loc.Get("c_" + s.course2) : "") : Loc.Get("courseL");
            tCourse.value.text = Mathf.RoundToInt(s.act).ToString();
            SetBar(tCourse, s.act, "#bf5af2");
            float avg = R.AvgGrade();
            tAvg.value.text = avg.ToString("0");
            SetBar(tAvg, avg, "#ff9f0a");

            // Gece paneli
            bool night = dk && asleep && mode != "away";
            Show(schNight, night || awake);
            if (night || awake)
            {
                schNightTitle.text = awake ? Loc.T("ttAwake", ("baby", Baby), ("fr", fr.n))
                    : Loc.T("npT", ("baby", mode == "host" ? Baby + " & " + fr.n : Baby));
                schNightText.text = awake ? Loc.Get("awakeS") : Loc.Get("npS") + (S.lamp ? " · " + Loc.Get("npLamp") : "");
                bool storyOk = !awake && S.age < 9;
                Show(schStoryBtn, storyOk);
                bool done = S.Parent(current).lullAt > S.minute - 600;
                schStoryBtn.text = Loc.Get(done ? "storyDoneB" : "storyB");
                schStoryBtn.SetEnabled(R.CanBedtimeStory(current));
                Show(schWarnBtn, awake);
                schLampBtn.text = Loc.Get(S.lamp ? "lampOn" : "lamp");
            }

            // Kurs kutusunun altındaki "kendi kursun" alanı sadece kurs seçilmemişken
            Show(courseCustom, s.course == "");

            foreach (var sec in schSections)
            {
                string sg = sec.sig();
                if (sg == sec.last) continue;
                sec.last = sg;
                sec.box.Clear();
                sec.build(sec.box);
            }
        }

        // Çocuğun konuşma balonu metni (JS: T(bub.key, {name, ref, item}))
        string BubbleText(KidBubble b)
        {
            string name = "", rf = "";
            if (b.from >= 0) { name = R.Addr((ParentId)b.from, "voc"); rf = R.Addr((ParentId)b.from, "ref"); }
            return Loc.T(b.key, ("name", name), ("ref", rf), ("item", b.item != "" ? Loc.Get(b.item) : ""), ("baby", Baby));
        }

        // ---------------------------------------------------------------
        // Küçük yardımcılar
        // ---------------------------------------------------------------
        static VisualElement Card(string border = null)
        {
            var c = E("card");
            if (border != null)
            {
                c.style.borderLeftWidth = c.style.borderRightWidth = c.style.borderTopWidth = c.style.borderBottomWidth = 2;
                var col = Hex(border);
                c.style.borderLeftColor = c.style.borderRightColor = c.style.borderTopColor = c.style.borderBottomColor = col;
            }
            return c;
        }

        static VisualElement ItemSq(string id)
        {
            var sq = E("sq");
            sq.style.backgroundColor = Hex(GameRules.ItemDef(id).color);
            var ic = E("sq-icon");
            ic.style.backgroundImage = new StyleBackground(Img("item_" + id));
            sq.Add(ic);
            return sq;
        }

        static string F(float m) => TimeUtil.Format(m);
        string Iname(SchoolItem it) => Loc.Get(GameRules.ItemKey(it));
        int AdsLeftNow => R.AdsLeft(current);

        // Sorunun metni: {fr}, {when}, {dur} yerine değer koyar (JS: evL)
        string EvSub(string x, bool hasFr, KidFriend fr)
        {
            if (x == null || !hasFr || fr == null) return x;
            return x.Replace("{fr}", fr.n)
                    .Replace("{when}", fr.when >= 0 ? Loc.Get("wh" + fr.when) : "")
                    .Replace("{dur}", fr.dur > 0 ? DurT(fr.dur) : "");
        }

        static string DurT(float m) => Loc.Get("d" + Mathf.Min(150, Mathf.Max(30, Mathf.FloorToInt(m / 30) * 30)));

        // ---------------------------------------------------------------
        // 1) Beslenme, arkadaş ricaları, yatı, dışarı, misafir
        // ---------------------------------------------------------------
        string SigTop()
        {
            var s = Sch;
            float mm = S.minute % 1440;
            int band = mm < 300 ? 0 : mm < 450 ? 1 : mm < 720 ? 2 : mm < 795 ? 3 : mm < 870 ? 4 : 5;
            return $"{current}|{R.Today}|{band}|{s.lunch.d}{s.lunch.st}{s.lunch.by}|{s.ask2.on}{s.ask2.fid}|{s.req.on}|{s.care2.on}{s.care2.from}|{s.visit.on}|"
                 + $"{s.sleep.on}{s.sleep.from}{s.sleep.called > 0}|{s.outing.on}{s.outing.to}|{s.host.on}{s.host.from}|{AdsLeftNow}{adItem}|{R.SchoolDay()}";
        }

        void BuildTop(VisualElement box)
        {
            var s = Sch;
            float mm = S.minute % 1440;

            // Beslenme (JS: lunchHTML)
            if (R.SchoolDay() && s.lunch.d == R.Today)
            {
                var l = s.lunch;
                if (l.st == "todo" && mm >= 300 && mm < 450)
                {
                    var c = Card("#ff9f0a");
                    c.Add(L(Loc.T("lunchT", ("baby", Baby)), "card-title"));
                    c.Add(L(Loc.Get("lunchS"), "card-text"));
                    var r = E("btn-row");
                    r.Add(B(Loc.Get("lunchB"), () => { R.MakeLunch(current); refreshTimer = 0; }, "pill"));
                    c.Add(r);
                    box.Add(c);
                }
                else if (l.st == "none" && mm < 795)
                {
                    bool now = mm >= 720;
                    var c = Card(now ? "#ff3b30" : "#8e8e93");
                    c.Add(L(Loc.T(now ? "canT" : "canSoon", ("baby", Baby)), "card-title"));
                    c.Add(L(Loc.T("canS", ("baby", Baby)), "card-text"));
                    if (now)
                    {
                        var r = E("btn-row");
                        var v = B(Loc.Get("canV"), () => StartAd("lunch"), "pill");
                        v.SetEnabled(AdsLeftNow > 0 && adItem == null);
                        r.Add(v);
                        r.Add(B(Loc.T("buy", ("p", GameRules.Price("lunch"))), () => { R.Buy(current, "lunch"); refreshTimer = 0; }, "pill", "alt"));
                        c.Add(r);
                    }
                    box.Add(c);
                }
                else if ((l.st == "made" || l.st == "canteen") && mm < 870)
                {
                    string by = l.by == "sitter" ? Loc.Get("helperN") : l.by == "A" ? NameOf(ParentId.A) : l.by == "B" ? NameOf(ParentId.B) : "";
                    var t = L(l.st == "made" ? Loc.T("lunchDone", ("name", by)) : Loc.Get("canDone"), "card-text");
                    t.style.marginLeft = 2; t.style.marginBottom = 10;
                    box.Add(t);
                }
            }

            // Arkadaş aile ricaları (JS: careHTML)
            if (s.ask2.on)
            {
                var f = R.FindFriend(s.ask2.fid);
                if (f != null)
                {
                    var c = Card("#ff9f0a");
                    c.Add(L(Loc.T("frAskT", ("fam", f.FamilyName), ("kid", f.kid)), "card-title"));
                    c.Add(L(Loc.T("frAskS", ("kid", f.kid), ("a", F(s.ask2.from)), ("b", F(s.ask2.to))), "card-text"));
                    var r = E("btn-row");
                    r.Add(B(Loc.Get("frAskY"), () => { R.FriendAskYes(current); refreshTimer = 0; }, "pill"));
                    r.Add(B(Loc.Get("frAskN"), () => { R.FriendAskNo(current); refreshTimer = 0; }, "pill", "alt"));
                    c.Add(r);
                    box.Add(c);
                }
            }
            if (s.req.on)
            {
                var f = R.FindFriend(s.req.fid);
                if (f != null)
                {
                    var c = Card("#8e8e93");
                    c.Add(L(Loc.T("careWait", ("fam", f.FamilyName)), "card-title"));
                    box.Add(c);
                }
            }
            if (s.care2.on)
            {
                var c2 = s.care2;
                var f = R.FindFriend(c2.fr.f);
                bool nightC = c2.kind == "night";
                var c = Card("#5e5ce6");
                c.Add(L(Loc.T(nightC ? "careNightC" : "careWorkC", ("baby", Baby), ("fam", f != null ? f.FamilyName : c2.fr.n), ("a", F(c2.from)), ("b", F(c2.to))), "card-title"));
                c.Add(L(Loc.T(nightC ? "careNightS" : "careWorkS", ("fam", f != null ? f.FamilyName : "")), "card-text"));
                box.Add(c);
            }
            if (s.visit.on)
            {
                var v = s.visit;
                var c = Card("#34c759");
                c.Add(L(Loc.T("visitC", ("kid", v.fr.n), ("a", F(v.from)), ("b", F(v.to))), "card-title"));
                c.Add(L(Loc.T("visitS", ("baby", Baby), ("kid", v.fr.n)), "card-text"));
                box.Add(c);
            }

            // Yatı (JS: sleepHTML), yoksa dışarı çıkma ve misafir
            if (s.sleep.on)
            {
                var z = s.sleep;
                var f = R.FindFriend(z.fr.f);
                int dayFrom = (int)(z.from / 1440);
                var c = Card("#5e5ce6");
                c.Add(L(dayFrom > R.Today
                    ? Loc.T("sleepCardF", ("baby", Baby), ("when", Loc.Get("wh" + Mathf.Min(2, dayFrom - R.Today))), ("t", F(z.from)))
                    : Loc.T("sleepCard", ("baby", Baby), ("t", F(z.from))), "card-title"));
                c.Add(L(Loc.T("hostL", ("fr", z.fr.n)) + " · " + (f != null ? Loc.T("hostFam", ("fam", f.FamilyName)) : Loc.Get("hostRnd")), "card-label"));
                if (z.called > 0)
                {
                    c.Add(L(Loc.T("callT", ("baby", Baby)) + " " + Loc.Get("callS"), "it-sub", "warn"));
                    var r = E("btn-row");
                    r.Add(B(Loc.Get("fetchBtn"), () => { R.FetchKid(current); refreshTimer = 0; }, "pill"));
                    c.Add(r);
                }
                else c.Add(L(Loc.Get("sleepInfo"), "card-text"));
                box.Add(c);
            }
            else
            {
                if (s.outing.on)
                {
                    var c = Card("#ff9f0a");
                    c.Add(L(Loc.T("outCard", ("ic", ""), ("baby", Baby), ("fr", s.outing.fr.n), ("back", F(s.outing.to))).Trim(), "card-title"));
                    box.Add(c);
                }
                if (s.host.on)
                {
                    var hh = s.host;
                    var f = R.FindFriend(hh.fr.f);
                    int dayFrom = (int)(hh.from / 1440);
                    var c = Card("#34c759");
                    c.Add(L(dayFrom > R.Today
                        ? Loc.T("hostCardF", ("fr", hh.fr.n), ("when", Loc.Get("wh" + Mathf.Min(2, dayFrom - R.Today))))
                        : Loc.T("hostCard", ("fr", hh.fr.n)), "card-title"));
                    c.Add(L(Loc.T("hostInfo", ("fam", f != null ? f.FamilyName : ""), ("t", F(hh.to))), "card-text"));
                    box.Add(c);
                }
            }
        }

        // ---------------------------------------------------------------
        // 2) Çocukla bağ ve "birlikte vakit geçir"
        // ---------------------------------------------------------------
        string SigBond()
        {
            var p = S.Parent(current);
            return $"{current}|{Mathf.RoundToInt(p.bond)}|{p.qtDay == R.Today}|{R.CanQualityTime(current)}";
        }

        void BuildBond(VisualElement box)
        {
            var p = S.Parent(current);
            int bv = Mathf.RoundToInt(p.bond);
            string bc = bv >= 70 ? "#34c759" : bv >= 30 ? "#ff9f0a" : "#ff3b30";
            var c = Card();
            c.style.marginTop = 10;
            var row = E("st-row");
            row.Add(L(Loc.T("bondL", ("baby", Baby)), "st-label"));
            var v = L(Loc.Get(bv >= 70 ? "bondHi" : bv >= 30 ? "bondMid" : "bondLo") + " · " + bv, "st-label");
            v.style.color = Hex(bc);
            row.Add(v);
            c.Add(row);
            var bar = E("bar");
            var fill = E("bar-fill");
            fill.style.width = Length.Percent(bv);
            fill.style.backgroundColor = Hex(bc);
            bar.Add(fill);
            c.Add(bar);
            var info = L(Loc.Get("bondInfo"), "card-text");
            info.style.fontSize = 12; info.style.marginTop = 6;
            c.Add(info);
            if (p.qtDay == R.Today) c.Add(L(Loc.Get("qtDone"), "card-text"));
            else if (R.KidHome() && !R.AtWork(current))
            {
                var b = B(Loc.Get("qtBtn"), () => { R.QualityTime(current); refreshTimer = 0; }, "pill");
                b.style.marginTop = 6;
                c.Add(b);
            }
            else c.Add(L(Loc.T("qtNo", ("baby", Baby)), "card-text"));
            box.Add(c);
        }

        // ---------------------------------------------------------------
        // 3) Çocuğun sorusu ya da son karar (JS: evh)
        // ---------------------------------------------------------------
        string SigQuestion()
        {
            var s = Sch;
            var e = s.ev;
            var t = s.talk;
            return $"{current}|{e.on}{e.i}{e.at}{e.ansA}{e.ansB}{R.QuestionFor(current)}|{s.evRes.on}{s.evRes.i}{s.evRes.key}{s.evRes.opt}|{t.on}{t.prop}{t.by}";
        }

        void BuildQuestion(VisualElement box)
        {
            var s = Sch;
            var e = s.ev;
            if (e.on && R.QuestionFor(current))
            {
                var ev = Loc.Ev[e.i];
                var c = Card(S.solo || current == ParentId.A ? "#e8554e" : "#2f7fe8");
                c.style.marginTop = 10;
                c.Add(L(Loc.T("evT", ("baby", Baby)), "card-text"));
                var q = L("“" + EvSub(ev.q, e.hasFr, e.fr) + "”", "card-title");
                q.style.fontSize = 17;
                c.Add(q);
                AddEvInfo(c, e);
                int my = e.Ans(current);
                if (my < 0) c.Add(EvButtons(e));
                else
                {
                    c.Add(L(Loc.T("evYou", ("t", EvSub(ev.opts[my][0], e.hasFr, e.fr))), "card-text"));
                    c.Add(L(Loc.Get("evWait"), "it-sub", "warn"));
                }
                box.Add(c);
                return;
            }
            if (!s.evRes.on) return;
            var r = s.evRes;
            var evr = Loc.Ev[r.i];
            box.Add(L(Loc.Get("evResT"), "sect"));
            var card = Card();
            card.style.marginTop = 0;
            card.Add(L("“" + EvSub(evr.q, r.hasFr, r.fr) + "”", "card-text"));
            if (r.opt >= 0)
            {
                card.Add(L(EvSub(evr.opts[r.opt][0], r.hasFr, r.fr), "card-title"));
                var res = L(EvSub(evr.opts[r.opt][1], r.hasFr, r.fr), "card-text");
                res.style.color = Hex("#1c1c1e");
                card.Add(res);
            }
            card.Add(L(Loc.T(r.key, ("baby", Baby), ("name", r.who >= 0 ? NameOf((ParentId)r.who) : "")), "card-text"));
            if (r.upset >= 0) card.Add(L(Loc.T("evUpset", ("baby", Baby), ("name", NameOf((ParentId)r.upset))), "it-sub", "warn"));
            AddTalk(card);
            box.Add(card);
        }

        void AddEvInfo(VisualElement c, KidQuestion e)
        {
            var f = e.fr;
            if (e.hasFr && f.dur > 0)
            {
                var l = L(f.nx != ""
                    ? Loc.T("outInfo", ("nx", Loc.Get(f.nx)), ("t", F(f.nt)), ("dur", DurT(f.dur)), ("back", F(f.back)))
                    : Loc.T("outInfoF", ("dur", DurT(f.dur)), ("back", F(f.back))), "card-text", "semibold");
                l.style.marginTop = 4;
                c.Add(l);
            }
            var o = R.Other(current);
            if (!S.solo && e.Asks(current) && !e.Asks(o))
                c.Add(L(Loc.T("decHome", ("name", NameOf(o))), "card-text"));
        }

        // Cevap butonları (JS: evButtons). Partner cevapladıysa onunki öne çıkar.
        VisualElement EvButtons(KidQuestion e)
        {
            var wrap = E();
            var ev = Loc.Ev[e.i];
            var o = R.Other(current);
            int pj = S.solo ? -1 : e.Ans(o);
            if (pj >= 0)
                wrap.Add(L(Loc.T("evPartner", ("name", NameOf(o)), ("t", EvSub(ev.opts[pj][0], e.hasFr, e.fr))), "card-text"));
            var row = E("btn-row");
            for (int i = 0; i < ev.opts.Length; i++)
            {
                int idx = i;
                var op = ev.opts[i];
                string lab = i == pj && op.Length > 2 ? op[2].Replace("{your}", R.Addr(o, "your")) : op[0];
                bool main = pj >= 0 ? i == pj : i == 0;
                var b = B(EvSub(lab, e.hasFr, e.fr), () => { R.Answer(current, idx); refreshTimer = 0; }, "pill");
                if (!main) b.AddToClassList("alt");
                b.style.whiteSpace = WhiteSpace.Normal;
                row.Add(b);
            }
            wrap.Add(row);
            return wrap;
        }

        // Farklı cevap verdiyseniz ortak karar önerisi (JS: talkHTML)
        void AddTalk(VisualElement card)
        {
            var t = Sch.talk;
            if (!t.on || S.solo) return;
            var opts = Loc.Ev[t.i].opts;
            var o = R.Other(current);
            var box = E();
            box.style.borderTopWidth = 1;
            box.style.borderTopColor = new Color(0.53f, 0.53f, 0.53f, 0.2f);
            box.style.marginTop = 8; box.style.paddingTop = 8;
            if (t.prop >= 0 && t.by != (int)current)
            {
                box.Add(L(Loc.T("talkProp", ("name", NameOf(o)), ("t", EvSub(opts[t.prop][0], t.hasFr, t.fr))), "card-title"));
                var r = E("btn-row");
                r.Add(B(Loc.Get("talkYes"), () => { R.TalkAccept(current); refreshTimer = 0; }, "pill"));
                r.Add(B(Loc.Get("talkNo"), () => { R.TalkReject(current); refreshTimer = 0; }, "pill", "alt"));
                box.Add(r);
            }
            else if (t.prop >= 0)
            {
                box.Add(L(Loc.T("talkWait", ("name", NameOf(o)), ("t", EvSub(opts[t.prop][0], t.hasFr, t.fr))), "card-text"));
            }
            else
            {
                box.Add(L(Loc.Get("talkT"), "card-title"));
                box.Add(L(Loc.Get("talkS"), "card-text"));
                var r = E("btn-row");
                foreach (int j in t.aA == t.aB ? new[] { t.aA } : new[] { t.aA, t.aB })
                {
                    int jj = j;
                    r.Add(B(EvSub(opts[j][0], t.hasFr, t.fr), () => { R.TalkPropose(current, jj); refreshTimer = 0; }, "pill", "alt"));
                }
                box.Add(r);
            }
            card.Add(box);
        }

        // ---------------------------------------------------------------
        // 4) Karne, veli toplantısı, paylaşım
        // ---------------------------------------------------------------
        string SigReport()
        {
            var s = Sch;
            var sb = new StringBuilder();
            sb.Append(current).Append('|').Append(AdsLeftNow).Append(adItem).Append('|');
            foreach (var k in GameRules.Subjects) sb.Append(Mathf.RoundToInt(s.Grade(k))).Append(',');
            sb.Append(s.meet.on).Append(s.meet.res).Append(s.meet.weak).Append(s.meet.att);
            int a = 0, b = 0;
            foreach (var i in s.items) { if (i.owner == 0) a++; else if (i.owner == 1) b++; }
            sb.Append('|').Append(a).Append(',').Append(b).Append(S.solo);
            return sb.ToString();
        }

        void BuildReport(VisualElement box)
        {
            var s = Sch;
            var head = E("st-row");
            head.AddToClassList("sect");
            head.Add(L(Loc.Get("report"), "st-label"));
            head.Add(L(Loc.Get("avg") + ": " + R.AvgGrade().ToString("0"), "st-label"));
            box.Add(head);
            var list = E("list");
            foreach (var k in GameRules.Subjects)
            {
                int v = Mathf.RoundToInt(s.Grade(k));
                var row = E("it");
                row.Add(ItemSq(k));
                var body = E("it-body");
                var tr = E("st-row");
                tr.Add(L(Loc.Get("s_" + k), "it-title"));
                var num = L(v.ToString(), "it-title");
                num.style.color = Hex(v >= 75 ? "#248a3d" : v >= 50 ? "#c27c0e" : "#d70015");
                tr.Add(num);
                body.Add(tr);
                var bar = E("bar");
                var fill = E("bar-fill");
                fill.style.width = Length.Percent(v);
                fill.style.backgroundColor = Hex(v >= 75 ? "#34c759" : v >= 50 ? "#ff9f0a" : "#ff3b30");
                bar.Add(fill);
                body.Add(bar);
                if (v < 60)
                {
                    // Not düşükse özel hoca: video ya da satın al
                    string kk = k;
                    var r = E("btn-row");
                    var vb = B(Loc.Get("tutorV"), () => StartAd("tutor:" + kk), "pill", "alt");
                    vb.SetEnabled(AdsLeftNow > 0 && adItem == null);
                    r.Add(vb);
                    r.Add(B(Loc.T("tutorP", ("p", GameRules.Price("tutor"))), () => { R.Buy(current, "tutor:" + kk); refreshTimer = 0; }, "pill"));
                    body.Add(r);
                }
                row.Add(body);
                list.Add(row);
            }
            box.Add(list);

            if (s.meet.on)
            {
                box.Add(L(Loc.Get("meetT"), "sect"));
                var c = Card();
                c.style.marginTop = 0;
                c.style.backgroundColor = Hex(s.meet.res == "Good" ? "#e8f8ec" : s.meet.res == "Bad" ? "#ffe9e7" : "#fff6e0");
                var t = L(Loc.T("m" + s.meet.res, ("baby", Baby), ("sub", Loc.Get("s_" + s.meet.weak))) + (s.meet.att ? "" : " " + Loc.Get("mAbsent")), "card-text");
                t.style.color = Hex("#1c1c1e");
                t.style.fontSize = 14;
                c.Add(t);
                box.Add(c);
            }

            if (!S.solo)
            {
                int a = 0, b = 0;
                foreach (var i in s.items) { if (i.owner == 0) a++; else if (i.owner == 1) b++; }
                int n = Mathf.Max(1, a + b);
                var st = E("st", "full");
                st.style.marginTop = 10;
                var row = E("st-row");
                row.Add(L(Loc.Get("share"), "st-label"));
                row.Add(L($"{NameOf(ParentId.A)} {Mathf.RoundToInt(100f * a / n)}% · {NameOf(ParentId.B)} {Mathf.RoundToInt(100f * b / n)}%", "st-label"));
                st.Add(row);
                var bar = E("bar");
                bar.style.flexDirection = FlexDirection.Row;
                var fa = E(); fa.style.width = Length.Percent(100f * a / n); fa.style.backgroundColor = Hex("#e8554e");
                var fb = E(); fb.style.width = Length.Percent(100f * b / n); fb.style.backgroundColor = Hex("#2f7fe8");
                bar.Add(fa); bar.Add(fb);
                st.Add(bar);
                box.Add(st);
            }
        }

        // ---------------------------------------------------------------
        // 5) Kurs önerisi ve oylama
        // ---------------------------------------------------------------
        string SigCourse()
        {
            var s = Sch;
            return $"{current}|{s.course}|{s.vote.on}{s.vote.A}{s.vote.B}|{string.Join(",", s.offers)}|{Loc.Custom}";
        }

        void BuildCourse(VisualElement box)
        {
            var s = Sch;
            if (s.course != "") return;
            var o = R.Other(current);
            string mine = s.vote.on ? s.vote.Of(current) : "";
            string theirs = s.vote.on && !S.solo ? s.vote.Of(o) : "";
            box.Add(L(Loc.Get("offerT"), "sect"));
            var c = Card();
            c.style.marginTop = 0;
            c.style.marginBottom = 0;
            c.Add(L(Loc.T(S.solo ? "offerSolo" : "offerS", ("baby", Baby)), "card-text"));
            if (!S.solo && (mine != "" || theirs != ""))
                c.Add(L(mine != "" ? Loc.T("vWait", ("name", NameOf(o))) : Loc.T("vYour", ("name", NameOf(o))), "it-sub", "warn"));
            foreach (var id in s.offers)
            {
                string cid = id;
                var row = E("it");
                row.style.paddingLeft = 0; row.style.paddingRight = 0;
                row.Add(ItemSq(id));
                var body = E("it-body");
                body.Add(L(Loc.Get("c_" + id), "it-title"));
                body.Add(L(Loc.Get("cd_" + id), "it-sub"));
                if (theirs == id)
                {
                    var by = L(Loc.T("vBy", ("name", NameOf(o))), "it-sub", "semibold");
                    by.style.color = Hex(GameConstants.FindTheme(S.theme).accent);
                    body.Add(by);
                }
                row.Add(body);
                if (mine == id)
                {
                    var b = B(Loc.Get("vMine"), () => { }, "pill");
                    b.SetEnabled(false);
                    row.Add(b);
                }
                else
                {
                    var b = B(Loc.Get(mine != "" ? "vChange" : "choose"), () => { R.Vote(current, cid); refreshTimer = 0; }, "pill");
                    if (mine != "") b.AddToClassList("alt");
                    row.Add(b);
                }
                c.Add(row);
            }
            if (s.offers.Count < GameRules.Courses.Length)
            {
                var all = B(Loc.Get("allC"), () => { R.ShowAllCourses(); refreshTimer = 0; }, "pill", "alt");
                all.style.marginTop = 8;
                c.Add(all);
            }
            box.Add(c);
        }

        // ---------------------------------------------------------------
        // 6) İki kurs ve tükenme
        // ---------------------------------------------------------------
        string SigBurn() => $"{Sch.course}|{Sch.course2}|{Mathf.RoundToInt(Sch.burn)}|{Sch.burnOut}";

        void BuildBurn(VisualElement box)
        {
            var s = Sch;
            if (s.course2 == "") return;
            int bu = Mathf.Min(100, Mathf.RoundToInt(s.burn));
            var c = Card();
            c.style.marginTop = 10;
            if (s.burnOut) c.style.backgroundColor = Hex("#ffe9e7");
            c.Add(L(Loc.T(s.burnOut ? "burnT" : "twoT", ("baby", Baby)), "card-title"));
            c.Add(L(Loc.T(s.burnOut ? "burnS" : "twoS", ("baby", Baby), ("a", Loc.Get("c_" + s.course)), ("b", Loc.Get("c_" + s.course2))), "card-text"));
            var row = E("st-row");
            row.style.marginTop = 8;
            row.Add(L(Loc.Get("burnL"), "st-label"));
            row.Add(L(bu + "%", "st-label"));
            c.Add(row);
            var bar = E("bar");
            var fill = E("bar-fill");
            fill.style.width = Length.Percent(bu);
            fill.style.backgroundColor = Hex(bu >= 75 ? "#ff3b30" : bu >= 50 ? "#ff9f0a" : "#34c759");
            bar.Add(fill);
            c.Add(bar);
            box.Add(c);
        }

        // ---------------------------------------------------------------
        // 7) Haftanın programı (gün gün)
        // ---------------------------------------------------------------
        string SigWeek()
        {
            var sb = new StringBuilder();
            sb.Append(current).Append(S.solo).Append(AdsLeftNow).Append(adItem).Append(R.SitterOn()).Append(R.AtWork(current)).Append('|');
            foreach (var it in Sch.items)
                sb.Append(it.k).Append(it.owner).Append(it.done).Append(it.missed).Append(it.open).Append(it.by).Append(it.cx).Append(it.attA).Append(it.attB).Append(';');
            return sb.ToString();
        }

        void BuildWeek(VisualElement box)
        {
            var s = Sch;
            box.Add(L(Loc.Get("weekT"), "sect"));
            int lastDay = int.MinValue;
            VisualElement list = null;
            foreach (var it in s.items)
            {
                int d = (int)(it.at / 1440);
                if (d != lastDay)
                {
                    lastDay = d;
                    box.Add(L(Loc.T("day", ("n", d + 1)), "sect"));
                    list = E("list");
                    box.Add(list);
                }
                list.Add(ItemRow(it));
            }
        }

        VisualElement ItemRow(SchoolItem it)
        {
            var row = E("it");
            row.Add(ItemSq(it.id));
            var body = E("it-body");
            body.Add(L(Iname(it), "it-title"));
            var sub = L("", "it-sub");
            body.Add(sub);
            row.Add(body);
            var o = it.owner;
            bool mine = o == (int)current;
            string name = o >= 0 ? NameOf((ParentId)o) : "";
            var def = GameRules.ItemDef(it.id);
            string k = it.k;

            if (it.id == "show")
            {
                bool me2 = it.Att(current), ot = !S.solo && it.Att(R.Other(current));
                string st;
                if (it.done)
                {
                    var names = new List<string>();
                    foreach (var q in R.Parents()) if (it.Att(q)) names.Add(NameOf(q));
                    st = string.Join(" + ", names) + " ✓";
                }
                else if (it.missed) { st = Loc.Get("missedS"); sub.AddToClassList("warn"); }
                else st = ot ? Loc.T("nShowGo", ("name", NameOf(R.Other(current))), ("item", Iname(it))) : S.solo ? "" : Loc.Get("showBoth");
                sub.text = F(it.at) + (st != "" ? " · " + st : "");
                if (it.open && !it.done && !it.missed)
                {
                    if (me2) row.Add(L(Loc.Get("showOn"), "it-sub"));
                    else row.Add(B(Loc.Get("a_show"), () => GoShow(k), "pill"));
                    if (!me2) Hot(row);
                }
                return row;
            }

            string status;
            if (it.done) status = it.by == "tutor" ? Loc.Get("doneTutor") : it.by == "sitter" ? Loc.Get("doneSit") : Loc.T("doneBy", ("name", it.by == "B" ? NameOf(ParentId.B) : NameOf(ParentId.A)));
            else if (it.cx) status = Loc.Get("cxS");
            else if (it.missed)
            {
                status = def.type == "drive" ? Loc.Get("missedBig") : Loc.Get("missedS");
                sub.AddToClassList("warn");
            }
            else if (it.open && R.SitterOn() && GameRules.SitterCan(it)) status = Loc.Get("sitWill");
            else if (it.open)
            {
                // Tek kişide "kimse üstlenmedi" yazmaz: her iş zaten senin
                status = S.solo ? "" : o >= 0 ? Loc.T("takenBy", ("name", name)) : Loc.Get("nobody");
                if (o < 0 || mine)
                {
                    Hot(row);
                    var btns = E();
                    var go = B(Loc.Get("a_" + def.type), () => StartItem(k), "pill");
                    go.SetEnabled(R.CanDoItem(current, it));
                    btns.Add(go);
                    if (S.school.HasGrade(def.sk))
                    {
                        var tv = B(Loc.Get("tutorDo"), () => StartAd("tutorhw:" + k), "pill", "alt");
                        tv.SetEnabled(AdsLeftNow > 0 && adItem == null);
                        tv.style.marginTop = 4;
                        btns.Add(tv);
                    }
                    row.Add(btns);
                }
            }
            else
            {
                if (S.solo) status = "";
                else
                {
                    status = o >= 0 ? Loc.T("takenBy", ("name", name)) : Loc.Get("nobody");
                    if (o < 0) row.Add(B(Loc.Get("claim"), () => { R.Claim(current, k); refreshTimer = 0; }, "pill"));
                    else if (mine) row.Add(B(Loc.Get("unclaim"), () => { R.Unclaim(current, k); refreshTimer = 0; }, "pill", "alt"));
                }
            }
            sub.text = F(it.at) + (status != "" ? " · " + status : "") + " · " + Loc.T("costR", ("n", (int)GameRules.RestOf(def.type)));
            return row;
        }

        // "Sıcak" satır: şu an yapılabilir (web: .it.hot)
        static void Hot(VisualElement row)
        {
            row.style.backgroundColor = Hex("#fff6e0");
        }

        // ---------------------------------------------------------------
        // Ödev / kurs / toplantı penceresi (JS: startGame + gameHTML)
        // ---------------------------------------------------------------
        class HomeworkState
        {
            public ParentId forPid;
            public string k, type;
            public bool show;
            public List<HomeworkQ> q;
            public int i, page;
            public bool wrong;
            public float started;
        }
        HomeworkState hw;
        VisualElement hwView;

        void StartItem(string k)
        {
            var it = Sch.Item(k);
            if (!R.CanDoItem(current, it) || hw != null) return;
            string t = GameRules.ItemDef(it.id).type;
            hw = new HomeworkState { forPid = current, k = k, type = t, started = Time.unscaledTime };
            if (t == "quiz" || t == "mc") hw.q = R.MakeQuestions(it);
            if (t == "drive" || t == "attend")
            {
                R.FinishItem(current, k); // web'deki gibi hemen tamamlanır, araba 3 sn gider
                SoundManager.TaskSnd(SoundManager.Play("car", 0.6f), null, 4.5f);
            }
            BuildHomework();
            refreshTimer = 0;
        }

        void GoShow(string k)
        {
            var it = Sch.Item(k);
            if (!R.CanGoShow(current, it) || hw != null) return;
            R.ShowGo(current, k);
            SoundManager.TaskSnd(SoundManager.Play("car", 0.6f), null, 4.5f);
            hw = new HomeworkState { forPid = current, k = k, type = "attend", show = true, started = Time.unscaledTime };
            BuildHomework();
            refreshTimer = 0;
        }

        void CloseHomework()
        {
            hw = null;
            if (hwView != null) hwView.RemoveFromHierarchy();
            hwView = null;
            refreshTimer = 0;
        }

        void BuildHomework()
        {
            if (hwView != null) hwView.RemoveFromHierarchy();
            if (hw == null) return;
            var it = Sch.Item(hw.k);
            if (it == null) { hw = null; return; }

            hwView = E("modal");
            hwView.style.backgroundColor = Hex("#f2f2f7");
            hwView.style.paddingLeft = hwView.style.paddingRight = 16;
            hwView.style.paddingTop = 18;
            var head = E("st-row");
            head.style.alignItems = Align.Center;
            head.Add(L(Iname(it), "sheet-title"));
            head.Add(B(Loc.Get("cancel"), CloseHomework, "pill", "alt"));
            hwView.Add(head);

            var card = Card();
            card.style.alignItems = Align.Center;
            if (hw.type == "quiz" || hw.type == "mc")
            {
                var q = hw.q[hw.i];
                card.Add(L(Loc.T("qT", ("n", hw.i + 1)), "card-text"));
                var big = L(q.txt ?? (q.a + " + " + q.b + " = ?"), "hello-title");
                big.style.fontSize = q.txt != null ? 24 : 40;
                big.style.whiteSpace = WhiteSpace.Normal;
                big.style.unityTextAlign = TextAnchor.MiddleCenter;
                big.style.marginTop = 10; big.style.marginBottom = 16;
                card.Add(big);
                var opts = E();
                opts.style.flexDirection = q.txt != null ? FlexDirection.Column : FlexDirection.Row;
                opts.style.justifyContent = Justify.Center;
                opts.style.alignSelf = Align.Stretch;
                foreach (var o in q.opts)
                {
                    string ans = o;
                    var b = B(o, () => Pick(ans), "pill");
                    b.style.fontSize = 18;
                    b.style.minHeight = 48;
                    b.style.marginLeft = b.style.marginRight = 4;
                    b.style.marginBottom = 8;
                    if (q.txt == null) b.style.flexGrow = 1;
                    opts.Add(b);
                }
                card.Add(opts);
                var wrong = L(hw.wrong ? Loc.Get("qWrong") : " ", "it-sub", "warn");
                card.Add(wrong);
            }
            else if (hw.type == "read")
            {
                var page = L(Loc.Story[Mathf.Min(hw.page, Loc.Story.Length - 1)], "card-title");
                page.style.fontSize = 20;
                page.style.unityTextAlign = TextAnchor.MiddleCenter;
                page.style.marginTop = 20; page.style.marginBottom = 24;
                card.Add(page);
                card.Add(B(Loc.Get(hw.page < 2 ? "nextP" : "finish"), NextPage, "pill", "wide"));
            }
            else
            {
                card.Add(L(Loc.T(hw.show ? "watching" : hw.type == "drive" ? "drv" : "att", ("baby", Baby)), "card-text"));
                var road = E("bar");
                road.style.height = 10; road.style.alignSelf = Align.Stretch; road.style.marginTop = 16;
                var fill = E("bar-fill");
                fill.name = "hw-prog";
                fill.style.backgroundColor = Hex(GameConstants.FindTheme(S.theme).accent);
                fill.style.width = Length.Percent(0);
                road.Add(fill);
                card.Add(road);
            }
            hwView.Add(card);
            screen.Add(hwView);
        }

        void Pick(string ans)
        {
            if (hw == null) return;
            var q = hw.q[hw.i];
            if (ans == q.right)
            {
                hw.i++;
                hw.wrong = false;
                if (hw.i >= hw.q.Count) { R.FinishItem(hw.forPid, hw.k); CloseHomework(); return; }
            }
            else hw.wrong = true;
            BuildHomework();
        }

        void NextPage()
        {
            if (hw == null) return;
            hw.page++;
            if (hw.page >= 3) { R.FinishItem(hw.forPid, hw.k); CloseHomework(); return; }
            BuildHomework();
        }

        // Her karede: araba/izleme çubuğu 3,1 sn'de dolar ve pencere kapanır
        void TickHomework()
        {
            if (hw == null || hwView == null) return;
            if (hw.type != "drive" && hw.type != "attend") return;
            float t = (Time.unscaledTime - hw.started) / 3.1f;
            var fill = hwView.Q("hw-prog");
            if (fill != null) fill.style.width = Length.Percent(Mathf.Clamp01(t) * 100);
            if (t >= 1) CloseHomework();
        }

        // ---------------------------------------------------------------
        // Okul açılır pencereleri (JS: popHTML stage 3 + callHTML)
        // ---------------------------------------------------------------
        VisualElement spop;
        string spopKey;

        void RefreshSchoolPopup()
        {
            string key = null;
            Action<VisualElement> build = null;
            var s = Sch;
            if (S.stage == 3 && tab == "care" && S.Parent(current).napUntil == 0 && hw == null && game == null)
            {
                if (R.KidCalling())
                {
                    key = "call" + s.sleep.called + s.sleep.Tried(current);
                    build = BuildCallPop;
                }
                else if (s.talk.on && !S.solo && s.talk.prop >= 0 && s.talk.by != (int)current && !popDismissedFor.Contains("t" + s.talk.by + s.talk.prop))
                {
                    key = "t" + s.talk.by + s.talk.prop;
                    build = BuildTalkPop;
                }
                else if (s.ev.on && s.ev.Ans(current) < 0 && R.QuestionFor(current) && !popDismissedFor.Contains(current + "e" + s.ev.at))
                {
                    var e = s.ev;
                    key = current + "e" + e.at + "|" + (S.solo ? -1 : e.Ans(R.Other(current)));
                    build = BuildEvPop;
                }
                else
                {
                    foreach (var it in s.items)
                    {
                        string k = current + "i" + it.k;
                        if (popDismissedFor.Contains(k)) continue;
                        if (it.id == "show")
                        {
                            if (!it.open || it.done || it.missed || it.Att(current)) continue;
                        }
                        else if (!it.open || it.done || it.missed || (it.owner >= 0 && it.owner != (int)current) || (R.SitterOn() && GameRules.SitterCan(it))) continue;
                        var item = it;
                        key = k;
                        build = box => BuildItemPop(box, item);
                        break;
                    }
                }
            }
            if (key == null)
            {
                if (spop != null) { spop.RemoveFromHierarchy(); spop = null; spopKey = null; }
                return;
            }
            if (key == spopKey && spop != null) return;
            if (spop != null) spop.RemoveFromHierarchy();
            spopKey = key;
            spop = E("pop");
            build(spop);
            screen.Add(spop);
        }

        static VisualElement PopCard(VisualElement box)
        {
            var card = E("pcard");
            box.Add(card);
            return card;
        }

        void AddLater(VisualElement card, string key)
        {
            card.Add(B(Loc.Get("later"), () => { popDismissedFor.Add(key); spopKey = null; refreshTimer = 0; }, "pill", "alt"));
        }

        void BuildItemPop(VisualElement box, SchoolItem it)
        {
            var card = PopCard(box);
            var sq = E("pcard-sq");
            sq.style.backgroundColor = Hex(GameRules.ItemDef(it.id).color);
            var ic = E("pcard-icon");
            ic.style.backgroundImage = new StyleBackground(Img("item_" + it.id));
            sq.Add(ic);
            card.Add(sq);
            string typ = GameRules.ItemDef(it.id).type;
            card.Add(L(Loc.Get(it.id == "show" || it.owner >= 0 || S.solo ? "popT" : "popFree").ToUpper(), "pcard-kicker"));
            card.Add(L(Iname(it), "pcard-title"));
            card.Add(L(F(it.at) + " · " + Loc.T("costR", ("n", it.id == "show" ? 10 : (int)GameRules.RestOf(typ))), "pcard-text"));
            string k = it.k;
            if (it.id == "show") card.Add(B(Loc.Get("a_show"), () => GoShow(k), "pill"));
            else
            {
                var b = B(Loc.Get("a_" + typ), () => StartItem(k), "pill");
                b.SetEnabled(R.CanDoItem(current, it));
                card.Add(b);
            }
            AddLater(card, current + "i" + it.k);
        }

        void BuildEvPop(VisualElement box)
        {
            var e = Sch.ev;
            var card = PopCard(box);
            card.Add(L(Loc.T("evT", ("baby", Baby)), "pcard-title"));
            card.Add(L("“" + EvSub(Loc.Ev[e.i].q, e.hasFr, e.fr) + "”", "pcard-text"));
            AddEvInfo(card, e);
            var btns = EvButtons(e);
            btns.style.alignSelf = Align.Stretch;
            card.Add(btns);
            AddLater(card, current + "e" + e.at);
        }

        void BuildTalkPop(VisualElement box)
        {
            var t = Sch.talk;
            var card = PopCard(box);
            card.Add(L(Loc.Get("talkPop"), "pcard-title"));
            card.Add(L(Loc.T("talkProp", ("name", NameOf((ParentId)t.by)), ("t", EvSub(Loc.Ev[t.i].opts[t.prop][0], t.hasFr, t.fr))), "pcard-text"));
            card.Add(B(Loc.Get("talkYes"), () => { R.TalkAccept(current); refreshTimer = 0; }, "pill"));
            card.Add(B(Loc.Get("talkNo"), () => { R.TalkReject(current); refreshTimer = 0; }, "pill", "alt"));
            AddLater(card, "t" + t.by + t.prop);
        }

        // Gece yarısı telefonu: tam ekran (JS: callHTML)
        void BuildCallPop(VisualElement box)
        {
            var z = Sch.sleep;
            box.style.backgroundColor = Color.black;
            box.style.top = 0; box.style.bottom = 0; // tam ekran
            box.style.paddingLeft = box.style.paddingRight = 0;
            var bg = E();
            bg.style.position = Position.Absolute;
            bg.style.left = 0; bg.style.right = 0; bg.style.top = 0; bg.style.bottom = 0;
            bg.style.backgroundImage = new StyleBackground(Img("kid_away_cry"));
            bg.style.unityBackgroundScaleMode = ScaleMode.ScaleAndCrop;
            bg.style.opacity = 0.55f;
            box.Add(bg);
            var col = E();
            col.style.flexGrow = 1;
            col.style.alignSelf = Align.Stretch;
            col.style.justifyContent = Justify.SpaceBetween;
            col.style.alignItems = Align.Center;
            col.style.paddingTop = 60; col.style.paddingBottom = 40;
            col.style.paddingLeft = 20; col.style.paddingRight = 20;
            var top = E();
            top.style.alignItems = Align.Center;
            var t1 = L(Baby, "hello-title"); t1.style.color = Color.white;
            var t2 = L(Loc.T("callFrom", ("fr", z.fr.n), ("t", F(S.minute))), "card-text"); t2.style.color = Hex("#e5e5ea");
            top.Add(t1); top.Add(t2);
            col.Add(top);
            var mid = E();
            mid.style.alignItems = Align.Center;
            var q = L(Loc.Get("callS"), "pcard-text"); q.style.color = Color.white;
            mid.Add(q);
            if (z.Tried(current)) { var tr = L(Loc.Get("calmTried"), "card-text"); tr.style.color = Hex("#ffd60a"); tr.style.unityTextAlign = TextAnchor.MiddleCenter; mid.Add(tr); }
            col.Add(mid);
            var btns = E();
            btns.style.alignSelf = Align.Stretch;
            var f = B(Loc.Get("fetchBtn"), () => { R.FetchKid(current); refreshTimer = 0; }, "pill", "wide");
            var c = B(Loc.Get("callCalm"), () => { R.CalmKid(current); spopKey = null; refreshTimer = 0; }, "pill", "alt", "wide");
            c.SetEnabled(!z.Tried(current));
            var h = B(Loc.Get("callEnd"), () => { R.HangKid(current); refreshTimer = 0; }, "pill", "wide");
            h.style.backgroundColor = Hex("#ff3b30");
            btns.Add(f); btns.Add(c); btns.Add(h);
            col.Add(btns);
            box.Add(col);
        }

        // ---------------------------------------------------------------
        // Arkadaşlar sekmesi: okulda "bakar mısınız" butonları (JS: frHTML)
        // ---------------------------------------------------------------
        string FriendCareSig()
        {
            if (S.stage != 3) return "baby";
            var ww = R.CareWin("work");
            var wn = R.CareWin("night");
            return $"{R.CareBusy()}|{(ww != null ? ww.from + "-" + ww.to : "x")}|{(wn != null ? wn.when.ToString() : "x")}|{S.solo}";
        }

        void AddFriendCare(VisualElement row, FriendFamily f)
        {
            if (S.stage != 3 || f.pendUntil > 0) return;
            var box = E();
            box.style.width = Length.Percent(100);
            box.style.marginTop = 6;
            var ww = R.CareWin("work");
            var wn = R.CareWin("night");
            string id = f.id;
            var b1 = B(Loc.Get("careWorkB") + (ww != null ? " · " + F(ww.from) + "–" + F(ww.to) : ""), () => { R.AskCare(current, id, "work"); frSig = null; refreshTimer = 0; }, "pill", "alt");
            b1.SetEnabled(R.CanAskCare(id, "work"));
            var b2 = B(Loc.Get("careNightB") + (wn != null ? " · " + Loc.Get(wn.when > 0 ? "careTom" : "careTonight") : ""), () => { R.AskCare(current, id, "night"); frSig = null; refreshTimer = 0; }, "pill", "alt");
            b2.SetEnabled(R.CanAskCare(id, "night"));
            b1.style.fontSize = b2.style.fontSize = 13;
            b2.style.marginTop = 6;
            box.Add(b1); box.Add(b2);
            if (ww == null)
            {
                var hint = L(Loc.Get(S.solo ? "careHintS" : "careHint"), "it-sub");
                hint.style.fontSize = 11;
                box.Add(hint);
            }
            row.Add(box);
        }
    }
}
