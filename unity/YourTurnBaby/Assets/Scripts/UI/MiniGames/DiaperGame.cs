// ============================================================================
// DiaperGame.cs  -  Bez değiştir (JS: cgDiaper)
// ----------------------------------------------------------------------------
// 1. Islak mendille 5 kir lekesini sil (parmağını lekelerin üstünde gezdir)
// 2. Bezin ön kısmını yukarı kaydır
// 3. Sol bandı sağa çek
// 4. Sağ bandı sola çek
// Arada bebek tekme atar (önce uyarı çıkar). Tekme sırasında adım tamamlanırsa hata.
//
// Web'deki çizim 240 x 340'lık bir SVG ve sahneye 1.5167 kat büyütülüp
// 54 birim aşağıdan başlıyor. SvgToStage bu dönüşümü yapar.
// ============================================================================
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace YourTurnBaby.UI.MiniGames
{
    public class DiaperGame : MiniGame
    {
        const float K = 364f / 240f;            // SVG -> sahne ölçeği
        static readonly float OY = (624f - 340f * K) / 2f;
        static Vector2 SvgToStage(float x, float y) => new Vector2(x * K, OY + y * K);
        static Vector2 StageToSvg(Vector2 p) => new Vector2(p.x / K, (p.y - OY) / K);

        int step;                 // 0 = temizlik, 1-3 = bez adımları
        VisualElement legs, flap, tabL, tabR, wipe, warn;
        readonly List<(VisualElement e, Vector2 svg, float v)> dirt = new List<(VisualElement, Vector2, float)>();
        VisualElement target;     // sürüklenen parça
        Vector2 start;
        bool kick;
        float nextKick = 2.6f;

        protected override void Begin()
        {
            Par = 35;
            Say("d0");
            LayerImage("diaper_base");
            legs = LayerImage("diaper_legs");
            legs.style.transformOrigin = new TransformOrigin(Length.Percent(50), 0);

            // Kir lekeleri (JS: 5 elips)
            float[,] pts = { { 102, 246 }, { 120, 254 }, { 138, 246 }, { 110, 264 }, { 130, 264 } };
            for (int i = 0; i < 5; i++)
            {
                var c = SvgToStage(pts[i, 0], pts[i, 1]);
                var e = new VisualElement();
                e.AddToClassList("cgdirt");
                e.pickingMode = PickingMode.Ignore;
                e.style.left = c.x - 10 * K; e.style.top = c.y - 7 * K;
                e.style.width = 20 * K; e.style.height = 14 * K;
                Stage.Add(e);
                dirt.Add((e, new Vector2(pts[i, 0], pts[i, 1]), 1f));
            }

            flap = LayerImage("diaper_flap");
            flap.style.transformOrigin = new TransformOrigin(Length.Percent(50), 0);
            flap.style.opacity = 0.25f;
            tabL = LayerImage("diaper_tabL");
            tabR = LayerImage("diaper_tabR");

            // Yüz: SVG'de (75, 6) noktasında 90 birim
            var fp = SvgToStage(75, 6);
            MakeFace(fp.x, fp.y, 90 * K, "fussy");

            wipe = LayerImage("diaper_wipe");
            warn = Lbl("!", "cgkick");
            warn.pickingMode = PickingMode.Ignore;
            warn.style.position = Position.Absolute;
            warn.style.right = 14; warn.style.top = 80;
            warn.style.opacity = 0;
            Stage.Add(warn);
        }

        VisualElement StepEl(int s) => s == 1 ? flap : s == 2 ? tabL : s == 3 ? tabR : null;

        // Sıradaki parçayı turuncu çerçeveyle göster (JS: .cur)
        void Mark()
        {
            for (int s = 1; s <= 3; s++) StepEl(s).EnableInClassList("cg-cur", s == step);
        }

        bool Hit(VisualElement e, Vector2 p)
        {
            var r = new Rect(e.resolvedStyle.left, e.resolvedStyle.top, e.resolvedStyle.width, e.resolvedStyle.height);
            r.xMin -= 14; r.xMax += 14; r.yMin -= 14; r.yMax += 14; // parmak için biraz pay
            return r.Contains(p);
        }

        void Advance()
        {
            var g = StepEl(step);
            SoundManager.Sfx("rip"); // bez bandı sesi
            g.EnableInClassList("cg-cur", false);
            // Parça yerine oturur (JS: .done)
            if (step == 1) { g.style.translate = new Translate(0, -50 * K); g.style.scale = new Scale(new Vector3(1, 0.62f, 1)); }
            if (step == 2) g.style.translate = new Translate(56 * K, 0);
            if (step == 3) g.style.translate = new Translate(-56 * K, 0);
            var r = g.layout;
            Good(new Vector2(r.x + r.width / 2, r.y + r.height / 2));
            step++;
            Prog(0.3f + (step - 1) / 3f * 0.7f);
            if (step > 3) { Win(); return; }
            Say("d" + step);
            Mark();
        }

        protected override void OnDown(Vector2 p)
        {
            start = p;
            if (step == 0) MoveWipe(p);
            else
            {
                var g = StepEl(step);
                target = Hit(g, p) ? g : null;
            }
        }

        void MoveWipe(Vector2 p)
        {
            wipe.style.left = p.x - 24;
            wipe.style.top = p.y - 24;
        }

        protected override void OnMove(Vector2 p)
        {
            if (!Down) return;
            if (step == 0)
            {
                MoveWipe(p);
                var q = StageToSvg(p);
                float left = 0;
                for (int i = 0; i < dirt.Count; i++)
                {
                    var d = dirt[i];
                    if (d.v > 0 && Dist(q, d.svg) < 20)
                    {
                        d.v = Mathf.Max(0, d.v - 0.07f);
                        d.e.style.opacity = d.v * 0.85f;
                        if (d.v == 0) Burst(p, 4);
                        dirt[i] = d;
                    }
                    left += d.v;
                }
                Prog((1 - left / dirt.Count) * 0.3f);
                if (left <= 0)
                {
                    step = 1;
                    wipe.style.display = DisplayStyle.None;
                    flap.style.opacity = 1;
                    foreach (var d in dirt) d.e.RemoveFromHierarchy();
                    Say("d1");
                    Mark();
                    face.SetBase("happy");
                    face.Mood("happy");
                }
                return;
            }

            if (target == null) return;
            float dx = p.x - start.x, dy = p.y - start.y;
            if (step == 1) target.style.translate = new Translate(0, Mathf.Min(0, dy) * 0.5f);
            else target.style.translate = new Translate(step == 2 ? Mathf.Max(0, dx) * 0.6f : Mathf.Min(0, dx) * 0.6f, 0);

            if ((step == 1 && dy < -40) || (step == 2 && dx > 40) || (step == 3 && dx < -40))
            {
                target.style.translate = new Translate(0, 0);
                target = null;
                if (kick) { Miss(p, "dKick"); return; }
                Advance();
            }
        }

        protected override void OnUp(Vector2 p)
        {
            if (target != null) { target.style.translate = new Translate(0, 0); target = null; }
        }

        protected override void Tick(float dt)
        {
            if (step < 1) return;
            // Tekmeden 0.7 sn önce uyarı, tekme 1.3 sn sürer
            warn.style.opacity = !kick && T > nextKick - 0.7f && T < nextKick ? 1 : 0;
            if (!kick && T >= nextKick)
            {
                kick = true;
                face.Mood("cry", 1.3f);
            }
            if (kick)
            {
                float a = Mathf.Abs(Mathf.Sin((T - nextKick) * Mathf.PI / 0.32f));
                legs.style.translate = new Translate(0, -14 * a);
                legs.style.rotate = new Rotate(Mathf.Sin((T - nextKick) * 20f) * 6f);
                if (T >= nextKick + 1.3f)
                {
                    kick = false;
                    legs.style.translate = new Translate(0, 0);
                    legs.style.rotate = new Rotate(0);
                    nextKick = T + 2.2f + Random.value * 2.2f;
                }
            }
        }
    }
}
