// ============================================================================
// BathGame.cs  -  Banyo zamanı (JS: cgBath)
// ----------------------------------------------------------------------------
// 1. Saçını köpükle: parmağını başın üst kısmında gezdir. Gözlere değme!
// 2. Durula: duş başlığını köpüklerin üstünde gezdir, köpükler patlasın.
// Bonus: suda yüzen ördeğe dokun (+1 yıldız).
// ============================================================================
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace YourTurnBaby.UI.MiniGames
{
    public class BathGame : MiniGame
    {
        int phase = 1, maxBubbles;
        readonly HashSet<string> cells = new HashSet<string>();
        readonly List<(VisualElement e, Vector2 p)> bubbles = new List<(VisualElement, Vector2)>();
        readonly List<(VisualElement e, float born)> drops = new List<(VisualElement, float)>();
        float lastBubble, eyeCd = -10;
        VisualElement duck, shower, foam;
        bool duckHit;

        // Başın merkezi ve yarıçapı (JS: hc)
        static readonly Vector2 HeadC = new Vector2(94 + 88, 112 + 182 * 0.53f);
        const float HeadR = 176 * 0.42f;

        protected override void Begin()
        {
            Par = 35;
            Say("b1");
            LayerImage("bath_base");
            duck = Image("bath_duck", 0, 0, 44.5f, 49.5f);
            MakeFace(94, 112, 176, "fussy");
            foam = new VisualElement();
            foam.pickingMode = PickingMode.Ignore;
            foam.style.position = Position.Absolute;
            foam.style.left = 0; foam.style.top = 0; foam.style.width = W; foam.style.height = H;
            Stage.Add(foam);
            shower = LayerImage("bath_shower");
            shower.style.opacity = 0;
        }

        bool InEyes(Vector2 p) => Mathf.Abs(p.y - HeadC.y) < HeadR * 0.22f && Mathf.Abs(p.x - HeadC.x) < HeadR * 0.75f;

        void AddBubble(float x, float y)
        {
            if (bubbles.Count > 110) return;
            float z = 10 + Random.value * 16;
            var b = new VisualElement();
            b.AddToClassList("cgbubble");
            b.pickingMode = PickingMode.Ignore;
            b.style.left = x - z / 2; b.style.top = y - z / 2;
            b.style.width = z; b.style.height = z;
            b.style.borderTopLeftRadius = b.style.borderTopRightRadius =
                b.style.borderBottomLeftRadius = b.style.borderBottomRightRadius = z / 2;
            foam.Add(b);
            bubbles.Add((b, new Vector2(x, y)));
        }

        protected override void OnDown(Vector2 p)
        {
            // Ördeğe dokundun mu?
            var r = duck.layout;
            r.xMin -= 10; r.xMax += 10; r.yMin -= 10; r.yMax += 10;
            if (!duckHit && r.Contains(p))
            {
                duckHit = true;
                SoundManager.Sfx("quack");
                Down = false;
                Bonus = Mathf.Min(1, Bonus + 1);
                Pop(new Vector2(r.x + 20, r.y), Txt("bDuck"), true);
                face.Mood("happy", 1.2f);
                duck.style.rotate = new Rotate(-20);
                duck.style.scale = new Scale(new Vector3(1.2f, 1.2f, 1));
                return;
            }
            if (phase == 2 && maxBubbles == 0) maxBubbles = bubbles.Count;
            OnMove(p);
        }

        protected override void OnMove(Vector2 p)
        {
            if (!Down) return;
            if (InEyes(p))
            {
                if (T - eyeCd > 1.2f) { eyeCd = T; Miss(new Vector2(p.x, p.y - 30), "bEye"); }
                return;
            }
            if (phase == 1)
            {
                float dx = p.x - HeadC.x, dy = p.y - HeadC.y;
                if (Mathf.Sqrt(dx * dx + dy * dy) < HeadR * 1.15f && dy < -HeadR * 0.25f)
                {
                    cells.Add(Mathf.FloorToInt((dx + HeadR) / (HeadR / 2.2f)) + "_" + Mathf.FloorToInt((dy + HeadR) / (HeadR / 2.5f)));
                    if (T - lastBubble > 0.035f)
                    {
                        lastBubble = T;
                        AddBubble(p.x + Random.Range(-8f, 8f), p.y + Random.Range(-8f, 8f));
                    }
                    Prog(Mathf.Min(1, cells.Count / 10f) * 0.5f);
                    if (cells.Count >= 10 && bubbles.Count >= 28)
                    {
                        phase = 2;
                        Say("b2");
                        shower.style.opacity = 1;
                        face.Mood("happy", 0.9f);
                    }
                }
            }
            else if (phase == 2)
            {
                shower.style.left = p.x - 26;
                shower.style.top = Mathf.Max(0, p.y - 110);
                // Damla
                var d = new VisualElement();
                d.AddToClassList("cgdrop");
                d.pickingMode = PickingMode.Ignore;
                d.style.left = p.x + Random.Range(-10f, 10f);
                d.style.top = p.y - 40;
                foam.Add(d);
                drops.Add((d, T));
                // Yakındaki köpükler patlar
                for (int i = bubbles.Count - 1; i >= 0; i--)
                {
                    if (Dist(bubbles[i].p, p) < 36)
                    {
                        bubbles[i].e.RemoveFromHierarchy();
                        bubbles.RemoveAt(i);
                    }
                }
                Prog(0.5f + 0.5f * (1 - bubbles.Count / (float)Mathf.Max(28, maxBubbles)));
                if (bubbles.Count <= 3)
                {
                    phase = 3;
                    foreach (var b in bubbles) b.e.RemoveFromHierarchy();
                    bubbles.Clear();
                    Say("b3");
                    Win();
                }
            }
        }

        protected override void Tick(float dt)
        {
            // Ördek suda süzülür (JS: left 50% ± 35%, bottom 14% ± 3%)
            float cx = W * (0.5f + Mathf.Sin(T / 1.4f) * 0.35f);
            float bottom = H * (0.14f + Mathf.Sin(T / 0.5f) * 0.03f);
            duck.style.left = cx - 22;
            duck.style.top = H - bottom - 49.5f;

            // Damlalar 0.5 sn'de düşüp kaybolur
            for (int i = drops.Count - 1; i >= 0; i--)
            {
                float a = (T - drops[i].born) / 0.5f;
                if (a >= 1) { drops[i].e.RemoveFromHierarchy(); drops.RemoveAt(i); continue; }
                drops[i].e.style.translate = new Translate(0, a * 40);
                drops[i].e.style.opacity = 1 - a;
            }
        }
    }
}
