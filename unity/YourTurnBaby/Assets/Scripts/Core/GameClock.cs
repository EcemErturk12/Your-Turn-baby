// ============================================================================
// GameClock.cs  -  Zamanı ilerleten ve oyunu ayakta tutan bileşen
// ----------------------------------------------------------------------------
// Web oyunundaki karşılığı: en alttaki setInterval(...) döngüsü.
//   Her 250 ms'de geçen süreyi hızla çarpıp step(1) çağırıyordu,
//   her 8 turda bir save() yapıyordu.
//
// Bu bir MonoBehaviour: yani sahnedeki bir GameObject'e eklenir.
// Unity her karede (saniyede ~60 kez) Update() metodunu çağırır.
// Time.deltaTime = son kareden beri geçen gerçek saniye.
//
// Hız 1x iken: 1 gerçek saniye = 1 oyun dakikası (web oyunuyla aynı).
// ============================================================================
using UnityEngine;

namespace YourTurnBaby.Core
{
    public class GameClock : MonoBehaviour
    {
        // Başka scriptler buradan oyuna ulaşır: GameClock.Instance.Rules
        public static GameClock Instance { get; private set; }

        public GameRules Rules { get; private set; }

        // [SerializeField] private alanı Inspector'da gösterir.
        // Yeni oyunun varsayılan isimleri. Asıl isimler artık oyundaki kurulum ekranında seçiliyor.
        [SerializeField] string babyName = "Minik";
        [SerializeField] string parentAName = "Sen";
        [SerializeField] string parentBName = "Partner";
        [SerializeField] bool soloMode = false;

        [Tooltip("Oyun durursa (örn. bir pencere açıkken) true yap")]
        public bool paused;

        // Kurulum ekranı açıkken zaman akmasın (kod tarafından açılıp kapanır, Inspector'da görünmez)
        [System.NonSerialized] public bool holdForUI;

        float acc;        // biriken oyun dakikası
        float saveTimer;  // kaydetmek için sayaç

        void Awake()
        {
            Instance = this;

            var loaded = SaveSystem.Load();
            var state = loaded ?? GameState.CreateNew(babyName, parentAName, parentBName, soloMode);
            // "??" şu demek: soldaki null ise sağdakini kullan
            state.Repair(); // eski kayıtta olmayan yeni alanları doldur
            Rules = new GameRules(state);

            // Bildirimleri Console'a da yaz, ne olduğunu görmek için
            Rules.Notified += (pid, e) => Debug.Log($"[{pid}] {Loc.Format(e, Rules.S)}");
        }

        void Update()
        {
            if (paused || holdForUI) return;

            var s = Rules.S;
            acc += Time.deltaTime * GameConstants.Speeds[s.speedIndex];

            // Tam dakikaları tek tek işle, kalan küsuratı da en sonda
            while (acc >= 1f) { Rules.Step(1f); acc -= 1f; }

            saveTimer += Time.deltaTime;
            if (saveTimer >= 2f) { saveTimer = 0; SaveSystem.Save(s); }
        }

        public void SetSpeed(int index)
        {
            Rules.S.speedIndex = Mathf.Clamp(index, 0, GameConstants.Speeds.Length - 1);
        }

        // Inspector'da bileşenin sağındaki ⋮ menüsünden de çalıştırılabilir
        [ContextMenu("Yeni oyun (Sıfırla)")]
        public void NewGame()
        {
            if (Rules == null) { SaveSystem.Delete(); Debug.Log("Kayıt silindi. Play'e basınca yeni oyun başlar."); return; }
            SaveSystem.Delete();
            var state = GameState.CreateNew(babyName, parentAName, parentBName, soloMode);
            Rules = new GameRules(state);
            Rules.Notified += (pid, e) => Debug.Log($"[{pid}] {Loc.Format(e, Rules.S)}");
        }

        // Uygulama arka plana atılınca ya da kapanınca kaydet
        void OnApplicationPause(bool pause) { if (pause) SaveSystem.Save(Rules.S); }
        void OnApplicationQuit() { SaveSystem.Save(Rules.S); }
    }
}
