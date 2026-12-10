// ============================================================================
// TickleGame.cs  -  Oyun zamanı / gıdıklama (JS: cgTickle)
// ----------------------------------------------------------------------------
// 1. Parmağını bebeğin göbeğinde sağa sola gezdir (12 gıdık).
//    Arada bebek "Yeter! Biraz nefes" der: o sırada gıdıklarsan hata.
// 2. Minik ayaklarına dokun (4 kez).
// ============================================================================
using UnityEngine;
using UnityEngine.UIElements;

namespace YourTurnBaby.UI.MiniGames
{
    public class TickleGame : MiniGame
    {
        const float K = 364f / 240f;
        static readonly float OY = (624f - 340f * K) / 2f;
        static Vector2 SvgToStage(float x, float y) => new Vector2(x * K, OY + y * K);
        static Vector2 StageToSvg(Vector2 p) => new Vector2(p.x / K, (p.y - OY) / K);

        int phase = 1, tk, dir, toes, nextOver;
        float? lastX;
        float acc;
        bool over;
        float overEnd = -1, calmAt = -1;
        VisualElement[] legs = new VisualElement[2];
        float[] legKickAt = { -10, -10 };
        VisualElement[] footRings = new VisualElement[2];
        VisualElement finger;

        protected override void Begin()
        {
            Par = 30;
            nextOver = 4 + Random.Range(0, 3);
            Say("p1");
            LayerImage("tickle_base");
            legs[0] = LayerImage("tickle_legL");
            legs[1] = LayerImage("tickle_legR");
            foreach (var l in legs) l.style.transformOrigin = new TransformOrigin(Length.Percent(50), 0);

            // Ayaklardaki halkalar (2. aşamada yanıp söner)
            for (int i = 0; i < 2; i++)
            {
                var c = SvgToStage(i == 0 ? 76 : 164, 322);
                var r = new VisualElement();
                r.AddToClassList("cgfoot");
                r.pickingMode = PickingMode.Ignore;
                r.style.left = c.x - 26 * K; r.style.top = c.y - 26 * K;
                r.style.width = 52 * K; r.style.height = 52 * K;
                r.style.opacity = 0;
                Stage.Add(r);
                footRings[i] = r;
            }

            var fp = SvgToStage(75, 6);
            MakeFace(fp.x, fp.y, 90 * K, "fussy");

            finger = new VisualElement();
            finger.AddToClassList("cgfinger");
            finger.pickingMode = PickingMode.Ignore;
            finger.style.opacity = 0;
            Stage.Add(finger);
        }

        // Bebek kıkırdar: en çok 0.9 sn'de bir, önceki bitmeden yenisi çalmaz (JS: laugh)
        AudioSource coo;
        float lastLaugh = -10;

        void Laugh()
        {
            if (T - lastLaugh < 0.9f) return;
            lastLaugh = T;
            if (coo != null && coo.isPlaying) return;
            coo = SoundManager.Play("coo" + UnityEngine.Random.Range(1, 6), 0.75f);
        }

        protected override void OnClose()
        {
            SoundManager.Stop(coo);
            coo = null;
        }

        void SetOver()
        {
            over = true;
            face.Mood("fussy");
            Pop(new Vector2(W / 2, H * 0.3f), Txt("pOver"), false);
            Say("pWait");
            overEnd = T + 1.5f;
        }

        void DoTickle(Vector2 p)
        {
            if (over)
            {
                Miss(new Vector2(p.x, p.y - 20), "pTooMuch");
                over = false;
                overEnd = -1;
                calmAt = T + 0.9f;
                nextOver = tk + 5;
                return;
            }
            tk++;
            face.SetBase("happy");
            Laugh();
            Burst(p, 3);
            if (tk % 3 == 0) Pop(new Vector2(p.x, p.y - 24), Txt("pGig"), true);
            Prog(Mathf.Min(0.65f, tk / 12f * 0.65f));
            if (tk >= 12)
            {
                phase = 2;
                Say("p2");
                Good(p);
                return;
            }
            if (tk >= nextOver) Later(0.25f, () => { if (phase == 1 && !over) SetOver(); });
        }

        void MoveFinger(Vector2 p)
        {
            finger.style.left = p.x - 10;
            finger.style.top = p.y - 10;
        }

        protected override void OnDown(Vector2 p)
        {
            MoveFinger(p);
            finger.style.opacity = 1;
            lastX = null; dir = 0; acc = 0;
            if (phase != 2) return;
            var q = StageToSvg(p);
            for (int i = 0; i < 2; i++)
            {
                float fx = i == 1 ? 164 : 76;
                if (Dist(q, new Vector2(fx, 322)) < 26)
                {
                    toes++;
                    Laugh();
                    legKickAt[i] = T;
                    Burst(p, 5);
                    Prog(0.65f + toes / 4f * 0.35f);
                    if (toes >= 4)
                    {
                        phase = 3;
                        face.SetBase("happy");
                        Win();
                    }
                    return;
                }
            }
        }

        protected override void OnMove(Vector2 p)
        {
            MoveFinger(p);
            if (phase != 1 || !Down) return;
            var q = StageToSvg(p);
            // Göbek: (120, 190) merkezli, 46 x 22 yarıçaplı elips
            bool inBelly = Mathf.Pow((q.x - 120) / 46f, 2) + Mathf.Pow((q.y - 190) / 22f, 2) <= 1;
            if (!inBelly) { lastX = null; return; }
            if (lastX != null)
            {
                float dx = q.x - lastX.Value;
                if (Mathf.Abs(dx) > 1)
                {
                    int d = dx > 0 ? 1 : -1;
                    if (d != dir)
                    {
                        if (acc > 8 && dir != 0) DoTickle(p);
                        dir = d;
                        acc = 0;
                    }
                    acc += Mathf.Abs(dx);
                }
            }
            lastX = q.x;
        }

        protected override void OnUp(Vector2 p)
        {
            finger.style.opacity = 0;
            lastX = null;
        }

        protected override void Tick(float dt)
        {
            if (over && overEnd > 0 && T >= overEnd)
            {
                over = false;
                overEnd = -1;
                face.SetBase("happy");
                Say("p1b");
                nextOver = tk + 4 + Random.Range(0, 3);
            }
            if (calmAt > 0 && T >= calmAt)
            {
                calmAt = -1;
                face.SetBase("happy");
                Say("p1b");
            }

            // Ayak halkaları 2. aşamada yanıp söner
            float pulse = phase == 2 ? 0.55f + 0.45f * Mathf.Sin(T * 5f) : 0;
            foreach (var r in footRings) r.style.opacity = pulse;

            // Dokunulan bacak tekme atar (JS: cgkick 0.45 sn)
            for (int i = 0; i < 2; i++)
            {
                float e = T - legKickAt[i];
                if (e < 0.45f)
                {
                    float a = Mathf.Sin(e / 0.45f * Mathf.PI);
                    legs[i].style.rotate = new Rotate((i == 0 ? -12 : 12) * a);
                    legs[i].style.translate = new Translate(0, -6 * a);
                }
                else
                {
                    legs[i].style.rotate = new Rotate(0);
                    legs[i].style.translate = new Translate(0, 0);
                }
            }
        }
    }
}
