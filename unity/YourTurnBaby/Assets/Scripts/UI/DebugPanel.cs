// ============================================================================
// DebugPanel.cs  -  Geçici test ekranı (çizim gelene kadar)
// ----------------------------------------------------------------------------
// Bu ekran oyunun GERÇEK arayüzü değil. Amacı, tasarımcının çizimleri
// gelmeden önce oyunun beyninin doğru çalıştığını görmek.
// Gerçek arayüzü Adım 5'te Canvas ve butonlarla kuracağız.
//
// OnGUI: Unity'nin en eski ve en basit arayüz yöntemi. Kodla buton çizer.
// Gerçek oyunlarda kullanılmaz ama test ekranı için çok pratik.
//
// Web oyunundaki karşılığı: kabaca appHTML() + render(), iki telefon yan yana.
// ============================================================================
using UnityEngine;
using YourTurnBaby.Core;

namespace YourTurnBaby.UI
{
    public class DebugPanel : MonoBehaviour
    {
        [Tooltip("Yazı büyüklüğü. Ekran küçükse azalt.")]
        [SerializeField] int fontSize = 22;

        GUIStyle label, title, button;
        Vector2 scroll; // ekran sığmazsa kaydırma

        void OnGUI()
        {
            var clock = GameClock.Instance;
            if (clock == null) return;
            var rules = clock.Rules;
            var s = rules.S;
            SetupStyles();

            GUILayout.BeginArea(new Rect(10, 10, Screen.width - 20, Screen.height - 20));
            scroll = GUILayout.BeginScrollView(scroll);

            // ---- Üst bilgi: saat, hız, bebek ----
            GUILayout.Label($"Gün {rules.Today + 1}  {TimeUtil.Format(s.minute)}  {(rules.Night ? "(gece)" : "")}", title);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Yavaş", button)) clock.SetSpeed(0);
            if (GUILayout.Button("1x", button)) clock.SetSpeed(1);
            if (GUILayout.Button("10x", button)) clock.SetSpeed(2);
            if (GUILayout.Button("Yeni oyun", button)) clock.NewGame();
            GUILayout.EndHorizontal();

            GUILayout.Label($"{s.babyName}: {s.age} yaş, evre {s.stage}{(s.sick ? ", HASTA" : "")}" +
                            $"{(s.napUntil > s.minute ? ", uyuyor" : "")}", label);
            GUILayout.Label($"Mutluluk {s.happy:0}   Tokluk {s.hunger:0}   Uyku {s.sleep:0}   Temizlik {s.hygiene:0}   Yüz: {rules.Mood()}", label);
            GUILayout.Label("Sevdikleri: " + string.Join(", ", s.likes.ConvertAll(x => Loc.Get("in_" + x))), label);
            if (s.wordBubbleUntil > s.minute && s.lastWord >= 0)
                GUILayout.Label($"\"{GameConstants.Words[s.lastWord]}!\"", title);

            // ---- Görevler ----
            GUILayout.Space(10);
            GUILayout.Label("Görevler", title);
            foreach (var k in GameConstants.Tasks)
            {
                var st = s.Task(k.id);
                if (s.stage < k.fromStage) continue;
                string durum = st.isOpen
                    ? $"AÇIK {st.openFor:0} dk"
                    : $"sonraki {TimeUtil.Format(st.nextAt)}";
                GUILayout.Label($"{Loc.Get("t_" + k.id)}  sıra: {s.Parent(st.owner).name}  {durum}", label);
            }

            // ---- İki ebeveyn yan yana ----
            GUILayout.Space(10);
            GUILayout.BeginHorizontal();
            foreach (var pid in rules.Parents())
                ParentColumn(rules, pid);
            GUILayout.EndHorizontal();

            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        void ParentColumn(GameRules rules, ParentId pid)
        {
            var s = rules.S;
            var p = s.Parent(pid);
            GUILayout.BeginVertical(GUI.skin.box, GUILayout.Width((Screen.width - 40) / 2f));

            GUILayout.Label($"{p.name}  ({p.pts} puan)", title);
            GUILayout.Label($"Enerji {p.rest:0}{(p.napUntil > 0 ? "  uyuyor" : "")}{(rules.AtWork(pid) ? "  işte" : "")}", label);

            // Her görev için bir buton; yapılamıyorsa gri (GUI.enabled = false)
            foreach (var k in GameConstants.Tasks)
            {
                if (s.stage < k.fromStage) continue;
                GUI.enabled = rules.CanDoTask(pid, k.id);
                if (GUILayout.Button(Loc.Get("t_" + k.id), button)) rules.DoTask(pid, k.id);
            }
            GUI.enabled = rules.CanFeedExtra(pid);
            if (GUILayout.Button("Erken besle", button)) rules.FeedExtra(pid);
            GUI.enabled = rules.CanSleepExtra(pid);
            if (GUILayout.Button("Erken uyut", button)) rules.SleepExtra(pid);
            GUI.enabled = rules.CanBathe(pid);
            if (GUILayout.Button("Banyo", button)) rules.DoBath(pid);
            GUI.enabled = rules.CanTakeMeTime(pid);
            if (GUILayout.Button("Kendime 1 saat", button)) rules.MeTimeStart(pid);

            // ---- Bölüm 2 ----
            GUI.enabled = rules.CanTakeToDoctor(pid);
            if (s.sick && GUILayout.Button("Doktora götür", button)) rules.TakeToDoctor(pid);
            GUI.enabled = rules.CanLullaby(pid);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Ninni", button)) rules.Lullaby(pid, false);
            if (GUILayout.Button("Masal", button)) rules.Lullaby(pid, true);
            GUILayout.EndHorizontal();

            // Hatırlat: partnerin açık görevleri için
            foreach (var t in s.tasks)
            {
                if (!rules.CanRemind(pid, t.id)) continue;
                GUI.enabled = true;
                if (GUILayout.Button("Hatırlat: " + Loc.Get("t_" + t.id), button)) rules.RemindPartner(pid, t.id);
            }

            // Doğum günü hediyesi
            if (s.gift.active)
            {
                string mine = s.gift.Of(pid);
                GUI.enabled = true;
                GUILayout.Label(mine == "" ? $"Hediye al ({s.gift.forAge}. yaş):" : "Hediye: " + Loc.Get("g_" + mine), label);
                if (mine == "")
                    foreach (var g in s.gift.options)
                    {
                        GUI.enabled = rules.CanBuyGift(pid, g);
                        if (GUILayout.Button($"{Loc.Get("g_" + g)} ({GameConstants.FindGift(g).cost} puan)", button)) rules.BuyGift(pid, g);
                    }
            }

            // İş saatleri
            GUI.enabled = rules.CanSetWork(pid);
            GUILayout.BeginHorizontal();
            GUILayout.Label("Bugün iş:", label);
            foreach (int h in new[] { 0, 4, 8 })
                if (GUILayout.Button(h + " saat", button)) rules.SetWorkHours(pid, h);
            GUILayout.EndHorizontal();
            GUI.enabled = rules.CanHireSitter();
            if (GUILayout.Button("Bakıcı tut", button)) rules.HireSitter(pid);

            // Mesaj
            if (!s.solo)
            {
                GUI.enabled = true;
                int unread = rules.UnreadCount(pid);
                GUILayout.BeginHorizontal();
                if (GUILayout.Button(GameConstants.QuickMessages[0], button)) rules.SendQuickMessage(pid, 0);
                if (GUILayout.Button(GameConstants.QuickMessages[2], button)) rules.SendQuickMessage(pid, 2);
                if (GUILayout.Button($"Okundu ({unread})", button)) rules.MarkRead(pid);
                GUILayout.EndHorizontal();
            }
            GUI.enabled = true;

            // Son 4 bildirim
            GUILayout.Space(6);
            for (int i = 0; i < Mathf.Min(4, p.inbox.Count); i++)
                GUILayout.Label($"{TimeUtil.Format(p.inbox[i].at)}  {Loc.Format(p.inbox[i], s)}", label);

            GUILayout.EndVertical();
        }

        void SetupStyles()
        {
            if (label != null && label.fontSize == fontSize) return;
            label = new GUIStyle(GUI.skin.label) { fontSize = fontSize, wordWrap = true };
            title = new GUIStyle(label) { fontStyle = FontStyle.Bold, fontSize = fontSize + 4 };
            button = new GUIStyle(GUI.skin.button) { fontSize = fontSize };
        }
    }
}
