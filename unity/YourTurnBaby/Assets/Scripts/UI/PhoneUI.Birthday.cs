// ============================================================================
// PhoneUI.Birthday.cs  -  Doğum günü penceresi (JS: bdHTML)
// ----------------------------------------------------------------------------
// Bebek yaş alınca GameRules.BirthdayReached olayı gelir ve tam ekran bir
// kutlama açılır: mor arka plan, düşen konfetiler, yükselen balonlar,
// eski halinden yeni haline dönüşen portre, mumlu pasta, "Mutlu yıllar" yazısı,
// hediyelerin sonucu ve yeni ilgi alanı. "Devam" ile kapanır.
//
// Görseller Resources/UI/Images/bd_*.png (web oyunundan alındı):
//   bd_bg.png         arka plan
//   bd_por_0..3.png   evre portreleri (0 bebek, 1 emekleme, 2 konuşma, 3 okul)
//   bd_cake_1..6.png  1-6 mumlu pasta
//   bd_bal_0..3.png   balonlar
// Tasarımcı çizimleri gelince aynı isimlerle değiştirmek yeterli.
// ============================================================================
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using YourTurnBaby.Core;

namespace YourTurnBaby.UI
{
    public partial class PhoneUI
    {
        BirthdayResult bdRes;          // açık olan kutlama (null = kapalı)
        VisualElement bdBox, bdOld, bdNew;
        float bdTime;                  // pencere açılalı kaç saniye oldu
        readonly List<VisualElement> bdConfetti = new List<VisualElement>();
        readonly List<VisualElement> bdBalloons = new List<VisualElement>();

        static readonly string[] ConfettiColors = { "#ff7fa6", "#ffd25e", "#8fb8e8", "#6bd6a8", "#ff6b5f" };
        static readonly float[] BalloonX = { 12, 30, 70, 86 };

        // GameRules.BirthdayReached olayı buraya gelir
        void OnBirthday(BirthdayResult res)
        {
            bdRes = res;
            BuildBirthday();
        }

        void BuildBirthday()
        {
            if (bdBox != null) bdBox.RemoveFromHierarchy();
            bdConfetti.Clear();
            bdBalloons.Clear();
            bdTime = 0;
            var res = bdRes;

            bdBox = E("bdx");
            bdBox.style.backgroundImage = new StyleBackground(Img("bd_bg"));

            // Konfeti: 34 küçük renkli parça yukarıdan düşer
            for (int i = 0; i < 34; i++)
            {
                var c = E("bd-cf");
                c.style.left = Length.Percent((i * 29) % 100);
                c.style.backgroundColor = Hex(ConfettiColors[i % 5]);
                bdBox.Add(c);
                bdConfetti.Add(c);
            }
            // Balonlar: 4 balon aşağıdan yükselir
            for (int i = 0; i < 4; i++)
            {
                var b = E("bd-bal");
                b.style.left = Length.Percent(BalloonX[i]);
                b.style.backgroundImage = new StyleBackground(Img("bd_bal_" + i));
                bdBox.Add(b);
                bdBalloons.Add(b);
            }

            var mid = E("bd-mid");

            // Portre: eski hali kaybolur, yeni hali belirir
            var por = E("bd-por");
            bdOld = E("bd-por-img");
            bdOld.style.backgroundImage = new StyleBackground(Img("bd_por_" + Mathf.Clamp(res.fromStage, 0, 3)));
            bdNew = E("bd-por-img");
            bdNew.style.backgroundImage = new StyleBackground(Img("bd_por_" + Mathf.Clamp(res.toStage, 0, 3)));
            bdNew.style.opacity = 0;
            por.Add(bdOld); por.Add(bdNew);
            mid.Add(por);

            // Pasta (en fazla 6 mum)
            var cake = E("bd-cake");
            cake.style.backgroundImage = new StyleBackground(Img("bd_cake_" + Mathf.Clamp(res.age, 1, 6)));
            mid.Add(cake);

            mid.Add(L(Loc.T("bdT", ("baby", Baby)), "bd-title"));
            mid.Add(L(Loc.T("bdS", ("n", res.age)), "bd-sub"));

            // Hediyelerin sonucu (Ayarlar'daki "Okula geç" denemesinde yok)
            if (!res.demo)
            {
                var list = E("bd-gifts");
                foreach (var pid in R.Parents())
                {
                    string g = pid == ParentId.A ? res.giftA : res.giftB;
                    bool ok = pid == ParentId.A ? res.lovedA : res.lovedB;
                    string line = NameOf(pid) + ": " + (string.IsNullOrEmpty(g)
                        ? Loc.Get("gForgot")
                        : Loc.Get("g_" + g) + " · " + Loc.Get(ok ? "gLoved" : "gMeh"));
                    list.Add(L(line, "bd-gift"));
                }
                if (!string.IsNullOrEmpty(res.newLike))
                    list.Add(L(Loc.T("newLike", ("x", Loc.Get("in_" + res.newLike))), "bd-like"));
                mid.Add(list);
            }
            bdBox.Add(mid);

            bdBox.Add(B(Loc.Get("cont"), CloseBirthday, "bd-go"));
            bdBox.style.opacity = 0;
            root.Add(bdBox); // her şeyin üstünde dursun
        }

        void CloseBirthday()
        {
            bdRes = null;
            if (bdBox != null) bdBox.RemoveFromHierarchy();
            bdBox = null;
            refreshTimer = 0;
        }

        // Her karede animasyonları ilerletir (Update'ten çağrılır)
        void TickBirthday(float dt)
        {
            if (bdBox == null) return;
            bdTime += dt;
            float t = bdTime;

            bdBox.style.opacity = Mathf.Clamp01(t / 0.5f); // 0.5 sn'de belirir

            // Konfeti: (JS) gecikme (i%11)*0.27 sn, süre 2.6+(i%5)*0.4 sn, 900px düşüp 600° döner
            for (int i = 0; i < bdConfetti.Count; i++)
            {
                float delay = (i % 11) * 0.27f, dur = 2.6f + (i % 5) * 0.4f;
                float p = t < delay ? 0 : ((t - delay) % dur) / dur;
                var c = bdConfetti[i];
                c.style.translate = new Translate(0, 900 * p, 0);
                c.style.rotate = new Rotate(600 * p);
            }

            // Balonlar: gecikme i*0.9 sn, 6 sn'de 1000px yükselir (yavaş başlar, hızlanır)
            for (int i = 0; i < bdBalloons.Count; i++)
            {
                float delay = i * 0.9f;
                float p = t < delay ? 0 : ((t - delay) % 6f) / 6f;
                bdBalloons[i].style.translate = new Translate(0, -1000 * p * p, 0);
            }

            // Portre dönüşümü 2.4 sn (JS: @keyframes out / in)
            float k = Mathf.Clamp01(t / 2.4f);
            // eski: %40'a kadar durur, %70'te kaybolmuş ve 1.15 büyümüş olur
            float o = Ease(Mathf.InverseLerp(0.4f, 0.7f, k));
            bdOld.style.opacity = 1 - o;
            bdOld.style.scale = new Scale(Vector2.one * Mathf.Lerp(1f, 1.15f, o));
            // yeni: %45'ten sonra 0.7'den 1.06'ya büyüyerek belirir, sonra 1'e oturur
            float a = Ease(Mathf.InverseLerp(0.45f, 0.8f, k));
            float b = Ease(Mathf.InverseLerp(0.8f, 1f, k));
            bdNew.style.opacity = a;
            float s = k < 0.8f ? Mathf.Lerp(0.7f, 1.06f, a) : Mathf.Lerp(1.06f, 1f, b);
            bdNew.style.scale = new Scale(Vector2.one * s);
        }

        // Yumuşak başla, yumuşak bitir
        static float Ease(float x) => x * x * (3 - 2 * x);
    }
}
