// ============================================================================
// PhoneUI.Speak.cs  -  "Konuşma öğret" paneli (JS: speakBox, hear, startMic)
// ----------------------------------------------------------------------------
// Konuşma görevinde "Konuş" butonuna basınca görev listesinin üstünde bir
// kart açılır: öğretilecek kelime büyük yazıyla görünür. Mikrofon butonuna
// basıp kelimeyi söylersin; doğru duyulursa görev tamamlanır. Mikrofon
// yoksa ya da çalışmazsa kelimeyi yazıp "Tamam"a basabilirsin.
// ============================================================================
using UnityEngine;
using UnityEngine.UIElements;
using YourTurnBaby.Core;

namespace YourTurnBaby.UI
{
    public partial class PhoneUI
    {
        int speakFor = -1;             // panel kimin için açık (-1 = kapalı)  (JS: S.speak.pid)
        string heardText = "";         // en son duyulan yazı
        bool heardWrong, heardNoMic;   // "Olmadı" / "Mikrofon kullanılamıyor"
        bool speechHooked;

        VisualElement speakBox, micRow;
        Label speakWord, heardLbl, noMicLbl, micWhyLbl;
        Button micBtn;
        TextField speakInput;

        void BuildSpeak()
        {
            speakBox = E("speakp");
            speakBox.Add(L(Loc.Get("speakT"), "card-text", "speak-s"));
            speakWord = L("", "speak-word");
            speakBox.Add(speakWord);

            // Mikrofon izni henüz sorulmadıysa: oyunun dilinde kısa açıklama.
            // (Telefonun kendi izin penceresi telefonun diliyle çıkar, onu oyun değiştiremez.)
            micWhyLbl = L(Loc.Get("micWhy"), "card-text", "speak-s");
            speakBox.Add(micWhyLbl);

            micBtn = B("", ToggleMic, "speak-mic");
            speakBox.Add(micBtn);
            noMicLbl = L(Loc.Get("noMic"), "card-text", "speak-s", "speak-w");
            speakBox.Add(noMicLbl);

            heardLbl = L("", "speak-heard");
            speakBox.Add(heardLbl);

            speakBox.Add(L(Loc.Get("typeAlt"), "card-text", "speak-s"));
            var typ = E("typ");
            speakInput = new TextField { maxLength = 40 };
            speakInput.AddToClassList("typ-input");
            speakInput.RegisterCallback<KeyDownEvent>(ev =>
            {
                if (ev.keyCode == KeyCode.Return || ev.keyCode == KeyCode.KeypadEnter) SayTyped();
            });
            typ.Add(speakInput);
            typ.Add(B(Loc.Get("okB"), SayTyped, "pill"));
            speakBox.Add(typ);

            var cancel = B(Loc.Get("cancel"), CloseSpeak, "pill", "alt", "speak-cancel");
            speakBox.Add(cancel);

            // Görevler başlığının hemen üstüne koy (web'deki sırayla)
            int at = careView.contentContainer.IndexOf(tasksSect);
            if (at >= 0) careView.contentContainer.Insert(at, speakBox);
            else careView.Add(speakBox);
            Show(speakBox, false);
        }

        void HookSpeech()
        {
            if (speechHooked) return;
            speechHooked = true;
            SpeechInput.Ensure();
            SpeechInput.Heard += OnHeard;
            SpeechInput.Failed += OnMicFail;
        }

        void OpenSpeak()
        {
            HookSpeech();
            speakFor = (int)current;
            heardText = ""; heardWrong = heardNoMic = false;
            speakInput.value = "";
            refreshTimer = 0;
        }

        void CloseSpeak()
        {
            SpeechInput.Stop();
            speakFor = -1;
            refreshTimer = 0;
        }

        void ToggleMic()
        {
            if (SpeechInput.Listening) { SpeechInput.Stop(); refreshTimer = 0; return; }
            heardText = ""; heardWrong = heardNoMic = false;
            PlayerPrefs.SetInt(MicAskedKey, 1);   // açıklama bir kez gösterilir
            SpeechInput.Start(Loc.SpeechLocale);
            refreshTimer = 0;
        }

        const string MicAskedKey = "ytb-micask";

        // Sadece telefonda ve izin daha önce hiç sorulmadıysa true
        static bool MicNeedsAsk =>
            (Application.platform == RuntimePlatform.Android || Application.platform == RuntimePlatform.IPhonePlayer)
            && PlayerPrefs.GetInt(MicAskedKey, 0) == 0;

        void SayTyped()
        {
            string v = speakInput.value;
            speakInput.value = "";
            OnHeard(v, true);
        }

        // Mikrofondan ya da klavyeden gelen yazı (JS: hear)
        void OnHeard(string text, bool final)
        {
            if (speakFor < 0) return;
            var pid = (ParentId)speakFor;
            if (SpeechMatch.Hit(SpeechMatch.Target(S), text))
            {
                SpeechInput.Stop();
                speakFor = -1;
                R.DoTask(pid, "talk");
                refreshTimer = 0;
                return;
            }
            text = text ?? "";
            heardText = text.Length > 40 ? text.Substring(0, 40) : text;
            heardWrong = final && text.Trim() != "";
            heardNoMic = false;
            refreshTimer = 0;
        }

        void OnMicFail()
        {
            heardNoMic = true;
            refreshTimer = 0;
        }

        // RefreshCare içinden çağrılır
        void RefreshSpeak()
        {
            if (speakBox == null) return;
            // Görev kapandıysa ya da başka ebeveyne geçildiyse panel kapanır
            if (speakFor >= 0 && !S.Task("talk").isOpen) CloseSpeak();
            bool on = speakFor == (int)current;
            Show(speakBox, on);
            if (!on) return;

            speakBox.style.borderTopColor = speakBox.style.borderBottomColor =
                speakBox.style.borderLeftColor = speakBox.style.borderRightColor = Accent;
            speakWord.text = SpeechMatch.Target(S);

            bool avail = SpeechInput.Available;
            Show(micBtn, avail);
            Show(noMicLbl, !avail);
            Show(micWhyLbl, avail && MicNeedsAsk);
            micBtn.text = Loc.Get(SpeechInput.Listening ? "listening" : "mic");
            micBtn.style.backgroundColor = Accent;
            micBtn.EnableInClassList("on", SpeechInput.Listening);

            if (heardNoMic) heardLbl.text = Loc.Get("noMic");
            else
            {
                string t = heardWrong ? Loc.Get("wrong") + " · " : "";
                if (heardText != "") t += Loc.T("heard", ("t", heardText));
                heardLbl.text = t;
            }
            heardLbl.EnableInClassList("speak-w", heardWrong || heardNoMic);
        }

        // Dinlerken mikrofon butonu yanıp söner (JS: .mic.on blink)
        void TickSpeak()
        {
            if (micBtn == null) return;
            micBtn.style.opacity = SpeechInput.Listening ? 0.55f + 0.45f * Mathf.Abs(Mathf.Cos(Time.unscaledTime * Mathf.PI)) : 1f;
        }
    }
}
