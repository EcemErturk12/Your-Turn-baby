// ============================================================================
// ShowerGame.cs  -  Duş zamanı, okul çağı (JS: cgShower)
// ----------------------------------------------------------------------------
// Çocuk artık kendi yıkanıyor. Üç adım:
// 1. Havluyu sürükleyip duş perdesine uzat.
// 2. Saate uygun kıyafeti seç: akşam (18:00 sonrası) pijama, gündüz günlük kıyafet.
//    Yanlış seçim bir hata sayılır.
// 3. Saçını kurut: fön makinesini damlaların üstünde gezdir. Yüzüne yarım
//    saniyeden uzun tutarsan "Ay, sıcak!" (hata).
// Konumlar web oyunundaki ölçülerle aynı (sahne 364 x 624).
// ============================================================================
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace YourTurnBaby.UI.MiniGames
{
    public class ShowerGame : MiniGame
    {
        protected override string FacePrefix => "face_kid_";

        int phase = 1;
        bool drag;
        VisualElement cur, towel, comb, dryer;
        Label bub;
        readonly List<(VisualElement e, Rect r, string id)> clothes = new List<(VisualElement, Rect, string)>();
        VisualElement cloBox;
        string good;

        class Knot { public VisualElement e; public Vector2 p; public float v; }
        readonly List<Knot> knots = new List<Knot>();
        Vector2 facePt;
        float hot, lastHot = -10, lastMove = -1;

        // Perdenin alt sınırı (JS: cur.y + cur.h - 20)
        const float CurBottom = 40 + 349 - 20;
        static readonly Vector2 TowelHome = new Vector2(W / 2 - 36, H - 120);

        protected override void Begin()
        {
            Par = 35;
            // Akşam 18:00'den sonra (ya da sabah 7'den önce) pijama, yoksa günlük kıyafet
            int h = (int)(S.minute / 60) % 24;
            good = h >= 18 || h < 7 ? "pj" : "out";
            Say("s1");

            cur = Image("shower_cur", 25.5f, 0, 327, 399);
            bub = Lbl(Txt("kSay1"), "cgsub");
            bub.style.position = Position.Absolute;
            bub.style.left = W / 2 - 110; bub.style.width = 220;
            bub.style.top = 372;
            bub.style.backgroundColor = Color.white;
            bub.style.color = new Color(0.11f, 0.11f, 0.12f);
            bub.style.fontSize = 14;
            bub.style.paddingTop = bub.style.paddingBottom = 8;
            bub.style.borderTopLeftRadius = bub.style.borderTopRightRadius = bub.style.borderBottomLeftRadius = bub.style.borderBottomRightRadius = 16;
            bub.style.unityTextAlign = TextAnchor.MiddleCenter;
            bub.pickingMode = PickingMode.Ignore;
            Stage.Add(bub);

            towel = Image("shower_towel", 0, 0, 56, 40);
            HomeTowel();

            // Kıyafet seçenekleri (adım 2'de görünür)
            cloBox = new VisualElement();
            cloBox.pickingMode = PickingMode.Ignore;
            cloBox.style.position = Position.Absolute;
            cloBox.style.left = 0; cloBox.style.top = 0; cloBox.style.width = W; cloBox.style.height = H;
            cloBox.style.display = DisplayStyle.None;
            Stage.Add(cloBox);
            string[] ids = { "pj", "out", "swim" };
            string[] keys = { "cPj", "cOut", "cSwim" };
            float bw = (W - 20 - 16) / 3f, bh = 78, by = H - 14 - bh;
            for (int i = 0; i < 3; i++)
            {
                var r = new Rect(10 + i * (bw + 8), by, bw, bh);
                var b = new VisualElement();
                b.pickingMode = PickingMode.Ignore;
                b.style.position = Position.Absolute;
                b.style.left = r.x; b.style.top = r.y; b.style.width = r.width; b.style.height = r.height;
                b.style.backgroundColor = Color.white;
                b.style.borderTopLeftRadius = b.style.borderTopRightRadius = b.style.borderBottomLeftRadius = b.style.borderBottomRightRadius = 16;
                b.style.alignItems = Align.Center;
                b.style.justifyContent = Justify.Center;
                var ic = new VisualElement();
                ic.pickingMode = PickingMode.Ignore;
                ic.style.width = 36; ic.style.height = 36;
                ic.style.backgroundImage = new StyleBackground(Img("clo_" + ids[i]));
                b.Add(ic);
                var l = Lbl(Txt(keys[i]), "cgsub");
                l.style.fontSize = 13;
                l.pickingMode = PickingMode.Ignore;
                b.Add(l);
                cloBox.Add(b);
                clothes.Add((b, r, ids[i]));
            }

            // Saç kurutma sahnesi (adım 3)
            comb = new VisualElement();
            comb.pickingMode = PickingMode.Ignore;
            comb.style.position = Position.Absolute;
            comb.style.left = 0; comb.style.top = 0; comb.style.width = W; comb.style.height = H;
            comb.style.display = DisplayStyle.None;
            Stage.Add(comb);
            Image("shower_body", 64, 208, 236, 250, comb);
            dryer = Image("shower_dryer", 0, 0, 80, 68);
            dryer.style.display = DisplayStyle.None;
        }

        void HomeTowel()
        {
            // Resim web'deki 72x72 kutunun içinde (8, 16) kayık duruyor
            towel.style.left = TowelHome.x + 8;
            towel.style.top = TowelHome.y + 16;
        }

        protected override void OnDown(Vector2 p)
        {
            if (phase == 1)
            {
                var r = new Rect(TowelHome.x, TowelHome.y, 72, 72);
                if (r.Contains(p)) drag = true;
                return;
            }
            if (phase == 2)
            {
                foreach (var c in clothes)
                {
                    if (!c.r.Contains(p)) continue;
                    var top = new Vector2(c.r.center.x, c.r.y);
                    if (c.id == good)
                    {
                        bub.text = Txt("sOk");
                        Good(top);
                        Prog(0.6f);
                        phase = 0; // geçiş sırasında tıklama yok
                        Later(0.7f, ToComb);
                    }
                    else
                    {
                        bub.text = Txt("sNo");
                        Miss(top, null);
                    }
                    return;
                }
                return;
            }
            if (phase == 3)
            {
                lastMove = T;
                SoundManager.DryerOn();
                ShowDryer(p);
            }
        }

        protected override void OnMove(Vector2 p)
        {
            if (phase == 1 && drag)
            {
                towel.style.left = p.x - 36 + 8;
                towel.style.top = p.y - 36 + 16;
                if (p.y < CurBottom) { drag = false; Give(); }
                return;
            }
            if (phase != 3 || !Down || lastMove < 0) return;
            float dt = Mathf.Min(0.08f, T - lastMove) * 1000f; // milisaniye
            lastMove = T;
            ShowDryer(p);
            var a = new Vector2(p.x - 22, p.y); // fönün ağzı

            // Yüzüne tutma
            if (Dist(a, facePt) < 42)
            {
                hot += dt;
                if (hot > 500 && T - lastHot > 1.2f) { lastHot = T; hot = 0; Miss(new Vector2(a.x, a.y - 30), "sHot"); }
            }
            else hot = Mathf.Max(0, hot - dt);

            int done = 0;
            foreach (var k in knots)
            {
                if (k.v < 1 && Dist(a, k.p) < 46)
                {
                    k.v = Mathf.Min(1, k.v + dt / 650f);
                    k.e.style.opacity = 1 - k.v;
                    float sc = 1 - k.v * 0.6f;
                    k.e.style.scale = new Scale(new Vector3(sc, sc, 1));
                    if (k.v >= 1) Burst(k.p, 4);
                }
                if (k.v >= 1) done++;
            }
            if (knots.Count > 0)
            {
                Prog(0.6f + done / (float)knots.Count * 0.4f);
                if (done == knots.Count)
                {
                    phase = 4;
                    dryer.style.display = DisplayStyle.None;
                    SoundManager.DryerOff();
                    Win();
                }
            }
        }

        protected override void OnUp(Vector2 p)
        {
            if (drag) { drag = false; HomeTowel(); }
            lastMove = -1;
            dryer.style.display = DisplayStyle.None;
            SoundManager.DryerOff();
        }

        void ShowDryer(Vector2 p)
        {
            dryer.style.display = DisplayStyle.Flex;
            dryer.style.left = p.x - 4 + 2;
            dryer.style.top = p.y - 30 + 6;
        }

        // Oyun kapanınca fön sesi sussun
        protected override void OnClose() => SoundManager.DryerOff(false);

        // Havlu perdeye ulaştı
        void Give()
        {
            phase = 2;
            towel.style.display = DisplayStyle.None;
            Good(new Vector2(W / 2, 40 + 349 * 0.5f));
            Prog(0.33f);
            Say("s2");
            bub.text = Txt("kSay2");
            cloBox.style.display = DisplayStyle.Flex;
        }

        // Giyindi: saç kurutma
        void ToComb()
        {
            phase = 3;
            cur.style.display = DisplayStyle.None;
            bub.style.display = DisplayStyle.None;
            cloBox.style.display = DisplayStyle.None;
            comb.style.display = DisplayStyle.Flex;
            // Çocuğun yüzü: web'de 200 px, ortada, üstten %6
            var fe = Image(null, W / 2 - 100, 37, 200, 200, comb);
            face = new Face(this, fe, "fussy");
            facePt = new Vector2(W / 2, 37 + 200 * 0.55f);
            Say("s3");
            // Saçtaki 7 ıslak nokta (JS: kn)
            float[,] d = { { -.36f, -.18f }, { -.22f, -.36f }, { 0, -.42f }, { .22f, -.36f }, { .36f, -.18f }, { .4f, .06f }, { -.4f, .06f } };
            var c = new Vector2(W / 2, 37 + 100);
            for (int i = 0; i < 7; i++)
            {
                var pt = new Vector2(c.x + d[i, 0] * 200, c.y + d[i, 1] * 200);
                var e = Image("drop", pt.x - 13, pt.y - 16, 26, 26, comb);
                knots.Add(new Knot { e = e, p = pt });
            }
        }
    }
}
