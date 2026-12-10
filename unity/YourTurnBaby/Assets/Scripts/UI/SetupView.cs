// ============================================================================
// SetupView.cs  -  "Bebeğinizi hazırlayın" ekranı (ilk açılış ve Ayarlar)
// ----------------------------------------------------------------------------
// Web oyunundaki karşılığı: setupHTML() ve hsRow().
//
// Nasıl çalışır:
// - Açılınca GameRules.NewDraft() ile bir taslak alınır.
// - Her buton taslağı değiştirir ve kartı baştan çizer (Rebuild).
//   Web'de de her tıklamada render() ile HTML baştan yazılıyordu, aynı fikir.
// - Yazı alanları (isimler) değişince taslağa anında yazılır,
//   böylece kart yeniden çizilince yazdıkların kaybolmaz.
// - "Başla"ya basınca GameRules.ApplySetup(taslak) çağrılır ve ekran kapanır.
// ============================================================================
using System;
using UnityEngine;
using UnityEngine.UIElements;
using YourTurnBaby.Core;

namespace YourTurnBaby.UI
{
    public class SetupView
    {
        readonly GameRules R;
        readonly Action onDone;
        readonly SetupDraft d;
        readonly VisualElement overlay;
        readonly ScrollView scroll;
        readonly VisualElement card;

        public VisualElement Root => overlay;

        public SetupView(GameRules rules, Action onDone)
        {
            R = rules;
            this.onDone = onDone;
            d = R.NewDraft();

            overlay = new VisualElement();
            overlay.AddToClassList("modal");
            scroll = new ScrollView(ScrollViewMode.Vertical);
            scroll.AddToClassList("modal-scroll");
            scroll.verticalScrollerVisibility = ScrollerVisibility.Hidden;
            overlay.Add(scroll);
            card = new VisualElement();
            card.AddToClassList("mcard");
            scroll.Add(card);
            Rebuild();
        }

        // Seçili temanın vurgu rengi (seçili butonun çerçevesi ve Başla butonu)
        Color Accent => Hex(GameConstants.FindTheme(d.theme).accent);

        void Rebuild()
        {
            var keep = scroll.scrollOffset; // kaydırma yeri kaybolmasın
            card.Clear();

            card.Add(Lbl(Loc.Get("setupT"), "m-title"));

            // Nasıl oynayacaksın?
            var f = Field(Loc.Get("playL"));
            f.Add(Ops(
                Op(Loc.Get("playDuo"), !d.solo, () => d.solo = false),
                Op(Loc.Get("playSolo"), d.solo, () => d.solo = true)));
            if (d.solo) f.Add(Lbl(Loc.Get("soloInfo"), "m-note"));

            // Partnerinle bağlan
            if (!d.solo) BuildPairing();

            // Aile durumu: Birlikte / Ayrı (oyun başladıktan sonra, iki kişide)
            if (R.S.started && !d.solo)
            {
                f = Field(Loc.Get("famSt"));
                f.Add(Ops(
                    Op(Loc.Get("famTog"), !d.sep, () => d.sep = false),
                    Op(Loc.Get("famSep"), d.sep, () => d.sep = true)));
                if (d.sep)
                {
                    string bn = string.IsNullOrWhiteSpace(d.baby) ? R.S.babyName : d.baby;
                    f.Add(Lbl(Loc.T("famSepInfo", ("baby", bn)), "m-note"));
                }
            }

            // Bebeğin adı
            f = Field(Loc.Get("babyName"));
            f.Add(Input(d.baby, 16, v => d.baby = v));

            // Cinsiyet
            f = Field(Loc.Get("gender"));
            f.Add(Ops(
                Op(Loc.Get("g_f"), d.gender == "f", () => d.gender = "f"),
                Op(Loc.Get("g_m"), d.gender == "m", () => d.gender = "m"),
                Op(Loc.Get("g_s"), d.gender == "s", () => d.gender = "s")));

            // Oda teması: küçük oda önizlemesi (duvar, zemin, mobilya renkleri)
            f = Field(Loc.Get("themeL"));
            var themes = new Button[GameConstants.Themes.Length];
            for (int i = 0; i < themes.Length; i++)
            {
                var th = GameConstants.Themes[i];
                var b = Op(Loc.Get("th_" + th.id), d.theme == th.id, () => d.theme = th.id);
                b.Insert(0, RoomThumb(th));
                themes[i] = b;
            }
            f.Add(Ops(themes));

            // Ebeveynler
            BuildParent(ParentId.A);
            if (!d.solo) BuildParent(ParentId.B);

            card.Add(Lbl(Loc.Get(d.solo ? "soloLook" : "lookInfo"), "m-note", "m-gap"));

            // Başla / Kaydet
            bool can = R.CanStart(d);
            string goText = can ? Loc.Get(R.S.started ? "save" : "start") : Loc.Get("pairNeed");
            var go = new Button(() =>
            {
                if (!R.CanStart(d)) return;
                R.ApplySetup(d);
                onDone?.Invoke();
            }) { text = goText };
            go.AddToClassList("m-start");
            go.style.backgroundColor = Accent;
            go.SetEnabled(can);
            card.Add(go);

            scroll.schedule.Execute(() => scroll.scrollOffset = keep);
        }

        void BuildPairing()
        {
            var f = Field(Loc.Get("pairL"));
            var S = R.S;
            if (S.paired)
            {
                var ok = new VisualElement();
                ok.AddToClassList("m-ok");
                ok.Add(Lbl(Loc.T("pairOk", ("a", d.nameA), ("b", d.nameB)), "bold", "wrap"));
                ok.Add(Lbl(Loc.Get("famCode") + ": " + S.famCode, "m-note"));
                f.Add(ok);
                return;
            }
            f.Add(Ops(
                Op(Loc.Get("pairNew"), d.pairMode == "new", () => { d.pairMode = "new"; d.joinError = false; }),
                Op(Loc.Get("pairJoin"), d.pairMode == "join", () => { d.pairMode = "join"; d.joinError = false; })));

            if (d.pairMode == "new")
            {
                f.Add(Lbl(Loc.Get("famCode"), "m-note", "m-center", "m-gap"));
                f.Add(Lbl(S.famCode, "m-code"));
                f.Add(Lbl("yourturnbaby.app/j/" + S.famCode.Replace("-", ""), "m-note", "m-center"));
                var share = Op(Loc.Get(d.copied ? "copied" : "shareLink"), false, () =>
                {
                    GUIUtility.systemCopyBuffer = "https://yourturnbaby.app/j/" + S.famCode.Replace("-", "");
                    d.copied = true;
                });
                var demo = Op(Loc.Get("pairDemo"), false, () => R.PairDemo());
                var row = Ops(share, demo);
                row.AddToClassList("m-gap");
                f.Add(row);
                f.Add(Lbl(Loc.Get("pairWait"), "m-note", "m-gap"));
            }
            else
            {
                var row = new VisualElement();
                row.AddToClassList("typ");
                row.AddToClassList("m-gap");
                var input = Input(d.joinCode, 8, v => d.joinCode = v);
                input.style.flexGrow = 1;
                input.style.marginRight = 8;
                row.Add(input);
                var join = new Button(() =>
                {
                    d.joinError = !R.JoinFamily(d.joinCode);
                    Rebuild();
                }) { text = Loc.Get("joinBtn") };
                join.AddToClassList("pill");
                join.style.backgroundColor = Accent;
                row.Add(join);
                f.Add(row);
                if (d.joinError) f.Add(Lbl(Loc.Get("joinBad"), "m-note", "m-err"));
            }
        }

        void BuildParent(ParentId pid)
        {
            var l = d.LookOf(pid);
            var f = Field(Loc.Get(pid == ParentId.A ? "youL" : "partnerL"));
            f.AddToClassList("m-parent");

            // Avatar + isim
            var top = new VisualElement();
            top.AddToClassList("m-ptop");
            top.Add(Avatar(l, 72));
            var name = Input(pid == ParentId.A ? d.nameA : d.nameB, 20, v =>
            {
                if (pid == ParentId.A) d.nameA = v; else d.nameB = v;
            });
            name.style.flexGrow = 1;
            name.style.marginLeft = 12;
            top.Add(name);
            f.Add(top);

            // Çocuk nasıl seslensin
            f.Add(Lbl(Loc.Get("roleL"), "m-note", "m-gap"));
            f.Add(Ops(
                Op(Loc.Get("role_m"), l.r == "m", () => l.r = "m"),
                Op(Loc.Get("role_f"), l.r == "f", () => l.r = "f"),
                Op(Loc.Get("role_n"), l.r == "n", () => l.r = "n")));

            // Ten rengi
            f.Add(Lbl(Loc.Get("skinL"), "m-note", "m-gap"));
            var skins = new Button[GameConstants.Skin.Length];
            for (int i = 0; i < skins.Length; i++)
            {
                int k = i;
                skins[i] = Op("", l.sk == k, () => l.sk = k);
                skins[i].Add(Dot(GameConstants.Skin[k][1]));
            }
            f.Add(Ops(skins));

            // Saç rengi, boyu ve şekli
            f.Add(Lbl(Loc.Get("hairL"), "m-note", "m-gap"));
            var hairs = new Button[GameConstants.Hair.Length];
            for (int i = 0; i < hairs.Length; i++)
            {
                int k = i;
                hairs[i] = Op("", l.hc == k, () => l.hc = k);
                hairs[i].Add(Dot(GameConstants.Hair[k][0]));
            }
            f.Add(Ops(hairs));

            int len = GameConstants.HairLen[l.hs], curl = GameConstants.HairCurl[l.hs];
            var lens = new Button[3];
            for (int i = 0; i < 3; i++)
            {
                int k = i;
                lens[i] = Op(Loc.Get("hl_" + k), len == k, () => GameRules.SetHair(l, k, null));
            }
            var r1 = Ops(lens); r1.AddToClassList("m-gap6"); f.Add(r1);
            var r2 = Ops(
                Op(Loc.Get("hc_0"), curl == 0, () => GameRules.SetHair(l, null, 0)),
                Op(Loc.Get("hc_1"), curl == 1, () => GameRules.SetHair(l, null, 1)));
            r2.AddToClassList("m-gap6"); f.Add(r2);
        }

        // ---------------------------------------------------------------
        // Yardımcılar
        // ---------------------------------------------------------------

        // Başlıklı bölüm (JS: <div class="field"><span>başlık</span>...)
        VisualElement Field(string title)
        {
            var f = new VisualElement();
            f.AddToClassList("m-field");
            f.Add(Lbl(title, "m-label"));
            card.Add(f);
            return f;
        }

        // Yan yana eşit genişlikte seçenekler (JS: .ops)
        static VisualElement Ops(params Button[] buttons)
        {
            var row = new VisualElement();
            row.AddToClassList("m-ops");
            for (int i = 0; i < buttons.Length; i++)
            {
                if (i < buttons.Length - 1) buttons[i].style.marginRight = 8;
                row.Add(buttons[i]);
            }
            return row;
        }

        // Tek seçenek butonu (JS: .op). Seçiliyse beyaz zemin ve renkli çerçeve.
        Button Op(string text, bool selected, Action onClick)
        {
            // Yazıyı Button.text yerine içine Label olarak koyuyoruz,
            // böylece renk noktası ya da oda resmi yazının üstüne binmiyor.
            var b = new Button(() => { onClick(); Rebuild(); });
            b.AddToClassList("m-op");
            if (!string.IsNullOrEmpty(text)) b.Add(Lbl(text, "m-op-text"));
            if (selected)
            {
                b.AddToClassList("on");
                var c = Accent;
                b.style.borderTopColor = c; b.style.borderBottomColor = c;
                b.style.borderLeftColor = c; b.style.borderRightColor = c;
            }
            return b;
        }

        static TextField Input(string value, int max, Action<string> onChange)
        {
            var t = new TextField { value = value ?? "", maxLength = max };
            t.AddToClassList("typ-input");
            t.RegisterValueChangedCallback(ev => onChange(ev.newValue));
            return t;
        }

        static Label Lbl(string text, params string[] classes)
        {
            var l = new Label(text);
            foreach (var c in classes) l.AddToClassList(c);
            return l;
        }

        static VisualElement Dot(string hex)
        {
            var e = new VisualElement();
            e.AddToClassList("m-dot");
            e.style.backgroundColor = Hex(hex);
            return e;
        }

        static VisualElement RoomThumb(ThemeDef th)
        {
            var room = new VisualElement();
            room.AddToClassList("m-room");
            room.style.backgroundColor = Hex(th.wall);
            var furniture = new VisualElement();
            furniture.AddToClassList("m-room-crib");
            furniture.style.backgroundColor = Hex(th.wood);
            room.Add(furniture);
            var floor = new VisualElement();
            floor.AddToClassList("m-room-floor");
            floor.style.backgroundColor = Hex(th.floor);
            room.Add(floor);
            return room;
        }

        // Basit avatar: ten renginde yuvarlak yüz, üstünde saç.
        // Tasarımcının çizimleri gelince bunun yerine resim koyacağız.
        public static VisualElement Avatar(Look l, float size)
        {
            var hair = Hex(GameConstants.Hair[l.hc][0]);
            int len = GameConstants.HairLen[l.hs];
            bool curly = GameConstants.HairCurl[l.hs] == 1;

            var box = new VisualElement();
            box.style.width = size; box.style.height = size;
            box.style.flexShrink = 0;

            // Uzun saç: yüzün arkasında, omuza kadar
            if (len == 1)
            {
                var back = Round(size * 0.9f, size * 0.85f, hair, size * 0.3f);
                back.style.left = size * 0.05f; back.style.top = size * 0.12f;
                box.Add(back);
            }
            // Topuz: başın üstünde küçük yuvarlak
            if (len == 2)
            {
                float b = size * 0.32f;
                var bun = Round(b, b, hair, b / 2);
                bun.style.left = (size - b) / 2; bun.style.top = 0;
                box.Add(bun);
            }
            float face = size * 0.72f;
            var head = Round(face, face, Hex(GameConstants.Skin[l.sk][1]), face / 2);
            head.style.left = (size - face) / 2; head.style.top = size * 0.18f;
            box.Add(head);

            // Saç kapağı: kıvırcıksa biraz daha kabarık
            float capW = face * (curly ? 1.12f : 1.02f), capH = face * (curly ? 0.5f : 0.42f);
            var cap = Round(capW, capH, hair, 0);
            cap.style.borderTopLeftRadius = capW / 2; cap.style.borderTopRightRadius = capW / 2;
            cap.style.borderBottomLeftRadius = capW * 0.15f; cap.style.borderBottomRightRadius = capW * 0.15f;
            cap.style.left = (size - capW) / 2; cap.style.top = size * 0.18f - (curly ? size * 0.05f : size * 0.02f);
            box.Add(cap);
            return box;
        }

        static VisualElement Round(float w, float h, Color c, float radius)
        {
            var e = new VisualElement();
            e.style.position = Position.Absolute;
            e.style.width = w; e.style.height = h;
            e.style.backgroundColor = c;
            e.style.borderTopLeftRadius = radius; e.style.borderTopRightRadius = radius;
            e.style.borderBottomLeftRadius = radius; e.style.borderBottomRightRadius = radius;
            return e;
        }

        static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out var c);
            return c;
        }
    }
}
