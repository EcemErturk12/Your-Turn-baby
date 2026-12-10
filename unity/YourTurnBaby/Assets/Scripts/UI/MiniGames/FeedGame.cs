// ============================================================================
// FeedGame.cs  -  Mama zamanı (JS: cgFeed)
// ----------------------------------------------------------------------------
// 4 aşama:
// 1. Biberonu sağa sola salla (12 sallama), topaklar erisin
// 2. Sıcaklık iğnesi yeşil bölgedeyken dokun (yanlışsa "çok sıcak/soğuk" + hızlanır)
// 3. Biberonu bebeğin ağzına tut. Bebek kolunu kaldırınca çek (yoksa vurur),
//    başını çevirince ağzını takip et. Uzak kalırsan "Kaçırdın!"
// 4. Gazını çıkar: turuncu halka yeşil dairenin içine gelince dokun (3 kez)
// ============================================================================
using UnityEngine;
using UnityEngine.UIElements;

namespace YourTurnBaby.UI.MiniGames
{
    public class FeedGame : MiniGame
    {
        int phase = 1;

        // görseller
        VisualElement body, faceBox, bottle, bottleFullClip, bottleFullImg, powder, therm, needle, ring, ringOuter;
        Label sub, bubble;
        Rect bodyRest, bodyL, bodyR;

        // 1. aşama: sallama
        int shakes; float sx, lx, accum; int dir;
        // 2. aşama: sıcaklık
        float tp, tdir = 1, tspd = 0.55f;
        // 3. aşama: içirme
        float fill = 1, away, lostShown = -10, nextEv;
        bool near; int turn;
        string evType; float evStart; bool evHit;
        // 4. aşama: gaz
        int burps; float rr = 1;
        float lastMotion;

        const float BottleW = 91, BottleH = 225;

        protected override void Begin()
        {
            Par = 45;
            Say("f1");
            sub = Lbl(Txt("f1b"), "cgsub");
            sub.style.position = Position.Absolute;
            sub.style.top = 12; sub.style.left = 0; sub.style.width = W;
            Stage.Add(sub);

            bodyRest = Layer["feed_body"]; bodyL = Layer["feed_body_swatL"]; bodyR = Layer["feed_body_swatR"];
            body = LayerImage("feed_body");
            // Yüz: web'de 112 px, sahnede (126, 40)
            faceBox = new VisualElement();
            faceBox.pickingMode = PickingMode.Ignore;
            faceBox.style.position = Position.Absolute;
            faceBox.style.left = 126; faceBox.style.top = 40; faceBox.style.width = 112; faceBox.style.height = 112;
            Stage.Add(faceBox);
            var f = Image(null, 0, 0, 112, 112, faceBox);
            face = new Face(this, f, "cry");
            bubble = Lbl(Txt("bSay1"), "cgsb");
            bubble.style.position = Position.Absolute;
            bubble.style.left = 120; bubble.style.top = 212; bubble.style.width = 124;
            Stage.Add(bubble);

            // Termometre (2. aşamada görünür)
            therm = new VisualElement();
            therm.AddToClassList("cgtherm");
            therm.pickingMode = PickingMode.Ignore;
            string[] cols = { "#7fc8ff", "#a7e3ff", "#5fd38a", "#ffb36b", "#ff5f4a" };
            float[] widths = { 21, 21, 16, 21, 21 };
            for (int i = 0; i < cols.Length; i++)
            {
                var seg = new VisualElement();
                seg.pickingMode = PickingMode.Ignore;
                seg.style.width = Length.Percent(widths[i]);
                seg.style.backgroundColor = Hex(cols[i]);
                therm.Add(seg);
            }
            needle = new VisualElement();
            needle.AddToClassList("cgneedle");
            needle.pickingMode = PickingMode.Ignore;
            therm.Add(needle);
            Stage.Add(therm);
            therm.style.display = DisplayStyle.None;

            // Gaz halkası (4. aşamada görünür)
            ring = new VisualElement();
            ring.AddToClassList("cgring");
            ring.pickingMode = PickingMode.Ignore;
            var inner = new VisualElement();
            inner.AddToClassList("cgring-target");
            inner.pickingMode = PickingMode.Ignore;
            ringOuter = new VisualElement();
            ringOuter.AddToClassList("cgring-outer");
            ringOuter.pickingMode = PickingMode.Ignore;
            ring.Add(inner);
            ring.Add(ringOuter);
            Stage.Add(ring);
            ring.style.display = DisplayStyle.None;

            // Biberon: boş biberonun üstünde, süt seviyesine göre kırpılan dolu biberon
            bottle = new VisualElement();
            bottle.pickingMode = PickingMode.Ignore;
            bottle.style.position = Position.Absolute;
            bottle.style.width = BottleW; bottle.style.height = BottleH;
            Stage.Add(bottle);
            Image("feed_bottle_empty", 0.5f, 0, BottleW - 1, BottleH, bottle);
            bottleFullClip = new VisualElement();
            bottleFullClip.pickingMode = PickingMode.Ignore;
            bottleFullClip.style.position = Position.Absolute;
            bottleFullClip.style.left = 0; bottleFullClip.style.width = BottleW;
            bottleFullClip.style.overflow = Overflow.Hidden;
            bottle.Add(bottleFullClip);
            bottleFullImg = Image("feed_bottle_full", 0, 0, BottleW, BottleH, bottleFullClip);
            powder = Image("feed_bottle_powder", 0, 0, BottleW, BottleH, bottle);
            SetMilk(1);
            Place(W / 2, H * 0.62f, 0);
        }

        // Biberonun ortası (x, y) noktasında dursun (JS: place)
        void Place(float x, float y, float rot)
        {
            bottle.style.left = x - BottleW / 2 + 0.5f;
            bottle.style.top = y - BottleH / 2 + 2.5f;
            bottle.style.rotate = new Rotate(rot);
            bottle.style.translate = new Translate(0, 0);
        }

        // Süt seviyesi: resimde süt 80. ile 194. piksel arasında
        void SetMilk(float f)
        {
            float top = 80 + (1 - f) * 114;
            bottleFullClip.style.top = top;
            bottleFullClip.style.height = BottleH - top;
            bottleFullImg.style.top = -top;
        }

        void Shake()
        {
            if (phase != 1) return;
            shakes++;
            powder.style.opacity = Mathf.Max(0, 1 - shakes / 12f);
            Prog(shakes / 12f * 0.25f);
            if (shakes % 3 == 0) Burst(new Vector2(W / 2, H * 0.55f), 4);
            if (shakes >= 12)
            {
                phase = 2;
                Say("f2");
                sub.text = "";
                therm.style.display = DisplayStyle.Flex;
                Place(W / 2, H * 0.68f, 0);
            }
        }

        void TempTap()
        {
            var p = new Vector2(W * 0.5f, H * 0.42f);
            if (tp >= 0.42f && tp <= 0.58f)
            {
                Good(p, "fGood");
                phase = 3;
                therm.style.display = DisplayStyle.None;
                Say("f3");
                Prog(0.4f);
                face.Mood("fussy");
                nextEv = T + 1.5f;
            }
            else
            {
                Miss(p, tp > 0.58f ? "fHot" : "fCold");
                tspd = Mathf.Min(1.2f, tspd + 0.1f);
            }
        }

        void BurpTap()
        {
            var p = new Vector2(W / 2, H * 0.5f);
            if (rr < 0.32f && rr > 0.12f)
            {
                burps++;
                Good(p, "fTap");
                Prog(0.85f + burps * 0.05f);
                if (burps >= 3)
                {
                    Pop(new Vector2(p.x, p.y - 60), Txt("fBurp"), true);
                    face.Mood("happy");
                    Later(0.7f, Win);
                }
            }
            else Miss(p, null);
            rr = 1;
        }

        protected override void OnDown(Vector2 p)
        {
            sx = lx = p.x;
            accum = 0;
            if (phase == 2) TempTap();
            else if (phase == 4) BurpTap();
        }

        protected override void OnMove(Vector2 p)
        {
            if (!Down) return;
            if (phase == 1)
            {
                float dx = p.x - lx;
                lx = p.x;
                int sg = dx > 0 ? 1 : dx < 0 ? -1 : 0;
                if (sg != 0 && sg != dir)
                {
                    if (Mathf.Abs(accum) > 18) Shake();
                    dir = sg;
                    accum = 0;
                }
                accum += dx;
                if (phase == 1)
                {
                    float off = Mathf.Clamp(p.x - sx, -70, 70);
                    bottle.style.translate = new Translate(off, 0);
                    bottle.style.rotate = new Rotate(off / 2.5f);
                }
            }
            else if (phase == 3)
            {
                Place(p.x, p.y, -28);
                // Bebeğin ağzı (başını çevirince kayar). Biberonun ucu parmaktan (-19, -88) uzakta.
                float mx = 182 + turn, my = 132;
                near = Dist(new Vector2(p.x - 19, p.y - 88), new Vector2(mx, my)) < 46;
            }
        }

        protected override void OnUp(Vector2 p)
        {
            if (phase == 1) { bottle.style.translate = new Translate(0, 0); bottle.style.rotate = new Rotate(0); }
            near = false;
        }

        void SetBody(string name, Rect r)
        {
            body.style.backgroundImage = new StyleBackground(Img(name));
            body.style.left = r.x; body.style.top = r.y; body.style.width = r.width; body.style.height = r.height;
        }

        protected override void Tick(float dt)
        {
            // Telefonu sallamak da sayılır (JS: devicemotion, 17 m/s² üstü)
            if (phase == 1 && Input.acceleration.magnitude * 9.81f > 17f && T - lastMotion > 0.2f)
            {
                lastMotion = T;
                Shake();
            }

            if (phase == 2)
            {
                tp += tdir * tspd * dt;
                if (tp > 1) { tp = 1; tdir = -1; }
                if (tp < 0) { tp = 0; tdir = 1; }
                needle.style.left = Length.Percent(tp * 100);
            }

            if (phase == 3)
            {
                // Rastgele olay: kol kaldırma (vurma) ya da baş çevirme
                if (evType == null && T > nextEv)
                {
                    string[] types = { "swatL", "swatR", "turnL", "turnR" };
                    evType = types[Random.Range(0, 4)];
                    evStart = T;
                    evHit = false;
                    if (evType[0] == 's')
                    {
                        if (evType == "swatL") SetBody("feed_body_swatL", bodyL); else SetBody("feed_body_swatR", bodyR);
                        face.Mood("fussy");
                    }
                    else
                    {
                        turn = evType == "turnL" ? -30 : 30;
                        faceBox.style.rotate = new Rotate(turn * 0.6f);
                    }
                }
                if (evType != null)
                {
                    float e = T - evStart;
                    if (evType[0] == 's' && !evHit && e > 0.38f)
                    {
                        evHit = true;
                        if (near && Down)
                        {
                            Miss(new Vector2(bottle.resolvedStyle.left + 45, bottle.resolvedStyle.top + 30), "fSwat");
                            near = false;
                            Down = false; // biberon elden kaydı
                            bool left = evType == "swatL";
                            Place(W / 2 + (left ? 90 : -90), H * 0.72f, left ? 40 : -40);
                        }
                    }
                    if (e > (evType[0] == 's' ? 0.8f : 1.5f))
                    {
                        SetBody("feed_body", bodyRest);
                        turn = 0;
                        faceBox.style.rotate = new Rotate(0);
                        evType = null;
                        nextEv = T + 0.9f + Random.value * 1.4f;
                    }
                }

                if (near && Down)
                {
                    fill = Mathf.Max(0, fill - dt / 4.2f);
                    SetMilk(fill);
                    Prog(0.4f + (1 - fill) * 0.45f);
                    if (face.baseMood != "happy") { face.SetBase("happy"); bubble.text = Txt("bSay2"); }
                    away = 0;
                    if (fill <= 0)
                    {
                        phase = 4;
                        evType = null;
                        turn = 0;
                        faceBox.style.rotate = new Rotate(0);
                        SetBody("feed_body", bodyRest);
                        bottle.style.display = DisplayStyle.None;
                        ring.style.display = DisplayStyle.Flex;
                        Say("f4");
                        face.SetBase("fussy");
                    }
                }
                else if (fill < 1)
                {
                    away += dt;
                    if (face.baseMood != "fussy") face.SetBase("fussy");
                    if (away > 1.3f && T - lostShown > 2.5f)
                    {
                        lostShown = T;
                        Miss(new Vector2(W / 2, 46), "fLost");
                    }
                }
            }

            if (phase == 4)
            {
                rr -= dt / 1.1f;
                if (rr < 0) rr = 1;
                float sc = 0.25f + rr * 1.1f;
                ringOuter.style.scale = new Scale(new Vector3(sc, sc, 1));
                ringOuter.style.opacity = rr < 0.32f && rr > 0.12f ? 1f : 0.55f;
            }
        }

        static Color Hex(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }
    }
}
