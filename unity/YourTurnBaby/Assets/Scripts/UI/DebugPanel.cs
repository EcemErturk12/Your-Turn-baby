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

        void OnGUI()
        {
            var clock = GameClock.Instance;
            if (clock == null) return;
            var rules = clock.Rules;
            var s = rules.S;
            SetupStyles();

            GUILayout.BeginArea(new Rect(10, 10, Screen.width - 20, Screen.height - 20));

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
            GUILayout.Label($"Mutluluk {s.happy:0}   Tokluk {s.hunger:0}   Uyku {s.sleep:0}   Temizlik {s.hygiene:0}", label);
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
