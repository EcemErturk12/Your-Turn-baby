// ============================================================================
// MiniGame.cs  -  Mini oyunların ortak iskeleti
// ----------------------------------------------------------------------------
// Web oyunundaki karşılığı: cgOpen, cgSay, cgProg, cgMiss, cgGood, cgPop,
// cgWin, cgClose ve faceCtl.
//
// Her mini oyun (besleme, bez, gıdıklama, banyo) bu sınıftan türer ve sadece
// kendi kurallarını yazar: Begin, Tick, OnDown, OnMove, OnUp.
//
// Sahne (Stage) her zaman 364 x 624 birimdir, web'deki sahneyle aynı ölçü.
// Ekrana sığsın diye büyütülüp küçültülür ama içerideki tüm konumlar bu
// 364 x 624 alanına göre yazılır. Böylece web'deki sayılar birebir kullanılır.
//
// Bitiş:
// - Kazanınca yıldız hesaplanır: 3 - hata - (geç kaldıysa 1) + bonus (1 ile 3 arası)
// - 1.7 sn sonra pencere kapanır, asıl iş yapılır (görev, banyo...) ve yıldız kadar puan eklenir.
// - "Hızlıca yap" mini oyunu atlar, işi yapar ama bonus puan vermez.
// - "Kapat" iptal eder, iş yapılmaz.
// ============================================================================
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using YourTurnBaby.Core;

namespace YourTurnBaby.UI.MiniGames
{
    public abstract class MiniGame
    {
        public const float W = 364f, H = 624f;

        public VisualElement Root { get; private set; }
        public bool Closed { get; private set; }

        protected VisualElement Stage;   // 364 x 624 oyun alanı
        protected GameState S;
        protected float T;               // oyun başlayalı geçen saniye
        protected int Misses;
        protected int Bonus;
        protected float Par = 40f;       // bu sürede bitirirsen yıldız kaybetmezsin
        protected bool Finished;
        protected bool Down;             // parmak ekranda mı

        Action onDone;                   // asıl iş (DoTask vb.)
        Action<int> onPoints;            // kazanınca bonus puan
        VisualElement wrap, fxLayer, progFill;
        Label info, missLabel;
        readonly List<(float at, Action fn)> timers = new List<(float, Action)>();
        float shakeLeft;

        // ---------------------------------------------------------------
        // Kurulum
        // ---------------------------------------------------------------
        public void Open(VisualElement parent, GameState state, string titleKey, Action done, Action<int> points)
        {
            S = state;
            onDone = done;
            onPoints = points;

            Root = new VisualElement();
            Root.AddToClassList("cg");

            var head = new VisualElement();
            head.AddToClassList("cgh");
            head.Add(Lbl(Txt(titleKey), "cgh-title"));
            missLabel = Lbl("", "cgm");
            head.Add(missLabel);
            var close = new Button(Close) { text = Txt("close") };
            close.AddToClassList("cgx");
            head.Add(close);
            Root.Add(head);

            info = Lbl("", "cgi");
            Root.Add(info);

            wrap = new VisualElement();
            wrap.AddToClassList("cgs");
            Root.Add(wrap);
            Stage = new VisualElement();
            Stage.AddToClassList("cg-stage");
            Stage.style.position = Position.Absolute;
            Stage.style.width = W;
            Stage.style.height = H;
            Stage.style.transformOrigin = new TransformOrigin(0, 0);
            wrap.Add(Stage);
            wrap.RegisterCallback<GeometryChangedEvent>(_ => Fit());

            var prog = new VisualElement();
            prog.AddToClassList("cgp");
            progFill = new VisualElement();
            progFill.AddToClassList("cgp-fill");
            prog.Add(progFill);
            Root.Add(prog);

            var quick = new Button(() => { if (!Finished) { Finished = true; Finish(0); } }) { text = Txt("quick") };
            quick.AddToClassList("cgq");
            Root.Add(quick);

            // Parmak olayları: hepsi sahneye gelir, koordinatlar 364x624 alanına çevrilir
            Stage.RegisterCallback<PointerDownEvent>(e =>
            {
                if (Finished) return;
                Stage.CapturePointer(e.pointerId);
                Down = true;
                OnDown(Stage.WorldToLocal(e.position));
            });
            Stage.RegisterCallback<PointerMoveEvent>(e =>
            {
                if (Finished) return;
                OnMove(Stage.WorldToLocal(e.position));
            });
            Stage.RegisterCallback<PointerUpEvent>(e =>
            {
                Stage.ReleasePointer(e.pointerId);
                if (Finished) return;
                Down = false;
                OnUp(Stage.WorldToLocal(e.position));
            });

            fxLayer = new VisualElement();
            fxLayer.style.position = Position.Absolute;
            fxLayer.style.left = 0; fxLayer.style.top = 0; fxLayer.style.width = W; fxLayer.style.height = H;
            fxLayer.pickingMode = PickingMode.Ignore;

            parent.Add(Root);
            Begin();
            Stage.Add(fxLayer); // efektler en üstte
        }

        // Sahneyi kutuya sığdır (oranı bozmadan)
        void Fit()
        {
            float w = wrap.resolvedStyle.width, h = wrap.resolvedStyle.height;
            if (float.IsNaN(w) || w <= 0 || h <= 0) return;
            float k = Mathf.Min(w / W, h / H);
            Stage.style.scale = new Scale(new Vector3(k, k, 1));
            Stage.style.left = (w - W * k) / 2;
            Stage.style.top = (h - H * k) / 2;
        }

        // ---------------------------------------------------------------
        // Her karede PhoneUI çağırır
        // ---------------------------------------------------------------
        public void Update(float dt)
        {
            if (Closed) return;
            T += dt;
            for (int i = timers.Count - 1; i >= 0; i--)
            {
                if (T < timers[i].at) continue;
                var fn = timers[i].fn;
                timers.RemoveAt(i);
                if (!Finished || fn == finishFn) fn();
            }
            if (!Finished) Tick(dt);
            face?.Update();
            UpdateFx(dt);
            if (shakeLeft > 0)
            {
                shakeLeft -= dt;
                float x = shakeLeft > 0 ? Mathf.Sin(shakeLeft * 60f) * 8f * (shakeLeft / 0.35f) : 0;
                wrap.style.translate = new Translate(x, 0);
            }
        }

        // ---------------------------------------------------------------
        // Alt sınıfların yazacağı kısımlar
        // ---------------------------------------------------------------
        protected abstract void Begin();
        protected virtual void Tick(float dt) { }
        protected virtual void OnDown(Vector2 p) { }
        protected virtual void OnMove(Vector2 p) { }
        protected virtual void OnUp(Vector2 p) { }

        // ---------------------------------------------------------------
        // Yardımcılar (JS: cgSay, cgProg, cgMiss, cgGood, cgPop, cgLater)
        // ---------------------------------------------------------------
        protected void Say(string key, params (string, object)[] v) => info.text = Txt(key, v);

        protected void Prog(float f) => progFill.style.width = Length.Percent(Mathf.Clamp01(f) * 100f);

        protected void Later(float sec, Action fn) => timers.Add((T + sec, fn));

        protected void Miss(Vector2 p, string key)
        {
            Misses++;
            SoundManager.Sfx("bad");
            missLabel.text = Txt("cgMiss", ("n", Misses));
            shakeLeft = 0.35f;
            if (key != null) Pop(p, Txt(key), false);
            face?.Mood("cry", 0.9f);
        }

        protected void Good(Vector2 p, string key = null)
        {
            SoundManager.Sfx("ding");
            Burst(p, 7);
            if (key != null) Pop(new Vector2(p.x, p.y - 20), Txt(key), true);
        }

        // ---------------------------------------------------------------
        // Görsel efektler: yukarı kayan yazı ve küçük renkli parçacıklar
        // ---------------------------------------------------------------
        class Fx { public VisualElement e; public float age, life; public Vector2 from, vel; public bool text; }
        readonly List<Fx> fx = new List<Fx>();

        protected void Pop(Vector2 p, string text, bool good)
        {
            var l = Lbl(text, "cgpop", good ? "good" : "bad");
            l.pickingMode = PickingMode.Ignore;
            fxLayer.Add(l);
            fx.Add(new Fx { e = l, life = 1.1f, from = p, text = true });
        }

        static readonly Color[] burstColors =
        {
            new Color(1f, 0.8f, 0.2f), new Color(1f, 0.5f, 0.65f), new Color(0.55f, 0.8f, 1f), new Color(0.45f, 0.85f, 0.55f),
        };

        protected void Burst(Vector2 p, int n)
        {
            for (int i = 0; i < n; i++)
            {
                var d = new VisualElement();
                d.AddToClassList("cgpart");
                d.pickingMode = PickingMode.Ignore;
                d.style.backgroundColor = burstColors[i % burstColors.Length];
                float a = Mathf.PI * 2 * i / n + UnityEngine.Random.value * 0.5f, dist = 50 + UnityEngine.Random.value * 40;
                fxLayer.Add(d);
                fx.Add(new Fx { e = d, life = 0.9f, from = p, vel = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * dist });
            }
        }

        void UpdateFx(float dt)
        {
            for (int i = fx.Count - 1; i >= 0; i--)
            {
                var f = fx[i];
                f.age += dt;
                float t = f.age / f.life;
                if (t >= 1) { f.e.RemoveFromHierarchy(); fx.RemoveAt(i); continue; }
                if (f.text)
                {
                    // Yazının ortası noktada; yukarı kayıp kaybolur
                    float w = f.e.resolvedStyle.width, h = f.e.resolvedStyle.height;
                    if (float.IsNaN(w)) w = 0;
                    if (float.IsNaN(h)) h = 0;
                    f.e.style.left = f.from.x - w / 2;
                    f.e.style.top = f.from.y - h / 2 - t * 60f;
                    f.e.style.opacity = t < 0.15f ? t / 0.15f : 1f - (t - 0.15f) / 0.85f;
                }
                else
                {
                    var pos = f.from + f.vel * t;
                    f.e.style.left = pos.x - 4;
                    f.e.style.top = pos.y - 4;
                    f.e.style.opacity = 1f - t;
                }
            }
        }

        // ---------------------------------------------------------------
        // Bebeğin yüzü: mutlu / huysuz / ağlıyor (JS: faceCtl)
        // ---------------------------------------------------------------
        protected class Face
        {
            public VisualElement e;
            public string baseMood;
            string cur;
            float revertAt = -1;
            readonly MiniGame g;

            public Face(MiniGame game, VisualElement el, string mood) { g = game; e = el; baseMood = mood; Set(mood); }

            void Set(string m)
            {
                if (m == cur) return;
                cur = m;
                e.style.backgroundImage = new StyleBackground(Img(g.FacePrefix + m));
            }

            // Geçici yüz ifadesi: sec sonra temel ifadeye döner
            public void Mood(string m, float sec = 0)
            {
                Set(m);
                revertAt = sec > 0 ? g.T + sec : -1;
            }

            public void SetBase(string m) { baseMood = m; Set(m); revertAt = -1; }

            public void Update()
            {
                if (revertAt > 0 && g.T >= revertAt) { revertAt = -1; Set(baseMood); }
            }
        }

        protected Face face;

        // Yüz resimlerinin adı: bebek "face_happy", okul çağı çocuğu "face_kid_happy"
        protected virtual string FacePrefix => "face_";

        protected void MakeFace(float x, float y, float size, string mood)
        {
            var e = Image(null, x, y, size, size);
            face = new Face(this, e, mood);
        }

        // ---------------------------------------------------------------
        // Bitiş (JS: cgWin, cgClose)
        // ---------------------------------------------------------------
        Action finishFn;

        protected void Win()
        {
            if (Finished) return;
            Finished = true;
            float secs = T;
            int stars = Mathf.Clamp(3 - Misses - (secs > Par ? 1 : 0) + Bonus, 1, 3);
            face?.SetBase("happy");
            SoundManager.Sfx("win");

            var ok = new VisualElement();
            ok.AddToClassList("cgok");
            var row = new VisualElement();
            row.AddToClassList("cgstars");
            for (int i = 1; i <= 3; i++)
            {
                var st = new VisualElement();
                st.AddToClassList("cgstar");
                if (i <= stars) st.AddToClassList("on");
                st.style.backgroundImage = new StyleBackground(Img("star"));
                row.Add(st);
            }
            ok.Add(row);
            ok.Add(Lbl(Txt(stars == 3 ? "great" : stars == 2 ? "ok2" : "ok1"), "cgok-title"));
            ok.Add(Lbl(Txt("bonus", ("n", stars)), "cgok-bonus"));
            Root.Add(ok);

            finishFn = () => Finish(stars);
            timers.Add((T + 1.7f, finishFn));
        }

        void Finish(int stars)
        {
            Close();
            onDone?.Invoke();
            if (stars > 0) onPoints?.Invoke(stars);
        }

        public void Close()
        {
            if (Closed) return;
            Closed = true;
            Finished = true;
            OnClose();
            Root.RemoveFromHierarchy();
        }

        protected virtual void OnClose() { }

        // ---------------------------------------------------------------
        // Görsel oluşturma
        // ---------------------------------------------------------------
        protected static Texture2D Img(string name) => Resources.Load<Texture2D>("UI/Games/" + name);

        // Sahneye resim koy (x, y, genişlik, yükseklik 364x624 alanında)
        protected VisualElement Image(string name, float x, float y, float w, float h, VisualElement parent = null)
        {
            var e = new VisualElement();
            e.pickingMode = PickingMode.Ignore;
            e.style.position = Position.Absolute;
            e.style.left = x; e.style.top = y; e.style.width = w; e.style.height = h;
            if (name != null) e.style.backgroundImage = new StyleBackground(Img(name));
            (parent ?? Stage).Add(e);
            return e;
        }

        // Web'den çıkarılan katmanların sahnedeki yerleri (x, y, w, h)
        protected static readonly Dictionary<string, Rect> Layer = new Dictionary<string, Rect>
        {
            { "bath_base", new Rect(0f, 230f, 364f, 393f) },
            { "bath_duck", new Rect(257f, 501f, 44.5f, 49.5f) },
            { "bath_shower", new Rect(157f, 13.5f, 53f, 52.5f) },
            { "diaper_base", new Rect(7.5f, 110f, 349f, 462f) },
            { "diaper_flap", new Rect(137f, 434f, 90f, 86.5f) },
            { "diaper_legs", new Rect(95.5f, 412f, 173f, 149.5f) },
            { "diaper_tabL", new Rect(49.5f, 387.5f, 53.5f, 48.5f) },
            { "diaper_tabR", new Rect(261f, 387.5f, 53.5f, 48.5f) },
            { "diaper_wipe", new Rect(213f, 435f, 66f, 75.5f) },
            { "feed_body", new Rect(94.5f, 122f, 175f, 106f) },
            { "feed_body_swatL", new Rect(121.5f, 111f, 148f, 117f) },
            { "feed_body_swatR", new Rect(94.5f, 111f, 148f, 117f) },
            { "feed_bottle_full", new Rect(136.5f, 282f, 91f, 225f) },
            { "tickle_base", new Rect(7.5f, 110f, 349f, 462f) },
            { "tickle_legL", new Rect(95.5f, 412f, 80.5f, 149f) },
            { "tickle_legR", new Rect(188f, 412f, 80.5f, 149f) },
        };

        protected VisualElement LayerImage(string name, VisualElement parent = null)
        {
            var r = Layer[name];
            return Image(name, r.x, r.y, r.width, r.height, parent);
        }

        protected static Label Lbl(string text, params string[] classes)
        {
            var l = new Label(text);
            foreach (var c in classes) l.AddToClassList(c);
            return l;
        }

        // Mini oyun metinleri (JS: CT). {baby} bebeğin adıyla değişir.
        protected string Txt(string key, params (string, object)[] v)
        {
            var s = Loc.T("cg_" + key, v);
            return s.Replace("{baby}", S != null ? S.babyName : "");
        }

        protected static float Dist(Vector2 a, Vector2 b) => Vector2.Distance(a, b);
    }
}
