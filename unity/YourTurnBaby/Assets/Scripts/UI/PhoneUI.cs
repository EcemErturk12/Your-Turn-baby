// ============================================================================
// PhoneUI.cs  -  Web oyunundaki telefon ekranının Unity karşılığı
// ----------------------------------------------------------------------------
// Web oyunundaki karşılıkları (www/index.html):
//   appHTML(pid)   -> BuildCare() + RefreshCare()   bakım sekmesi
//   taskRow        -> TaskRow sınıfı ve RefreshTask()
//   popHTML        -> RefreshPopup()                "Sıra sende!" penceresi
//   banner         -> ShowBanner()                  üstten düşen bildirim
//   tabsHTML       -> BuildTabs()                   alt sekme çubuğu
//   msgHTML        -> BuildMessages()               mesajlar sekmesi
//   render()       -> Update() içinde Refresh()
//
// UI TOOLKIT NASIL ÇALIŞIR?
//   Web'de HTML elemanları (div, span, button) vardı, burada VisualElement,
//   Label ve Button var. Hepsi bir ağaç oluşturur, tıpkı HTML gibi.
//   Görünümü Main.uss dosyası belirler (CSS gibi). Bir elemana sınıf vermek
//   için AddToClassList("card") yazarız, web'deki class="card" ile aynı şey.
//
// ÖNEMLİ FARK:
//   Web oyunu her saniye bütün HTML'i baştan yazıyordu. Burada ekranı BİR KEZ
//   kuruyoruz (Build...), sonra her karede sadece yazıları ve görünürlüğü
//   güncelliyoruz (Refresh...). Bu çok daha hızlı ve kaydırma konumu kaybolmuyor.
//
// KULLANIM: "Oyun" objesine GameClock ile birlikte ekle. DebugPanel varsa
// bu script onu otomatik kapatır.
// ============================================================================
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using YourTurnBaby.Core;
using YourTurnBaby.UI.MiniGames;

namespace YourTurnBaby.UI
{
    public partial class PhoneUI : MonoBehaviour
    {
        [Tooltip("Boş bırakabilirsin, kod kendisi oluşturur.")]
        [SerializeField] PanelSettings panelSettings;

        // Hangi ebeveynin telefonuna bakıyoruz ve hangi sekme açık
        ParentId current = ParentId.A;
        string tab = "care";

        GameRules R => GameClock.Instance.Rules;
        GameState S => R.S;

        GameRules subscribedTo;   // bildirimleri dinlediğimiz kurallar nesnesi
        UIDocument doc;
        VisualElement root, screen, content;

        // ---------------------------------------------------------------
        // Unity yaşam döngüsü
        // ---------------------------------------------------------------
        void Start()
        {
            if (GameClock.Instance == null)
            {
                Debug.LogError("PhoneUI: Sahnede GameClock yok. Önce GameClock bileşenini ekle.");
                enabled = false;
                return;
            }

            var debug = GetComponent<DebugPanel>();
            if (debug != null) debug.enabled = false; // eski test ekranını kapat

            if (panelSettings == null)
            {
                // Ekran ölçekleme: telefon boyunu 900 birim kabul et, her ekranda aynı oranda görünsün
                panelSettings = ScriptableObject.CreateInstance<PanelSettings>();
                panelSettings.scaleMode = PanelScaleMode.ScaleWithScreenSize;
                panelSettings.referenceResolution = new Vector2Int(430, 900);
                panelSettings.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
                panelSettings.match = 1f; // yüksekliğe göre ölçekle
            }

            // Unity'nin temel UI teması (kaydırma, buton, yazı alanı gibi parçaların
            // varsayılan görünümü). Yoksa ScrollView bozuk çizilir ve sarı uyarı çıkar.
            if (panelSettings.themeStyleSheet == null)
            {
                var theme = Resources.Load<ThemeStyleSheet>("UI/RuntimeTheme");
                if (theme == null) Debug.LogError("PhoneUI: Resources/UI/RuntimeTheme.tss bulunamadı.");
                else panelSettings.themeStyleSheet = theme;
            }

            SetupSound(); // sesler (PhoneUI.Sound.cs)
            doc = gameObject.AddComponent<UIDocument>();
            doc.panelSettings = panelSettings;

            var top = doc.rootVisualElement;
            top.style.flexGrow = 1;
            var sheet = Resources.Load<StyleSheet>("UI/Main");
            if (sheet == null) Debug.LogError("PhoneUI: Resources/UI/Main.uss bulunamadı.");
            else top.styleSheets.Add(sheet);

            root = E("root");
            root.style.position = Position.Absolute;
            root.style.left = 0; root.style.right = 0; root.style.top = 0; root.style.bottom = 0;
            top.Add(root);

            Loc.SetLang(PlayerPrefs.GetString("ytb-lang", "tr")); // kayıtlı dil
            BuildScreen("care");

            // Tanı (geçici): tıklamalar arayüze ulaşıyor mu? Console'da görünür.
            string input = "";
#if ENABLE_LEGACY_INPUT_MANAGER
            input += " eski-Input";
#endif
#if ENABLE_INPUT_SYSTEM
            input += " yeni-InputSystem";
#endif
            Debug.Log("PhoneUI hazır. Girdi:" + (input == "" ? " yok" : input));
            root.RegisterCallback<PointerDownEvent>(ev =>
            {
                var hit = ev.target as VisualElement;
                string what = hit is Button b ? "buton '" + b.text + "'" : hit is TextElement t ? "yazı '" + t.text + "'" : (hit?.GetType().Name ?? "?");
                Debug.Log("PhoneUI tıklama aldı: " + ev.position + " -> " + what);
            }, TrickleDown.TrickleDown);
        }

        // Telefon ekranının tamamını kurar. Dil değişince baştan kurulur.
        void BuildScreen(string startTab)
        {
            screen = E("screen");
            root.Add(screen);

            BuildStatusBar();
            content = E();
            content.style.flexGrow = 1;
            screen.Add(content);
            BuildCare();
            BuildMessages();
            BuildShop();
            BuildFriends();
            BuildNap();
            BuildAd();
            BuildTabs();
            BuildBanner();
            BuildPopup();
            ShowTab(startTab);
        }

        // Dil değişti: bütün yazılar yeni dilde olsun diye ekranı yeniden kur (JS: lang + render)
        void ChangeLanguage(string lang)
        {
            if (lang == Loc.Lang) return;
            Loc.SetLang(lang);
            PlayerPrefs.SetString("ytb-lang", Loc.Lang);
            PlayerPrefs.Save();

            // Açık pencereleri kapat, listeleri boşalt
            if (game != null) { game.Close(); game = null; }
            CloseHomework();
            if (tutBox != null) { tutBox.RemoveFromHierarchy(); tutBox = null; }
            SpeechInput.Stop();
            speakFor = -1;
            taskRows.Clear();
            shopItems.Clear();
            tabButtons.Clear();
            schSections.Clear();
            spop = null; spopKey = null;
            frSig = null; eventsSig = giftSig = "";

            string keepTab = tab;
            bool keepCfg = cfgOpen;
            root.Clear();
            BuildScreen(keepTab);
            cfgOpen = keepCfg;
            cfgBar.style.display = cfgOpen ? DisplayStyle.Flex : DisplayStyle.None;
            if (bdRes != null) BuildBirthday();
            refreshTimer = 0;
        }

        // Koyu tema: Açık ("l"), Koyu ("d"), Otomatik ("a": 21:00-07:00 arası koyu)  (JS: mode)
        string viewMode;

        void ApplyDarkMode()
        {
            if (viewMode == null) viewMode = PlayerPrefs.GetString("ytb-mode", "a");
            int h = (int)(S.minute / 60) % 24;
            bool dark = viewMode == "d" || (viewMode == "a" && (h >= 21 || h < 7));
            root.EnableInClassList("dk", dark);
        }

        void SetViewMode(string m)
        {
            viewMode = m;
            PlayerPrefs.SetString("ytb-mode", m);
            PlayerPrefs.Save();
            ApplyDarkMode();
            RefreshCfgBar();
        }

        float refreshTimer;

        void Update()
        {
            if (root == null) return;

            // GameClock "Yeni oyun" yaparsa kurallar nesnesi değişir, tekrar dinle
            if (subscribedTo != R)
            {
                if (subscribedTo != null) { subscribedTo.Notified -= OnNotified; subscribedTo.BirthdayReached -= OnBirthday; subscribedTo.SoundCue -= OnSoundCue; }
                subscribedTo = R;
                subscribedTo.SoundCue += OnSoundCue;
                subscribedTo.Notified += OnNotified;
                subscribedTo.BirthdayReached += OnBirthday; // doğum günü penceresi (PhoneUI.Birthday.cs)
                if (S.solo) current = ParentId.A;
            }

            ApplySafeArea();

            // Kurulum yapılmamışsa (ilk açılış ya da Sıfırla sonrası) kurulum ekranını aç
            if (!S.started && setup == null) OpenSetup();

            // Reklam sayacı ve mini oyun her karede ilerler; kurulum ya da reklam açıkken zaman durur
            TickAd();
            if (game != null)
            {
                game.Update(Time.unscaledDeltaTime);
                if (game.Closed) game = null;
            }
            TickHomework();
            TickBirthday(Time.unscaledDeltaTime);
            TickSound();
            TickTutorial(Time.unscaledDeltaTime);
            TickSpeak();
            GameClock.Instance.holdForUI = setup != null || adItem != null;

            refreshTimer -= Time.deltaTime;
            if (refreshTimer > 0) return;
            refreshTimer = 0.2f; // saniyede 5 kez güncellemek yeterli

            ApplyDarkMode();
            RefreshStatusBar();
            if (tab == "care") RefreshCare();
            if (tab == "msg") RefreshMessages();
            if (tab == "shop") RefreshShop();
            if (tab == "fr") RefreshFriends();
            RefreshNap();
            RefreshTabs();
            RefreshBanner();
            RefreshPopups();
        }

        void OnDestroy()
        {
            if (subscribedTo != null) { subscribedTo.Notified -= OnNotified; subscribedTo.BirthdayReached -= OnBirthday; subscribedTo.SoundCue -= OnSoundCue; }
            if (speechHooked) { SpeechInput.Heard -= OnHeard; SpeechInput.Failed -= OnMicFail; }
        }

        // iPhone çentiği ve Android kamera deliği için üst/alt boşluk
        void ApplySafeArea()
        {
            float h = root.layout.height;
            if (float.IsNaN(h) || h <= 0 || Screen.height <= 0) return;
            float k = h / Screen.height;
            Rect sa = Screen.safeArea;
            screen.style.paddingTop = (Screen.height - sa.yMax) * k;
            screen.style.paddingBottom = sa.yMin * k;
        }

        // ---------------------------------------------------------------
        // Küçük yardımcılar: eleman oluşturmayı kısaltır
        // ---------------------------------------------------------------
        static VisualElement E(params string[] classes)
        {
            var e = new VisualElement();
            foreach (var c in classes) e.AddToClassList(c);
            return e;
        }

        static Label L(string text, params string[] classes)
        {
            var l = new Label(text);
            foreach (var c in classes) l.AddToClassList(c);
            return l;
        }

        static Button B(string text, Action onClick, params string[] classes)
        {
            var b = new Button(onClick) { text = text };
            foreach (var c in classes) b.AddToClassList(c);
            return b;
        }

        static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out var c);
            return c;
        }

        static Texture2D Img(string name) => Resources.Load<Texture2D>("UI/Images/" + name);

        static void Show(VisualElement e, bool visible) => e.EnableInClassList("hidden", !visible);

        string Baby => S.babyName;
        string NameOf(ParentId p) => S.Parent(p).name;
        static string HH(float hour) => ((int)hour % 24).ToString("00") + ":00";

        // ---------------------------------------------------------------
        // Durum çubuğu: saat ve "partnere geç" butonu
        // ---------------------------------------------------------------
        Label sbarTime;
        Button switchBtn;

        void BuildStatusBar()
        {
            var bar = E("sbar");
            sbarTime = L("", "sbar-time");
            switchBtn = B("", () =>
            {
                current = R.Other(current);
                popDismissedFor.Clear();
                ShowTab("care");
            }, "switch-btn");
            bar.Add(sbarTime);
            bar.Add(switchBtn);
            var right = E("sbar-right");
            right.Add(B(Loc.Get("settings"), () =>
            {
                cfgOpen = !cfgOpen;
                cfgBar.style.display = cfgOpen ? DisplayStyle.Flex : DisplayStyle.None;
                Debug.Log("Ayarlar " + (cfgOpen ? "açıldı" : "kapandı"));
            }, "cfg-btn"));
            bar.Add(right);
            screen.Add(bar);
            BuildCfgBar();
        }

        // ---------------------------------------------------------------
        // TEST ÇUBUĞU (web'deki üst çubuk: hız, +30 dk, +1 gün, tek kişi, sıfırla)
        // Saat satırındaki "Ayarlar" butonu açıp kapatır.
        // ---------------------------------------------------------------
        VisualElement cfgBar;
        bool cfgOpen;
        readonly Button[] speedBtns = new Button[3];
        Button soloBtn, schoolBtn, sndBtn;
        readonly Button[] modeBtns = new Button[3];
        readonly Button[] langBtns = new Button[3];

        void BuildCfgBar()
        {
            cfgBar = E("cfg");
            cfgBar.style.display = DisplayStyle.None;
            var row1 = E("cfg-row");
            string[] names = { Loc.Get("sp0"), Loc.Get("sp1"), Loc.Get("sp2") };
            for (int i = 0; i < 3; i++)
            {
                int idx = i; // döngü değişkenini kopyala, yoksa hepsi 3 olur
                speedBtns[i] = B(names[i], () => GameClock.Instance.SetSpeed(idx), "seg-btn");
                row1.Add(speedBtns[i]);
            }
            cfgBar.Add(row1);

            var row2 = E("cfg-row");
            row2.Add(B(Loc.Get("skip"), () => { for (int i = 0; i < 30; i++) R.Step(1f); refreshTimer = 0; }, "seg-btn"));
            row2.Add(B(Loc.Get("skipd"), () => { for (int i = 0; i < 1440; i++) R.Step(1f); refreshTimer = 0; }, "seg-btn"));
            soloBtn = B("", () =>
            {
                R.SetSolo(!S.solo);
                if (S.solo) current = ParentId.A;
                refreshTimer = 0;
            }, "seg-btn");
            row2.Add(soloBtn);
            row2.Add(B(Loc.Get("u_setup"), OpenSetup, "seg-btn"));
            // Okul çağına geç (deneme) / Bebeğe dön (JS: #school butonu)
            schoolBtn = B("", () =>
            {
                if (S.stage == 3) R.LeaveSchoolDemo(); else R.EnterSchool(false);
                CloseHomework();
                ShowTab("care");
                refreshTimer = 0;
            }, "seg-btn");

            row2.Add(B(Loc.Get("reset"), () =>
            {
                GameClock.Instance.NewGame();
                current = ParentId.A;
                popDismissedFor.Clear();
                refreshTimer = 0;
            }, "seg-btn"));
            cfgBar.Add(row2);
            var row3 = E("cfg-row");
            row3.Add(schoolBtn);
            // Ses aç/kapa (JS: #snd butonu)
            sndBtn = B("", () => { SoundManager.On = !SoundManager.On; RefreshCfgBar(); }, "seg-btn");
            row3.Add(sndBtn);
            row3.Add(B(Loc.Get("cg_tutAgain"), OpenTutorial, "seg-btn"));
            // Görünüm: Açık / Koyu / Otomatik ve dil: TR / EN / DE (JS: #mode, #lang)
            var row4 = E("cfg-row");
            string[] modes = { "l", "d", "a" };
            for (int i = 0; i < 3; i++)
            {
                string m = modes[i];
                modeBtns[i] = B(Loc.Get("mode_" + m), () => SetViewMode(m), "seg-btn");
                row4.Add(modeBtns[i]);
            }
            cfgBar.Add(row4);
            var row5 = E("cfg-row");
            for (int i = 0; i < 3; i++)
            {
                string lg = Loc.Langs[i];
                langBtns[i] = B(lg.ToUpperInvariant(), () => ChangeLanguage(lg), "seg-btn");
                row5.Add(langBtns[i]);
            }
            cfgBar.Add(row5);
            cfgBar.Add(row3);
            screen.Add(cfgBar);
        }

        // ---------------------------------------------------------------
        // MİNİ OYUNLAR (MiniGames klasörü). JS: cgKind, cgOpen
        // Görev ya da durum butonuna basınca önce mini oyun açılır,
        // bitince asıl iş yapılır. Mini oyunu olmayan işler direkt yapılır.
        // ---------------------------------------------------------------
        MiniGame game;

        // Hangi işin mini oyunu var? (JS: cgKind)
        string GameKind(string action, string task)
        {
            if (!S.started) return null;
            if ((action == "do" && task == "feed") || (action == "stat" && task == "feed")) return S.stage < 3 ? "feed" : null;
            if (action == "do" && task == "diaper") return "diaper";
            if (action == "do" && task == "play" && S.stage < 3) return "tickle";
            if (action == "bath") return S.stage < 3 ? "bath" : "shower"; // okul çağında duş
            return null;
        }

        void RunGame(string kind, Action act, bool ding = false)
        {
            // mini oyunu olmayan görevde "ding" sesi (JS: fire içindeki sfx("ding"))
            if (kind == null || game != null) { act(); if (ding) SoundManager.Sfx("ding"); refreshTimer = 0; return; }
            var pid = current;
            MiniGame g; string title;
            switch (kind)
            {
                case "feed": g = new FeedGame(); title = "fT"; break;
                case "diaper": g = new DiaperGame(); title = "dT"; break;
                case "tickle": g = new TickleGame(); title = "pT"; break;
                case "shower": g = new ShowerGame(); title = "sT"; break;
                default: g = new BathGame(); title = "bT"; break;
            }
            game = g;
            g.Open(screen, S, title,
                () => { act(); refreshTimer = 0; },
                stars => R.AddPoints(pid, stars));
        }

        // ---------------------------------------------------------------
        // KURULUM EKRANI (SetupView.cs). Açıkken zaman durur.
        // ---------------------------------------------------------------
        SetupView setup;

        void OpenSetup()
        {
            if (setup != null) return;
            setupWasStarted = S.started; // ilk kurulum mu? (rehber için)
            setup = new SetupView(R, CloseSetup);
            root.Add(setup.Root); // her şeyin üstünde, tüm ekranı kaplar
            GameClock.Instance.holdForUI = true;
        }

        void CloseSetup()
        {
            if (setup == null) return;
            setup.Root.RemoveFromHierarchy();
            setup = null;
            TutorialAfterSetup(); // ilk kez başladıysa rehberi aç (PhoneUI.Tutorial.cs)
            GameClock.Instance.holdForUI = false;
            current = ParentId.A;
            popDismissedFor.Clear();
            ShowTab("care");
            refreshTimer = 0;
        }

        void RefreshCfgBar()
        {
            for (int i = 0; i < 3; i++) speedBtns[i].EnableInClassList("on", S.speedIndex == i);
            soloBtn.text = Loc.Get(S.solo ? "u_solo" : "u_duo");
            schoolBtn.text = Loc.Get(S.stage == 3 ? "babyDemo" : "schoolDemo");
            string vm = viewMode ?? PlayerPrefs.GetString("ytb-mode", "a");
            string[] modes = { "l", "d", "a" };
            for (int i = 0; i < 3; i++) modeBtns[i].EnableInClassList("on", vm == modes[i]);
            for (int i = 0; i < 3; i++) langBtns[i].EnableInClassList("on", Loc.Lang == Loc.Langs[i]);
            sndBtn.text = Loc.Get(SoundManager.On ? "sndOn" : "sndOff");
            sndBtn.EnableInClassList("on", SoundManager.On);
            soloBtn.EnableInClassList("on", S.solo);
        }

        void RefreshStatusBar()
        {
            sbarTime.text = TimeUtil.Format(S.minute);
            RefreshCfgBar();
            Show(switchBtn, !S.solo);
            switchBtn.text = "↔ " + NameOf(R.Other(current));
        }

        // ---------------------------------------------------------------
        // BAKIM SEKMESİ
        // ---------------------------------------------------------------
        ScrollView careView;
        Label helloSub, helloRoom, helloTitle, moodChip, bubble;
        VisualElement cam;
        Tile tHappy, tRest, tHunger, tSleep, tHyg, tPts, tBday, tBond;
        VisualElement sickCard, settleCard, giftCard, meCard, workPick, workInfo;
        Label sickText, settleText, giftTitle, giftText, giftPartner, meTitle, meText, meReason, workInfoTitle, workInfoText;
        Button docBtn, lullBtn, storyBtn, meBtn, hireBtn, hireBuyBtn;
        VisualElement hireRow;
        VisualElement giftButtons, startCircles, hourCircles;
        readonly List<TaskRow> taskRows = new List<TaskRow>();
        VisualElement eventsList;
        string eventsSig = "";
        string giftSig = "";

        // Bir istatistik kutusu (Mutluluk, Tokluk...)
        class Tile
        {
            public VisualElement root, fill;
            public Label value;
            public Button button;
        }

        Tile MakeTile(VisualElement parent, string label, bool bar = true, bool full = false, string action = null)
        {
            var t = new Tile { root = E("st") };
            if (full) t.root.AddToClassList("full");
            var row = E("st-row");
            row.Add(L(label, "st-label"));
            t.value = L("", "st-label");
            row.Add(t.value);
            t.root.Add(row);
            if (bar)
            {
                var b = E("bar");
                t.fill = E("bar-fill");
                b.Add(t.fill);
                t.root.Add(b);
            }
            if (action != null)
            {
                t.button = B(Loc.Get("sa_" + action), () => StatAction(action), "pill", "st-btn");
                t.root.Add(t.button);
            }
            parent.Add(t.root);
            return t;
        }

        static void SetBar(Tile t, float value, string color)
        {
            t.fill.style.width = Length.Percent(Mathf.Clamp(value, 0, 100));
            t.fill.style.backgroundColor = Hex(color);
        }

        // Her görev satırı
        class TaskRow
        {
            public string id;
            public VisualElement root, dot;
            public Label title, sub, sub2, sub3;
            public Button button;
        }

        void BuildCare()
        {
            careView = new ScrollView(ScrollViewMode.Vertical);
            careView.AddToClassList("app");
            careView.verticalScrollerVisibility = ScrollerVisibility.Hidden;
            careView.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            content.Add(careView);
            // Kenar boşluğu (web: 16px). USS seçicisi Unity 6'da tutmadığı için koddan veriyoruz.
            var cc = careView.contentContainer.style;
            cc.paddingLeft = 16; cc.paddingRight = 16; cc.paddingTop = 2; cc.paddingBottom = 24;

            // Başlık
            var hello = E("hello");
            var left = E();
            helloSub = L("", "hello-sub");
            helloRoom = L("", "hello-sub");
            helloTitle = L("", "hello-title");
            // İsim · gün satırı ve yanında "Dondur (n)" butonu (JS: data-a="frz")
            var subRow = E("sub-row");
            subRow.Add(helloSub);
            freezeBtn = B("", () => R.UseFreeze(current), "pill", "alt", "mini-pill");
            subRow.Add(freezeBtn);
            left.Add(subRow); left.Add(helloRoom); left.Add(helloTitle);
            moodChip = L("", "chip");
            hello.Add(left); hello.Add(moodChip);
            careView.Add(hello);

            // Bebek kamerası
            cam = E("cam");
            cam.Add(L(Loc.Get("eyeHome"), "cam-badge"));
            bubble = L("", "bubble");
            cam.Add(bubble);
            frozenTag = L("", "cam-tag");
            cam.Add(frozenTag);
            careView.Add(cam);

            // İstatistikler
            var stats = E("stats");
            tHappy = MakeTile(stats, Loc.Get("happyL"));
            tRest = MakeTile(stats, Loc.Get("restL"));
            tHunger = MakeTile(stats, Loc.Get("hunL"), action: "feed");
            tSleep = MakeTile(stats, Loc.Get("slpL"), action: "sleep");
            tHyg = MakeTile(stats, Loc.Get("hygL"), action: "bath");
            tPts = MakeTile(stats, Loc.Get("pts"), bar: false);
            tPts.value.RemoveFromClassList("st-label");
            tPts.value.AddToClassList("st-value");
            // puan kutusunda değer başlığın altında dursun
            tPts.root.Q(className: "st-row").style.flexDirection = FlexDirection.Column;
            tBday = MakeTile(stats, Loc.Get("growL"));
            tBond = MakeTile(stats, "", full: true);
            careView.Add(stats);
            BuildSchool(stats); // okul dönemi bölümleri (PhoneUI.School.cs)

            // Ayrılık kartı: çocuk üzgünken görünür (JS: sepHTML)
            sepCard = E("card", "sep");
            sepTitle = L("", "card-title");
            sepCard.Add(sepTitle);
            sepCard.Add(L(Loc.Get("sepS"), "card-text"));
            var sepHead = E("sep-head");
            sepHead.Add(L(Loc.Get("sepHeal")));
            sepPct = L("");
            sepHead.Add(sepPct);
            sepCard.Add(sepHead);
            var sepBar = E("bar");
            sepFill = E("bar-fill", "sep-fill");
            sepBar.Add(sepFill);
            sepCard.Add(sepBar);
            var sepRow = E("btn-row");
            sepTimeBtn = B("", () => { R.SepAct(current, "time"); SoundManager.Sfx("ding"); refreshTimer = 0; }, "pill");
            sepGiftBtn = B("", () => { R.SepAct(current, "gift"); SoundManager.Sfx("ding"); refreshTimer = 0; }, "pill", "alt");
            sepRow.Add(sepTimeBtn); sepRow.Add(sepGiftBtn);
            sepCard.Add(sepRow);
            careView.Add(sepCard);

            // "2 gün sınırsız enerji" kartı (JS: unlHTML)
            unlCard = E("card", "unl");
            unlTitle = L("", "card-title");
            unlText = L(Loc.Get("unlS"), "card-text");
            unlRow = E("btn-row");
            unlVidBtn = B(Loc.Get("unlV"), () => StartAd("unl"), "pill");
            unlRow.Add(unlVidBtn);
            unlRow.Add(B(Loc.Get("unlNo"), () => R.DeclineUnlimited(current), "pill", "alt"));
            unlCard.Add(unlTitle); unlCard.Add(unlText); unlCard.Add(unlRow);
            careView.Add(unlCard);

            // Hasta kartı
            sickCard = E("card", "alert");
            sickText = L("", "card-text");
            docBtn = B("", () => R.TakeToDoctor(current), "pill", "st-btn");
            sickCard.Add(sickText); sickCard.Add(docBtn);
            careView.Add(sickCard);

            // Uykuya dalma kartı (ninni / masal)
            settleCard = E("card");
            settleCard.Add(L("", "card-title"));
            settleText = L("", "card-text");
            settleCard.Add(settleText);
            var lr = E("btn-row");
            lullBtn = B(Loc.Get("lull"), () => DoLullaby(false), "pill");
            storyBtn = B(Loc.Get("storyB"), () => DoLullaby(true), "pill", "alt");
            lr.Add(lullBtn); lr.Add(storyBtn);
            settleCard.Add(lr);
            careView.Add(settleCard);

            // Doğum günü hediyesi kartı
            giftCard = E("card");
            giftCard.style.borderLeftWidth = giftCard.style.borderRightWidth =
                giftCard.style.borderTopWidth = giftCard.style.borderBottomWidth = 2;
            giftCard.style.borderLeftColor = giftCard.style.borderRightColor =
                giftCard.style.borderTopColor = giftCard.style.borderBottomColor = Hex("#ff9f0a");
            giftTitle = L("", "card-title");
            giftText = L("", "card-text");
            giftButtons = E("btn-row");
            giftPartner = L("", "card-text");
            giftCard.Add(giftTitle); giftCard.Add(giftText); giftCard.Add(giftButtons); giftCard.Add(giftPartner);
            careView.Add(giftCard);

            // Kendine zaman kartı
            meCard = E("card");
            meTitle = L(Loc.Get("meT"), "card-title");
            meText = L("", "card-text");
            meBtn = B(Loc.Get("meB"), () => R.MeTimeStart(current), "pill", "alt", "wide");
            meReason = L("", "card-text");
            meCard.Add(meTitle); meCard.Add(meText); meCard.Add(meBtn); meCard.Add(meReason);
            careView.Add(meCard);

            // İş saati seçimi
            workPick = E("card");
            workPick.Add(L(Loc.Get("workT"), "card-title"));
            workPick.Add(L(Loc.Get("workS"), "card-text"));
            workPick.Add(L(Loc.Get("wsL"), "card-label"));
            startCircles = E("circles");
            foreach (int h in new[] { 7, 8, 9, 10, 12 })
            {
                int hour = h; // döngü değişkenini kopyala, yoksa tüm butonlar son değeri kullanır
                var c = B(HH(hour), () => R.SetWorkStart(current, hour), "circle");
                c.userData = hour;
                startCircles.Add(c);
            }
            workPick.Add(startCircles);
            workPick.Add(L(Loc.Get("whL"), "card-label"));
            hourCircles = E("circles");
            foreach (int h in new[] { 0, 4, 6, 8, 10 })
            {
                int hours = h;
                hourCircles.Add(B(hours.ToString(), () => R.SetWorkHours(current, hours), "circle", "big"));
            }
            workPick.Add(hourCircles);
            careView.Add(workPick);

            // Bugünkü iş bilgisi
            workInfo = E("card");
            workInfoTitle = L("", "card-title");
            workInfoText = L("", "card-text");
            // Bakıcı: 30 sn video ya da satın al (JS: data-a="vid"/"buy" data-t="hire")
            hireRow = E("btn-row");
            hireBtn = B(Loc.Get("hireV"), () => StartAd("hire"), "pill");
            hireBuyBtn = B("", () => R.Buy(current, "hire"), "pill", "alt");
            hireRow.Add(hireBtn); hireRow.Add(hireBuyBtn);
            workInfo.Add(workInfoTitle); workInfo.Add(workInfoText); workInfo.Add(hireRow);
            careView.Add(workInfo);

            // Görevler (okulda yerine haftalık program görünür)
            tasksSect = L(Loc.Get("tasks"), "sect");
            careView.Add(tasksSect);
            BuildSpeak(); // konuşma paneli, görevlerin üstünde (PhoneUI.Speak.cs)
            var list = E("list");
            tasksList = list;
            foreach (var k in GameConstants.Tasks)
            {
                var row = new TaskRow { id = k.id, root = E("it") };
                var sq = E("sq");
                sq.style.backgroundColor = Hex(k.color);
                var icon = E("sq-icon");
                icon.style.backgroundImage = new StyleBackground(Img("task_" + k.id));
                sq.Add(icon);
                row.root.Add(sq);

                var body = E("it-body");
                var titleRow = E();
                titleRow.style.flexDirection = FlexDirection.Row;
                titleRow.style.alignItems = Align.Center;
                row.title = L(Loc.Get("t_" + k.id), "it-title");
                row.dot = E("dot");
                titleRow.Add(row.title); titleRow.Add(row.dot);
                body.Add(titleRow);
                row.sub = L("", "it-sub");
                row.sub2 = L("", "it-sub", "warn");
                row.sub3 = L("", "it-sub", "warn");
                body.Add(row.sub); body.Add(row.sub2); body.Add(row.sub3);
                row.root.Add(body);

                string id = k.id;
                row.button = B("", () => TaskButton(id), "pill");
                row.root.Add(row.button);

                list.Add(row.root);
                taskRows.Add(row);
            }
            careView.Add(list);
            careView.Add(schoolBox);

            // Son olaylar
            careView.Add(L(Loc.Get("recent"), "sect"));
            eventsList = E("list");
            careView.Add(eventsList);
        }

        Button freezeBtn, unlVidBtn, sepTimeBtn, sepGiftBtn;
        Label sepTitle, sepPct;
        VisualElement sepCard, sepFill;
        Label frozenTag, unlTitle, unlText;
        VisualElement unlCard, unlRow;

        void RefreshCare()
        {
            var p = S.Parent(current);
            string mood = R.Mood();

            // Başlık
            helloSub.text = NameOf(current) + " · " + Loc.T("dayN", ("n", R.Today + 1));
            helloRoom.text = Loc.T("roomBaby", ("t", R.Night ? 21 : 22));
            helloTitle.text = Loc.T("tt_" + mood, ("baby", Baby));
            freezeBtn.text = Loc.T("useF", ("n", p.freezes));
            freezeBtn.SetEnabled(p.freezes > 0);
            bool frozen = S.minute < S.frozenUntil;
            Show(frozenTag, frozen);
            if (frozen) frozenTag.text = Loc.T("frozen", ("m", Mathf.CeilToInt(S.frozenUntil - S.minute)));

            RefreshSpeak();

            // Ayrılık kartı
            bool sad = R.SepSad();
            Show(sepCard, sad);
            if (sad)
            {
                int hv = Mathf.RoundToInt(S.sep.heal);
                sepTitle.text = Loc.T("sepT", ("baby", Baby));
                sepPct.text = hv + "%";
                sepFill.style.width = Length.Percent(hv);
                float tAt = R.SepTimeAt(current);
                bool wait = tAt > S.minute;
                sepTimeBtn.text = wait ? Loc.T("sepTimeW", ("t", TimeUtil.Format(tAt))) : Loc.Get("sepTime");
                sepTimeBtn.SetEnabled(!wait);
                bool canGift = p.pts >= GameRules.SepGiftCost;
                sepGiftBtn.text = Loc.T(canGift ? "sepGift" : "sepGiftNo", ("n", GameRules.SepGiftCost));
                sepGiftBtn.SetEnabled(canGift);
            }

            // Sınırsız enerji kartı
            bool unlOn = R.UnlimitedOn(current), unlOffer = R.UnlimitedOffered(current);
            Show(unlCard, unlOn || unlOffer);
            Show(unlText, !unlOn); Show(unlRow, !unlOn);
            unlTitle.text = unlOn
                ? Loc.T("unlOn", ("t", Loc.T("dayN", ("n", (int)(p.unlimitedUntil / 1440) + 1)) + " " + TimeUtil.Format(p.unlimitedUntil)))
                : Loc.Get("unlT");
            unlVidBtn.SetEnabled(adItem == null && R.AdsLeft(current) > 0);
            moodChip.text = Loc.Get("ch_" + mood);

            // Kamera görüntüsü ruh haline göre değişir
            // (Tasarımcının çizimleri gelince burası parçalı bebeği gösterecek)
            cam.style.backgroundImage = new StyleBackground(Img("baby_" + mood));
            bool talking = S.wordBubbleUntil > S.minute && S.lastWord >= 0;
            Show(bubble, talking);
            if (talking) bubble.text = Loc.Words[S.lastWord] + "!";

            // İstatistikler
            tHappy.value.text = Mathf.RoundToInt(S.happy) + "%";
            SetBar(tHappy, S.happy, LevelColor(S.happy, "#34c759"));
            tRest.value.text = Mathf.RoundToInt(p.rest).ToString();
            SetBar(tRest, p.rest, p.rest < GameConstants.Tired ? "#ff3b30" : "#5e5ce6");
            tHunger.value.text = Mathf.RoundToInt(S.hunger) + "%";
            SetBar(tHunger, S.hunger, LevelColor(S.hunger, "#34c759"));
            bool asleep = S.napUntil > S.minute;
            tSleep.value.text = asleep ? Loc.Get("slp_z") : Loc.Get(S.sleep >= 60 ? "slp_2" : S.sleep >= 30 ? "slp_1" : "slp_0");
            SetBar(tSleep, S.sleep, S.sleep < 25 ? "#ff3b30" : "#5e5ce6");
            tHyg.value.text = Mathf.RoundToInt(S.hygiene) + "%";
            SetBar(tHyg, S.hygiene, S.hygiene >= 50 ? "#64d2ff" : S.hygiene >= 25 ? "#ff9f0a" : "#ff3b30");
            tPts.value.text = p.pts.ToString();

            float nextBd = S.born + (S.age + 1) * GameConstants.Year;
            int daysLeft = Mathf.Max(0, Mathf.CeilToInt((nextBd - S.minute) / GameConstants.MinutesPerDay));
            tBday.value.text = Loc.T("dLeft", ("n", daysLeft));
            SetBar(tBday, 100f * (1f - (nextBd - S.minute) / GameConstants.Year), "#ff9f0a");

            tBond.root.Q<Label>(className: "st-label").text = Loc.T("bondB", ("baby", Baby));
            tBond.value.text = p.bond.ToString();
            SetBar(tBond, p.bond, p.bond < 30 ? "#ff3b30" : "#34c759");

            RefreshStatButton(tHunger, "feed");
            RefreshStatButton(tSleep, "sleep");
            RefreshStatButton(tHyg, "bath");

            // Hasta kartı
            Show(sickCard, S.sick);
            if (S.sick)
            {
                sickText.text = Loc.T(S.solo ? "sickSolo" : "sickCard", ("baby", Baby));
                bool pressed = current == ParentId.A ? S.doctorA : S.doctorB;
                docBtn.text = pressed ? Loc.Get("docWait") : Loc.Get("docBtn");
                docBtn.SetEnabled(R.CanTakeToDoctor(current));
            }

            // Uykuya dalma kartı
            bool settling = S.stage < 3 && R.IsSettling;
            Show(settleCard, settling);
            if (settling)
            {
                settleCard.Q<Label>(className: "card-title").text = Loc.T("settleT", ("baby", Baby));
                settleText.text = S.settleLulled ? Loc.Get("lullDid") : Loc.Get("settleS");
                bool can = R.CanLullaby(current);
                lullBtn.SetEnabled(can);
                storyBtn.SetEnabled(can);
            }

            RefreshGift();
            RefreshMe();
            RefreshWork();
            foreach (var row in taskRows) RefreshTask(row);
            RefreshEvents();
            RefreshSchoolCare();
        }

        static string LevelColor(float v, string good) => v >= 50 ? good : v >= 25 ? "#ff9f0a" : "#ff3b30";

        // Tokluk/Uyku/Hijyen kutusundaki buton (JS: statCan + statAct)
        bool StatCan(string kind)
        {
            if (!S.solo && R.AtWork(current)) return false;
            if (kind == "feed")
            {
                var f = S.Task("feed");
                return S.stage < 3 && (f.isOpen ? (f.owner == current || f.openFor >= 30) : S.hunger < 50);
            }
            if (kind == "sleep")
            {
                var t = S.Task("sleep");
                return S.stage < 3 && (t.isOpen ? (t.owner == current || t.openFor >= 30)
                                                : (S.sleep < 50 && !(S.napUntil > S.minute) && !R.Night));
            }
            if (kind == "bath") return R.CanBathe(current);
            return false;
        }

        void StatAction(string kind)
        {
            var pid = current;
            if (kind == "feed")
                RunGame(GameKind("stat", "feed"), () => { if (S.Task("feed").isOpen) R.DoTask(pid, "feed"); else R.FeedExtra(pid); });
            if (kind == "sleep") { if (S.Task("sleep").isOpen) R.DoTask(pid, "sleep"); else R.SleepExtra(pid); }
            if (kind == "bath") RunGame(GameKind("bath", ""), () => R.DoBath(pid));
            refreshTimer = 0;
        }

        void RefreshStatButton(Tile t, string kind)
        {
            bool ok = StatCan(kind);
            Show(t.button, ok);
            t.root.EnableInClassList("action", ok);
        }

        void RefreshGift()
        {
            var g = S.gift;
            Show(giftCard, g.active);
            if (!g.active) return;
            giftTitle.text = Loc.T("bdSoon", ("baby", Baby), ("n", g.forAge));
            string mine = g.Of(current);
            if (mine != "")
            {
                giftText.text = Loc.T("giftReady", ("g", Loc.Get("g_" + mine)));
                Show(giftButtons, false);
            }
            else
            {
                giftText.text = Loc.Get("giftNeed");
                Show(giftButtons, true);
                // Seçenekler değiştiyse butonları yeniden kur
                string sig = current + string.Join(",", g.options);
                if (sig != giftSig)
                {
                    giftSig = sig;
                    giftButtons.Clear();
                    foreach (var id in g.options)
                    {
                        string gid = id;
                        var def = GameConstants.FindGift(gid);
                        var b = B(Loc.T("giftCost", ("g", Loc.Get("g_" + gid)), ("p", def.cost)),
                                  () => R.BuyGift(current, gid), "pill");
                        b.userData = gid;
                        giftButtons.Add(b);
                    }
                }
                foreach (var child in giftButtons.Children())
                    child.SetEnabled(R.CanBuyGift(current, (string)child.userData));
            }
            Show(giftPartner, !S.solo);
            if (!S.solo)
            {
                var o = R.Other(current);
                giftPartner.text = Loc.T(g.Of(o) != "" ? "giftPartnerOk" : "giftPartnerNo", ("name", NameOf(o)));
            }
        }

        void RefreshMe()
        {
            Show(meCard, !S.solo);
            if (S.solo) return;
            var p = S.Parent(current);
            var o = R.Other(current);
            if (R.MeOn(current))
            {
                meText.text = Loc.T("meOn", ("t", TimeUtil.Format(p.meUntil)));
                Show(meBtn, false);
                Show(meReason, false);
                return;
            }
            meText.text = Loc.T("meS", ("name", NameOf(o)), ("baby", Baby));
            Show(meBtn, true);
            bool can = R.CanTakeMeTime(current);
            meBtn.SetEnabled(can);
            string why = can ? "" : p.meDay == R.Today ? Loc.Get("meUsed")
                       : (R.AtWork(o) || S.Parent(o).napUntil > 0) ? Loc.T("meNo", ("name", NameOf(o))) : "";
            meReason.text = why;
            Show(meReason, why != "");
        }

        void RefreshWork()
        {
            var p = S.Parent(current);
            bool chose = p.workDay == R.Today;
            Show(workPick, !chose && p.napUntil == 0);
            if (!chose)
            {
                foreach (var c in startCircles.Children())
                    c.EnableInClassList("selected", (int)c.userData == (int)p.workStart);
            }

            float hour = TimeUtil.HourOfDay(S.minute);
            bool showInfo = chose && p.workHours > 0 && hour < p.workStart + p.workHours;
            Show(workInfo, showInfo);
            if (!showInfo) return;

            string a = HH(p.workStart), b = HH(p.workStart + p.workHours);
            workInfoTitle.text = Loc.T(R.WorkOn(current) ? "atWork" : "workToday", ("a", a), ("b", b));
            Show(hireRow, false);
            if (S.solo)
            {
                workInfoText.text = Loc.T("soloSit", ("baby", Baby), ("a", a), ("b", b));
            }
            else if (!R.Overlap(out float s0, out float s1))
            {
                workInfoText.text = Loc.Get("handInfo");
            }
            else if (S.stage == 3 && S.school.care2.on && S.school.care2.kind == "work")
            {
                var f = R.FindFriend(S.school.care2.fr.f);
                workInfoText.text = Loc.T("careWorkS", ("fam", f != null ? f.FamilyName : ""));
            }
            else if (S.sitterDay == R.Today)
            {
                workInfoText.text = Loc.T("sitOn", ("baby", Baby), ("a", HH(s0)), ("b", HH(s1)));
            }
            else
            {
                workInfoText.text = Loc.T("bothWork", ("a", HH(s0)), ("b", HH(s1)));
                Show(hireRow, true);
                hireBtn.SetEnabled(R.CanHireSitter() && R.AdsLeft(current) > 0 && adItem == null);
                hireBuyBtn.SetEnabled(R.CanHireSitter());
                hireBuyBtn.text = Loc.T("buy", ("p", GameRules.Price("hire")));
            }
        }

        // Görev satırı (JS: taskRow)
        void RefreshTask(TaskRow row)
        {
            var k = GameConstants.FindTask(row.id);
            var st = S.Task(row.id);
            var p = S.Parent(current);
            bool mine = st.owner == current;
            bool tired = p.rest < GameConstants.Tired;
            bool night = R.Night;
            string ownerName = NameOf(st.owner);

            row.sub2.text = row.sub3.text = "";
            Show(row.dot, false);
            Show(row.button, false);
            row.button.SetEnabled(true);
            row.button.EnableInClassList("alt", false);
            row.root.EnableInClassList("off", S.stage < k.fromStage);

            if (S.stage < k.fromStage)
            {
                row.sub.text = Loc.Get("locked");
            }
            else if (!st.isOpen)
            {
                row.sub.text = Loc.T("next", ("name", mine ? Loc.Get("you") : ownerName), ("time", TimeUtil.Format(st.nextAt)));
            }
            else if (mine)
            {
                float e = st.openFor;
                float pts = (e < 30 || night) ? k.basePts : e < 60 ? k.basePts / 2f : 0;
                if (tired) pts /= 2;
                row.sub.text = Loc.T("yours", ("m", Mathf.FloorToInt(e)));
                if (e >= 30 && !night && k.id != "talk") row.sub2.text = Loc.Get(e < 60 ? "late" : "late2");
                if (tired) row.sub3.text = Loc.Get("tiredPts");
                row.button.text = Loc.T(k.id == "talk" ? "speakBtn" : "do", ("p", Mathf.RoundToInt(pts)));
                Show(row.button, true);
                Show(row.dot, true);
            }
            else if (st.openFor < GameConstants.StealAfter)
            {
                row.sub.text = Loc.T("wait", ("name", ownerName), ("m", Mathf.CeilToInt(GameConstants.StealAfter - st.openFor)));
                row.button.text = Loc.Get(st.reminded ? "reminded" : "remind");
                row.button.EnableInClassList("alt", true);
                row.button.SetEnabled(R.CanRemind(current, row.id));
                Show(row.button, true);
            }
            else
            {
                row.sub.text = Loc.T("canSteal", ("name", ownerName)) + "  " + Loc.T("costR", ("n", (int)GameConstants.RestSteal));
                if (tired) row.sub2.text = Loc.Get("tired");
                row.button.text = Loc.T(k.id == "talk" ? "speakBtn" : "steal", ("p", k.basePts + 5));
                row.button.SetEnabled(!tired);
                Show(row.button, true);
            }

            if (st.misses > 0 && k.id != "talk" && S.stage >= k.fromStage)
                row.sub3.text = Loc.T("miss", ("n", Mathf.Min(3, st.misses)));

            Show(row.sub2, row.sub2.text != "");
            Show(row.sub3, row.sub3.text != "");
        }

        void TaskButton(string id)
        {
            var st = S.Task(id);
            var pid = current;
            if (st.isOpen && id == "talk" && (st.owner == current || st.openFor >= GameConstants.StealAfter))
                OpenSpeak(); // konuşma görevi: kelimeyi söyle (JS: data-a="talk")
            else if (st.isOpen && (st.owner == current || st.openFor >= GameConstants.StealAfter))
                RunGame(GameKind("do", id), () => R.DoTask(pid, id), ding: true);
            else R.RemindPartner(current, id);
            refreshTimer = 0;
        }

        // Son olaylar listesi: sadece değiştiğinde yeniden kurulur
        void RefreshEvents()
        {
            var inbox = S.Parent(current).inbox;
            string sig = current + ":" + inbox.Count + ":" + (inbox.Count > 0 ? inbox[0].at + inbox[0].key : "");
            if (sig == eventsSig) return;
            eventsSig = sig;
            eventsList.Clear();
            if (inbox.Count == 0)
            {
                var r = E("it");
                r.Add(L(Loc.Get("empty"), "ev-text", "muted"));
                eventsList.Add(r);
                return;
            }
            foreach (var e in inbox)
            {
                var r = E("it");
                r.Add(L(TimeUtil.Format(e.at), "ev-time"));
                r.Add(L(Loc.Format(e, S), "ev-text"));
                eventsList.Add(r);
            }
        }

        // ---------------------------------------------------------------
        // MESAJLAR SEKMESİ
        // ---------------------------------------------------------------
        VisualElement msgView;
        Label msgTitle;
        ScrollView chatScroll;
        TextField msgInput;
        int chatCountShown = -1;
        ParentId chatShownFor;

        void BuildMessages()
        {
            msgView = E("sheet");
            msgTitle = L("", "sheet-title");
            msgView.Add(msgTitle);

            chatScroll = new ScrollView(ScrollViewMode.Vertical);
            chatScroll.AddToClassList("chat");
            chatScroll.verticalScrollerVisibility = ScrollerVisibility.Hidden;
            msgView.Add(chatScroll);

            var quick = E("quick");
            for (int i = 0; i < GameConstants.QuickMessages.Length; i++)
            {
                int idx = i;
                quick.Add(B(Loc.Get("mq" + (i + 1)), () => R.SendQuickMessage(current, idx), "pill", "alt"));
            }
            msgView.Add(quick);

            var typ = E("typ");
            msgInput = new TextField { maxLength = 200 };
            msgInput.AddToClassList("typ-input");
            msgInput.textEdition.placeholder = Loc.Get("msgPh");
            msgInput.RegisterCallback<KeyDownEvent>(ev =>
            {
                if (ev.keyCode == KeyCode.Return || ev.keyCode == KeyCode.KeypadEnter) SendTyped();
            });
            typ.Add(msgInput);
            typ.Add(B(Loc.Get("msgSend"), SendTyped, "pill"));
            msgView.Add(typ);

            content.Add(msgView);
        }

        void SendTyped()
        {
            if (string.IsNullOrWhiteSpace(msgInput.value)) return;
            R.SendMessage(current, msgInput.value);
            msgInput.value = "";
        }

        void RefreshMessages()
        {
            R.MarkRead(current);
            msgTitle.text = NameOf(R.Other(current));
            if (S.chat.Count == chatCountShown && chatShownFor == current) return;
            chatCountShown = S.chat.Count;
            chatShownFor = current;

            chatScroll.Clear();
            if (S.chat.Count == 0)
                chatScroll.Add(L(Loc.Get("msgEmpty"), "soon-text"));
            foreach (var m in S.chat)
            {
                var bubbleEl = E("msg");
                if (m.from == current) bubbleEl.AddToClassList("mine");
                var text = L(m.text, "wrap");
                if (m.from == current) text.style.color = Color.white;
                bubbleEl.Add(text);
                bubbleEl.Add(L(TimeUtil.Format(m.at), "msg-time"));
                chatScroll.Add(bubbleEl);
            }
            // En alta kaydır (bir sonraki karede, boyutlar hesaplandıktan sonra)
            chatScroll.schedule.Execute(() => chatScroll.scrollOffset = new Vector2(0, float.MaxValue));
        }

        // ---------------------------------------------------------------
        // ARKADAŞLAR SEKMESİ (JS: frHTML)
        // ---------------------------------------------------------------
        ScrollView frView;
        Label frCode, frErr;
        Button frShareBtn, frDemoBtn;
        TextField frInput;
        VisualElement frList;
        bool frCopied;
        string frSig; // liste değişmediyse baştan çizme

        void BuildFriends()
        {
            frView = new ScrollView(ScrollViewMode.Vertical);
            frView.AddToClassList("app");
            frView.verticalScrollerVisibility = ScrollerVisibility.Hidden;
            var cc = frView.contentContainer.style;
            cc.paddingLeft = 16; cc.paddingRight = 16; cc.paddingTop = 14; cc.paddingBottom = 24;
            frView.Add(L(Loc.Get("frT"), "sheet-title"));

            // Aile kodumuz
            var codeCard = E("card");
            codeCard.Add(L(Loc.Get("famCode"), "card-label"));
            frCode = L("", "fr-code");
            codeCard.Add(frCode);
            codeCard.Add(L(Loc.Get("frCodeS"), "card-text"));
            var r1 = E("btn-row");
            frShareBtn = B("", () =>
            {
                GUIUtility.systemCopyBuffer = S.famCode;
                frCopied = true;
                refreshTimer = 0;
            }, "pill", "alt");
            r1.Add(frShareBtn);
            codeCard.Add(r1);
            frView.Add(codeCard);

            // Kodla aile ekle
            var addCard = E("card");
            addCard.Add(L(Loc.Get("frAddL"), "card-title"));
            var typ = E("typ");
            frInput = new TextField { maxLength = 8 };
            frInput.AddToClassList("typ-input");
            frInput.textEdition.placeholder = Loc.Get("frAddPh");
            typ.Add(frInput);
            typ.Add(B(Loc.Get("frAdd"), () =>
            {
                bool ok = R.AddFriendByCode(current, frInput.value);
                if (ok) frInput.value = "";
                Show(frErr, !ok);
                frSig = null; refreshTimer = 0;
            }, "pill"));
            addCard.Add(typ);
            frErr = L(Loc.Get("joinBad"), "it-sub", "warn");
            Show(frErr, false);
            addCard.Add(frErr);
            var r2 = E("btn-row");
            frDemoBtn = B(Loc.Get("frDemo"), () =>
            {
                Show(frErr, false);
                R.AddDemoFriend(current);
                frSig = null; refreshTimer = 0;
            }, "pill", "alt");
            r2.Add(frDemoBtn);
            addCard.Add(r2);
            frView.Add(addCard);

            // Liste
            frList = E("list");
            frList.style.marginTop = 10;
            frView.Add(frList);

            var info = L("", "card-text", "muted");
            info.name = "fr-info";
            info.style.marginTop = 10;
            frView.Add(info);
            content.Add(frView);
        }

        void RefreshFriends()
        {
            frCode.text = S.famCode;
            frShareBtn.text = Loc.Get(frCopied ? "copied" : "frShare");
            frDemoBtn.SetEnabled(R.CanAddDemoFriend);
            frView.Q<Label>("fr-info").text = Loc.T("frInfo", ("baby", Baby));

            // Liste sadece değişince baştan çizilir (her 0.2 sn'de değil)
            var sig = new System.Text.StringBuilder();
            foreach (var f in S.friends) sig.Append(f.id).Append(f.pendUntil > 0).Append(f.sleepovers).Append('|');
            sig.Append(FriendCareSig()).Append(current);
            if (sig.ToString() == frSig) return;
            frSig = sig.ToString();

            frList.Clear();
            if (S.friends.Count == 0)
            {
                var empty = E("it");
                empty.Add(L(Loc.Get("frNone"), "it-sub"));
                frList.Add(empty);
                return;
            }
            foreach (var f in S.friends)
            {
                var row = E("it");
                row.Add(SetupView.Avatar(f.look, 40));
                var body = E("it-body");
                body.style.marginLeft = 12;
                body.Add(L(f.FamilyName, "it-title"));
                string sub = Loc.T("frKid", ("kid", f.kid), ("age", f.age));
                var subL = L(sub, "it-sub");
                body.Add(subL);
                if (f.pendUntil > 0) body.Add(L(Loc.Get("frPend"), "it-sub", "warn"));
                else if (f.sleepovers > 0) body.Add(L(Loc.T("frSleeps", ("n", f.sleepovers)), "it-sub"));
                row.Add(body);
                string id = f.id;
                row.Add(B(Loc.Get("frRm"), () => { R.RemoveFriend(id); frSig = null; refreshTimer = 0; }, "pill", "alt"));
                row.style.flexWrap = Wrap.Wrap;
                AddFriendCare(row, f); // okulda: "İşteyken bakar mısınız?" / "Yemeğe çıkıyoruz"
                frList.Add(row);
            }
        }

        // ---------------------------------------------------------------
        // MAĞAZA SEKMESİ (JS: shopHTML)
        // ---------------------------------------------------------------
        ScrollView shopView;
        Label shopRest;

        class ShopItem
        {
            public string id;
            public Button video, buy;
        }
        readonly List<ShopItem> shopItems = new List<ShopItem>();

        void BuildShop()
        {
            shopView = new ScrollView(ScrollViewMode.Vertical);
            shopView.AddToClassList("app");
            shopView.verticalScrollerVisibility = ScrollerVisibility.Hidden;
            var cc = shopView.contentContainer.style;
            cc.paddingLeft = 16; cc.paddingRight = 16; cc.paddingTop = 14; cc.paddingBottom = 24;
            shopView.Add(L(Loc.Get("shopT"), "sheet-title"));

            var restCard = E("card");
            shopRest = L("", "card-title");
            restCard.Add(shopRest);
            restCard.Add(L(Loc.Get("restInfo"), "card-text"));
            shopView.Add(restCard);

            // Ürün kartları: hangisinin videosu var, web'deki sırayla
            AddShopItem("coffee", true);
            AddShopItem("sitter", false);
            AddShopItem("fz", true);
            AddShopItem("heal", false);

            var prem = E("card");
            prem.Add(L(Loc.Get("it_prem"), "card-title"));
            prem.Add(L(Loc.Get("it_prem_d"), "card-text"));
            var pr = E("btn-row");
            var soonBtn = B(Loc.Get("soonBtn"), () => { }, "pill");
            soonBtn.SetEnabled(false);
            pr.Add(soonBtn);
            prem.Add(pr);
            shopView.Add(prem);

            shopView.Add(L(Loc.Get("demo"), "card-text", "muted"));
            content.Add(shopView);
        }

        void AddShopItem(string id, bool hasVideo)
        {
            var it = new ShopItem { id = id };
            var card = E("card");
            card.Add(L(Loc.Get("it_" + id), "card-title"));
            card.Add(L(Loc.Get("it_" + id + "_d"), "card-text"));
            var row = E("btn-row");
            if (hasVideo)
            {
                it.video = B("", () => StartAd(id), "pill", "alt");
                row.Add(it.video);
            }
            it.buy = B("", () => R.Buy(current, id), "pill");
            row.Add(it.buy);
            card.Add(row);
            shopView.Add(card);
            shopItems.Add(it);
        }

        void RefreshShop()
        {
            var p = S.Parent(current);
            shopRest.text = Loc.Get("restL") + ": " + Mathf.RoundToInt(p.rest) + "/100";
            int left = R.AdsLeft(current);
            foreach (var it in shopItems)
            {
                bool ok = R.CanBuy(current, it.id);
                if (it.video != null)
                {
                    it.video.text = Loc.T("watch", ("n", left));
                    it.video.SetEnabled(left > 0 && adItem == null);
                }
                it.buy.text = Loc.T("buy", ("p", GameRules.Price(it.id)));
                it.buy.SetEnabled(ok);
            }
        }

        // ---------------------------------------------------------------
        // UYUYAKALDIN EKRANI (JS: napHTML)
        // Dinlenmen 0'a inince 90 dk uyursun. Kahveyle hemen uyanabilirsin.
        // ---------------------------------------------------------------
        VisualElement napView;
        Label napText;
        Button napVid, napBuy, napUnl;

        void BuildNap()
        {
            napView = E("nap");
            napView.Add(L("Zz", "nap-z"));
            napView.Add(L(Loc.Get("napT"), "nap-title"));
            napText = L("", "nap-text");
            napView.Add(napText);
            napVid = B("", () => StartAd("coffee"), "pill", "nap-btn");
            napBuy = B("", () => R.Buy(current, "coffee"), "pill", "alt", "nap-btn");
            napUnl = B(Loc.Get("unlT") + " · " + Loc.Get("unlV"), () => StartAd("unl"), "pill", "nap-btn", "unl-btn");
            napView.Add(napVid); napView.Add(napBuy); napView.Add(napUnl);
            screen.Add(napView);
        }

        void RefreshNap()
        {
            var p = S.Parent(current);
            bool napping = p.napUntil > 0 && adItem == null;
            Show(napView, napping);
            if (!napping) return;
            napText.text = Loc.T("napS", ("m", Mathf.CeilToInt(p.napUntil - S.minute)));
            int left = R.AdsLeft(current);
            napVid.text = Loc.Get("napWake") + " · " + Loc.T("watch", ("n", left));
            napVid.SetEnabled(left > 0);
            napBuy.text = Loc.Get("napWake") + " · " + GameRules.Price("coffee");
            Show(napUnl, R.UnlimitedOffered(current));
            napUnl.SetEnabled(left > 0);
        }

        // ---------------------------------------------------------------
        // REKLAM VİDEOSU (JS: watch, vid[pid])
        // Süre gerçek saniyedir; bu sırada oyun durur. Bitince ödül verilir.
        // Gerçek reklam (AdMob vb.) Adım 11'de buraya bağlanacak.
        // ---------------------------------------------------------------
        VisualElement adView;
        Label adCount, adSub;
        string adItem;          // izlenen videonun ödülü (null = video yok)
        ParentId adFor;
        float adLeft;           // kalan saniye

        void BuildAd()
        {
            adView = E("adv");
            adView.Add(L(Loc.Get("ad"), "adv-label"));
            adCount = L("", "adv-count");
            adView.Add(adCount);
            adSub = L("", "adv-label");
            adView.Add(adSub);
            adView.Add(L(Loc.Get("adP"), "adv-note"));
            root.Add(adView);
            Show(adView, false);
        }

        void StartAd(string item)
        {
            if (adItem != null) return;
            if (!R.StartAd(current, item, out int seconds)) return;
            adItem = item;
            adFor = current;
            adLeft = seconds;
            refreshTimer = 0;
        }

        // Her karede çağrılır (saniye sayacı akıcı olsun diye 0.2 sn beklemeden)
        void TickAd()
        {
            Show(adView, adItem != null);
            if (adItem == null) return;
            adLeft -= Time.unscaledDeltaTime;
            int n = Mathf.Max(0, Mathf.CeilToInt(adLeft));
            adCount.text = n.ToString();
            adSub.text = Loc.T("adS", ("n", n));
            if (adLeft > 0) return;
            R.Reward(adFor, adItem, 1);
            adItem = null;
            Show(adView, false);
            refreshTimer = 0;
        }

        // ---------------------------------------------------------------
        // ALT SEKME ÇUBUĞU
        // ---------------------------------------------------------------
        readonly Dictionary<string, VisualElement> tabButtons = new Dictionary<string, VisualElement>();
        bool careTabSchool;
        Label msgTabLabel;

        void BuildTabs()
        {
            var bar = E("tabs");
            AddTab(bar, "care", "tab_care", Loc.Get("tabCare"));
            AddTab(bar, "shop", "tab_shop", Loc.Get("tabShop"));
            AddTab(bar, "fr", "tab_friends", Loc.Get("tabFr"));
            msgTabLabel = AddTab(bar, "msg", "tab_msg", Loc.Get("tabMsg"));
            screen.Add(bar);
        }

        Label AddTab(VisualElement bar, string id, string icon, string label)
        {
            var b = new Button(() => ShowTab(id));
            b.AddToClassList("tab");
            var ic = E("tab-icon");
            ic.style.backgroundImage = new StyleBackground(Img(icon));
            var l = L(label, "tab-label");
            b.Add(ic);
            b.Add(l);
            bar.Add(b);
            tabButtons[id] = b;
            return l;
        }

        void ShowTab(string id)
        {
            tab = id;
            Show(careView, id == "care");
            Show(msgView, id == "msg");
            Show(shopView, id == "shop");
            Show(frView, id == "fr");
            frSig = null;
            eventsSig = giftSig = "";
            chatCountShown = -1;
            refreshTimer = 0;
        }

        void RefreshTabs()
        {
            foreach (var kv in tabButtons) kv.Value.EnableInClassList("current", kv.Key == tab);
            // Okulda ilk sekme "Okul" olur
            bool sch = S.stage == 3;
            if (sch != careTabSchool)
            {
                careTabSchool = sch;
                tabButtons["care"].Q<Label>(className: "tab-label").text = Loc.Get(sch ? "tabSchool" : "tabCare");
                tabButtons["care"].Q(className: "tab-icon").style.backgroundImage = new StyleBackground(Img(sch ? "tab_school" : "tab_care"));
            }
            Show(tabButtons["msg"], !S.solo);
            int unread = R.UnreadCount(current);
            msgTabLabel.text = Loc.Get("tabMsg") + (unread > 0 && tab != "msg" ? " (" + unread + ")" : "");
        }

        // ---------------------------------------------------------------
        // ÜSTTEN DÜŞEN BİLDİRİM (banner)
        // ---------------------------------------------------------------
        VisualElement banner;
        Label bannerTime, bannerText;
        float bannerUntil;

        void BuildBanner()
        {
            banner = E("banner");
            var ic = E("banner-ic");
            ic.style.backgroundImage = new StyleBackground(Img("baby_happy"));
            banner.Add(ic);
            var body = E("banner-body");
            var head = E("banner-head");
            head.Add(L("Your Turn, Baby", "banner-app"));
            bannerTime = L("", "banner-time");
            head.Add(bannerTime);
            body.Add(head);
            bannerText = L("", "banner-text");
            body.Add(bannerText);
            banner.Add(body);
            banner.RegisterCallback<ClickEvent>(_ => bannerUntil = 0); // dokununca kapansın
            root.Q(className: "screen").Add(banner);
        }

        void OnNotified(ParentId pid, Notification e)
        {
            if (pid != current) return;
            bannerTime.text = TimeUtil.Format(e.at);
            bannerText.text = Loc.Format(e, S);
            bannerUntil = Time.time + 3.5f;
        }

        void RefreshBanner()
        {
            Show(banner, Time.time < bannerUntil);
        }

        // ---------------------------------------------------------------
        // "SIRA SENDE!" PENCERESİ (JS: popHTML)
        // Sıra bu ebeveyne gelince ortada büyük bir pencere çıkar.
        // "Sonra" denirse o görev için bir daha sormaz.
        // ---------------------------------------------------------------
        VisualElement pop, popSq, popIcon;
        Label popTitle, popText;
        Button popDo;
        string popTaskId;
        readonly HashSet<string> popDismissedFor = new HashSet<string>();

        void BuildPopup()
        {
            pop = E("pop");
            var card = E("pcard");
            popSq = E("pcard-sq");
            popIcon = E("pcard-icon");
            popSq.Add(popIcon);
            card.Add(popSq);
            card.Add(L(Loc.Get("popT").ToUpper(), "pcard-kicker"));
            popTitle = L("", "pcard-title");
            card.Add(popTitle);
            popText = L("", "pcard-text");
            card.Add(popText);
            popDo = B("", () =>
            {
                var pid = current; var id = popTaskId;
                if (id == "talk") { OpenSpeak(); return; }
                RunGame(GameKind("do", id), () => R.DoTask(pid, id), ding: true);
                refreshTimer = 0;
            }, "pill");
            card.Add(popDo);
            card.Add(B(Loc.Get("later"), () => { popDismissedFor.Add(PopKey(popTaskId)); refreshTimer = 0; }, "pill", "alt"));
            pop.Add(card);
            screen.Add(pop);
        }

        // Her görev açılışı için ayrı bir anahtar: "feed@1234"
        string PopKey(string id)
        {
            var st = S.Task(id);
            return current + ":" + id + "@" + Mathf.RoundToInt(S.minute - st.openFor);
        }

        void RefreshPopup()
        {
            popTaskId = null;
            if (tab == "care" && S.Parent(current).napUntil == 0 && speakFor != (int)current)
            {
                foreach (var k in GameConstants.Tasks)
                {
                    var st = S.Task(k.id);
                    if (S.stage < k.fromStage || !st.isOpen || st.owner != current) continue;
                    if (!S.solo && R.AtWork(current)) continue;
                    if (popDismissedFor.Contains(PopKey(k.id))) continue;
                    popTaskId = k.id;
                    break;
                }
            }
            Show(pop, popTaskId != null);
            if (popTaskId == null) return;

            var def = GameConstants.FindTask(popTaskId);
            var t = S.Task(popTaskId);
            popSq.style.backgroundColor = Hex(def.color);
            popIcon.style.backgroundImage = new StyleBackground(Img("task_" + def.id));
            popTitle.text = Loc.Get("t_" + def.id);
            float e = t.openFor;
            float pts = (e < 30 || R.Night) ? def.basePts : e < 60 ? def.basePts / 2f : 0;
            if (S.Parent(current).rest < GameConstants.Tired) pts /= 2;
            bool isT = popTaskId == "talk";
            popText.text = isT ? Loc.Get("popTalk") : (e < 30 || R.Night) ? Loc.Get("popFast") : Loc.Get(e < 60 ? "late" : "late2");
            popDo.text = Loc.T(isT ? "speakBtn" : "do", ("p", Mathf.RoundToInt(pts)));
        }

        // RefreshPopup'tan sonra: okul pencereleri (PhoneUI.School.cs)
        void RefreshPopups()
        {
            // Doğum günü penceresi açıkken "Sıra sende" pencereleri çıkmaz (JS: popHTML içinde bd)
            if (bdRes != null)
            {
                Show(pop, false);
                if (spop != null) { spop.RemoveFromHierarchy(); spop = null; spopKey = null; }
                return;
            }
            RefreshPopup();
            RefreshSchoolPopup();
        }
    }
}
