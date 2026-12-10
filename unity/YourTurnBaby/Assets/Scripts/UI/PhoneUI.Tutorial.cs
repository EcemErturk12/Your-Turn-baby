// ============================================================================
// PhoneUI.Tutorial.cs  -  İlk açılış rehberi (JS: tutSteps, tutOpen, tutDraw, tutEnd)
// ----------------------------------------------------------------------------
// Oyun ilk kez kurulunca ekranı parça parça tanıtır: kamera, mutluluk,
// tokluk/uyku/hijyen, dinlenme, görevler, dondur, mağaza, arkadaşlar, mesajlar.
// Her adımda o parça sarı çerçeveyle parlar, etrafı kararır, beyaz kartta
// açıklama yazar. "Geç" ile kapanır; bir kez görüldükten sonra bir daha
// kendiliğinden açılmaz (PlayerPrefs "ytb-tut"). Ayarlar'daki "Rehber"
// butonuyla tekrar açılabilir.
// ============================================================================
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using YourTurnBaby.Core;

namespace YourTurnBaby.UI
{
    public partial class PhoneUI
    {
        VisualElement tutBox;          // rehber açıksa ekranın üstündeki katman
        int tutIndex;
        float tutOpenAt = -1;          // ilk kurulumdan 0.4 sn sonra açılsın
        bool setupWasStarted;
        float tutT;                    // parlama ve ok animasyonu için zaman

        VisualElement tutHl, tutArr;   // sarı çerçeve ve "Burası" oku
        readonly VisualElement[] tutDim = new VisualElement[4];

        // Rehberin adımları: (numara, gösterilecek parça). null = ortada kart.
        List<(int n, VisualElement el)> TutSteps()
        {
            var all = new List<(int, VisualElement)>
            {
                (1, null),
                (2, cam),
                (3, tHappy?.root),
                (4, tHunger?.root),
                (5, tRest?.root),
                (6, tasksList),
                (7, freezeBtn),
                (8, tabButtons.TryGetValue("shop", out var b8) ? b8 : null),
                (9, tabButtons.TryGetValue("fr", out var b9) ? b9 : null),
                (10, tabButtons.TryGetValue("msg", out var b10) ? b10 : null),
                (11, null),
            };
            // Ekranda görünmeyen parçaların adımı atlanır (ör. okul döneminde bebek kamerası)
            return all.FindAll(s => s.Item2 == null || Visible(s.Item2));
        }

        static bool Visible(VisualElement e)
        {
            if (e == null || e.panel == null) return false;
            for (var x = e; x != null; x = x.parent)
            {
                if (x.ClassListContains("hidden")) return false;
                if (x.resolvedStyle.display == DisplayStyle.None) return false;
            }
            return true;
        }

        public void OpenTutorial()
        {
            if (setup != null) return;
            ShowTab("care");
            cfgOpen = false;
            cfgBar.style.display = DisplayStyle.None;
            tutIndex = 0;
            if (tutBox == null)
            {
                tutBox = E("tut");
                root.Add(tutBox);
            }
            DrawTutorial();
        }

        void EndTutorial()
        {
            if (tutBox != null) tutBox.RemoveFromHierarchy();
            tutBox = null;
            PlayerPrefs.SetInt("ytb-tut", 1);
            PlayerPrefs.Save();
            careView.scrollOffset = Vector2.zero;
        }

        void DrawTutorial()
        {
            tutBox.Clear();
            var steps = TutSteps();
            tutIndex = Mathf.Clamp(tutIndex, 0, steps.Count - 1);
            var (n, el) = steps[tutIndex];
            bool last = tutIndex == steps.Count - 1;

            // Parça kaydırılan alandaysa görünür yere kaydır (üstten %30)
            if (el != null && careView.contentContainer.Contains(el))
            {
                float y = el.worldBound.y - careView.contentContainer.worldBound.y;
                careView.scrollOffset = new Vector2(0, Mathf.Max(0, y - careView.layout.height * 0.3f));
            }

            tutHl = null; tutArr = null;
            var card = E("tutc");

            // Üstte "3/11" ve noktalar
            var dots = E("tutn");
            dots.Add(L((tutIndex + 1) + "/" + steps.Count, "tutn-num"));
            for (int i = 0; i < steps.Count; i++)
            {
                var d = E("tutn-dot");
                if (i == tutIndex) { d.AddToClassList("on"); d.style.backgroundColor = Accent; }
                else if (i < tutIndex) d.AddToClassList("was");
                dots.Add(d);
            }
            card.Add(dots);
            card.Add(L(Loc.T("cg_h" + n, ("baby", Baby)), "tutc-title"));
            card.Add(L(Loc.T("cg_u" + n, ("baby", Baby)), "tutc-text"));

            var row = E("tutb");
            if (tutIndex > 0) row.Add(B("‹", () => { tutIndex--; DrawTutorial(); }, "tutb-btn", "tutp"));
            if (!last) row.Add(B(Loc.Get("cg_tutSkip"), EndTutorial, "tutb-btn", "tuts"));
            var next = B(Loc.Get(last ? "cg_tutDone" : "cg_tutNext"), () =>
            {
                if (last) { EndTutorial(); return; }
                tutIndex++;
                DrawTutorial();
            }, "tutb-btn", "tutx");
            next.style.backgroundColor = Accent;
            row.Add(next);
            card.Add(row);

            if (el == null)
            {
                // Ortada kart, arka plan kararır
                tutBox.AddToClassList("dim");
                card.AddToClassList("mid");
                tutBox.Add(card);
                return;
            }
            tutBox.RemoveFromClassList("dim");

            // Karartma: çerçevenin etrafında 4 dikdörtgen (USS'te gölge yok)
            for (int i = 0; i < 4; i++)
            {
                tutDim[i] = E("tut-dim");
                tutBox.Add(tutDim[i]);
            }
            tutHl = E("tuthl");
            tutBox.Add(tutHl);
            tutArr = E("tutarr");
            tutArr.Add(L(Loc.Get("cg_tap"), "tutarr-tag"));
            tutBox.Add(tutArr);
            tutBox.Add(card);
            // Yerleşim bir sonraki karede (yeni kaydırma yeri hesaplanınca) yapılır
            tutBox.schedule.Execute(() => PlaceTutorial(el, card)).StartingIn(30);
            PlaceTutorial(el, card);
        }

        void PlaceTutorial(VisualElement el, VisualElement card)
        {
            if (tutBox == null || tutHl == null) return;
            Rect pr = tutBox.worldBound, r = el.worldBound;
            if (float.IsNaN(pr.width) || pr.width <= 0) return;
            float x = r.x - pr.x - 6, y = r.y - pr.y - 6, w = r.width + 12, h = r.height + 12;
            float W = pr.width, H = pr.height;
            bool below = y + h / 2 < H * 0.5f;

            tutHl.style.left = x; tutHl.style.top = y; tutHl.style.width = w; tutHl.style.height = h;
            // üst, alt, sol, sağ karartma
            SetRect(tutDim[0], 0, 0, W, Mathf.Max(0, y));
            SetRect(tutDim[1], 0, y + h, W, Mathf.Max(0, H - y - h));
            SetRect(tutDim[2], 0, y, Mathf.Max(0, x), h);
            SetRect(tutDim[3], x + w, y, Mathf.Max(0, W - x - w), h);

            float ax = Mathf.Min(W - 70, Mathf.Max(10, x + w / 2 - 30));
            tutArr.style.left = ax;
            tutArr.style.top = below ? y + h + 6 : y - 34;
            tutArr.userData = below;

            card.RemoveFromClassList("up"); card.RemoveFromClassList("down");
            card.AddToClassList(below ? "down" : "up");
        }

        static void SetRect(VisualElement e, float x, float y, float w, float h)
        {
            e.style.left = x; e.style.top = y; e.style.width = w; e.style.height = h;
        }

        // Her karede: ilk açılıştaki gecikme, parlama ve ok zıplaması
        void TickTutorial(float dt)
        {
            if (tutOpenAt > 0 && Time.unscaledTime >= tutOpenAt)
            {
                tutOpenAt = -1;
                OpenTutorial();
            }
            if (tutBox == null || tutHl == null) return;
            tutT += dt;
            // Sarı çerçeve 1.2 sn'de bir kalınlaşıp incelir (JS: tutglow)
            float g = 0.5f - 0.5f * Mathf.Cos(tutT / 1.2f * Mathf.PI * 2);
            float bw = 3 + 3 * g;
            tutHl.style.borderTopWidth = bw; tutHl.style.borderBottomWidth = bw;
            tutHl.style.borderLeftWidth = bw; tutHl.style.borderRightWidth = bw;
            // Ok 0.8 sn'de gidip gelir (JS: tutb)
            float k = Mathf.PingPong(tutT / 0.8f, 1f);
            bool below = tutArr.userData is bool b && b;
            tutArr.style.translate = new Translate(0, below ? 8 * (1 - k) : -8 * k, 0);
        }

        // Kurulum kapanınca: oyun ilk kez başladıysa rehberi aç (JS: tutMaybe)
        void TutorialAfterSetup()
        {
            if (!setupWasStarted && S.started && PlayerPrefs.GetInt("ytb-tut", 0) == 0)
                tutOpenAt = Time.unscaledTime + 0.4f;
        }

        Color Accent => Hex(GameConstants.FindTheme(S.theme).accent);
    }
}
