// ============================================================================
// SpeechInput.cs  -  Mikrofondan konuşmayı yazıya çevirme (JS: dictation)
// ----------------------------------------------------------------------------
// Web oyunu tarayıcının dikte özelliğini kullanıyordu. Burada her platformun
// kendi konuşma tanıması kullanılır:
//   Android   : android.speech.SpeechRecognizer (C#'tan Java'ya köprüyle)
//   iOS       : Apple Speech (Assets/Plugins/iOS/YTBSpeech.mm)
//   Windows   : Windows dikte (Unity editörde denemek için). Windows
//               Ayarlar > Gizlilik > Konuşma > "Çevrimiçi konuşma tanıma"
//               açık olmalı.
// Başka yerlerde (ör. Mac editör) mikrofon yok sayılır ve oyuncu kelimeyi
// yazarak girer.
//
// Kullanım:
//   SpeechInput.Available        mikrofon kullanılabilir mi
//   SpeechInput.Start("tr-TR")   dinlemeye başla
//   SpeechInput.Stop()           dur
//   SpeechInput.Heard            (yazı, bitti mi) olayı
//   SpeechInput.Failed           mikrofon açılamadı olayı
//   SpeechInput.Listening        şu an dinliyor mu
// ============================================================================
using System;
using System.Collections.Generic;
using UnityEngine;
#if UNITY_IOS && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif
#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine.Android;
#endif
#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
using UnityEngine.Windows.Speech;
#endif

namespace YourTurnBaby.UI
{
    // iOS eklentisi mesajları bu isimdeki nesneye gönderir, o yüzden adı sabit
    public class SpeechInput : MonoBehaviour
    {
        public static event Action<string, bool> Heard;   // yazı, son hali mi
        public static event Action Failed;                // mikrofon açılamadı / izin yok
        public static bool Listening { get; private set; }

        static SpeechInput inst;
        // Java'dan gelen olaylar başka iş parçacığında gelir; burada sıraya girip Update'te işlenir
        static readonly Queue<Action> queue = new Queue<Action>();

        static void Post(Action a) { lock (queue) queue.Enqueue(a); }

        public static void Ensure()
        {
            if (inst != null) return;
            var go = new GameObject("SpeechInput");
            DontDestroyOnLoad(go);
            inst = go.AddComponent<SpeechInput>();
        }

        void Update()
        {
            while (true)
            {
                Action a;
                lock (queue) { if (queue.Count == 0) break; a = queue.Dequeue(); }
                a();
            }
        }

        void OnDestroy() { Stop(); if (inst == this) inst = null; }

        static void EmitText(string text, bool final) => Heard?.Invoke(text ?? "", final);
        static void EmitFail() { Listening = false; Failed?.Invoke(); }

        // ------------------------------------------------------------------
        public static bool Available
        {
            get
            {
#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
                return PhraseRecognitionSystem.isSupported;
#elif UNITY_ANDROID && !UNITY_EDITOR
                return AndroidAvailable();
#elif UNITY_IOS && !UNITY_EDITOR
                return _ytbSpeechAvailable();
#else
                return false;
#endif
            }
        }

        public static void Start(string lang)
        {
            Ensure();
            if (Listening) return;
#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
            WinStart();
#elif UNITY_ANDROID && !UNITY_EDITOR
            AndroidStart(lang);
#elif UNITY_IOS && !UNITY_EDITOR
            Listening = true;
            _ytbSpeechStart(lang);
#else
            EmitFail();
#endif
        }

        public static void Stop()
        {
            if (!Listening) return;
            Listening = false;
#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
            WinStop();
#elif UNITY_ANDROID && !UNITY_EDITOR
            AndroidStop();
#elif UNITY_IOS && !UNITY_EDITOR
            _ytbSpeechStop();
#endif
        }

        // ==================================================================
        // iOS: YTBSpeech.mm bu metodlara UnitySendMessage ile yazar
        // ==================================================================
#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")] [return: MarshalAs(UnmanagedType.I1)] static extern bool _ytbSpeechAvailable();
        [DllImport("__Internal")] static extern void _ytbSpeechStart(string lang);
        [DllImport("__Internal")] static extern void _ytbSpeechStop();
#endif
        void OnNativePartial(string t) => EmitText(t, false);
        void OnNativeFinal(string t) { Listening = false; EmitText(t, true); }
        void OnNativeError(string why) => EmitFail();
        void OnNativeState(string s) { Listening = s == "listening"; }

        // ==================================================================
        // Windows (editör ve Windows sürümü)
        // ==================================================================
#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
        static DictationRecognizer win;

        static void WinStart()
        {
            try
            {
                if (PhraseRecognitionSystem.Status == SpeechSystemStatus.Running) PhraseRecognitionSystem.Shutdown();
                if (win == null)
                {
                    win = new DictationRecognizer();
                    win.DictationHypothesis += t => EmitText(t, false);
                    win.DictationResult += (t, c) => { EmitText(t, true); };
                    win.DictationComplete += cause =>
                    {
                        Listening = false;
                        if (cause != DictationCompletionCause.Complete && cause != DictationCompletionCause.TimeoutExceeded) EmitFail();
                    };
                    win.DictationError += (err, hr) => { Debug.LogWarning("Dikte hatası: " + err); EmitFail(); };
                }
                win.Start();
                Listening = true;
            }
            catch (Exception e)
            {
                Debug.LogWarning("Windows dikte açılamadı: " + e.Message);
                EmitFail();
            }
        }

        static void WinStop()
        {
            try { if (win != null && win.Status == SpeechSystemStatus.Running) win.Stop(); } catch { }
        }
#endif

        // ==================================================================
        // Android
        // ==================================================================
#if UNITY_ANDROID && !UNITY_EDITOR
        static AndroidJavaObject recognizer;
        static Listener listener;
        static string pendingLang;

        static bool AndroidAvailable()
        {
            try
            {
                var sr = new AndroidJavaClass("android.speech.SpeechRecognizer");
                return sr.CallStatic<bool>("isRecognitionAvailable", AndroidApplication.currentContext);
            }
            catch { return false; }
        }

        static void AndroidStart(string lang)
        {
            // Önce mikrofon izni (ilk seferde Android sorar)
            if (!Permission.HasUserAuthorizedPermission(Permission.Microphone))
            {
                var cb = new PermissionCallbacks();
                cb.PermissionGranted += _ => Post(() => AndroidStart(lang));
                cb.PermissionDenied += _ => Post(EmitFail);
                cb.PermissionDeniedAndDontAskAgain += _ => Post(EmitFail);
                Permission.RequestUserPermission(Permission.Microphone, cb);
                return;
            }
            Listening = true;
            pendingLang = lang;
            AndroidApplication.InvokeOnUIThread(() =>
            {
                try
                {
                    if (recognizer == null)
                    {
                        var sr = new AndroidJavaClass("android.speech.SpeechRecognizer");
                        recognizer = sr.CallStatic<AndroidJavaObject>("createSpeechRecognizer", AndroidApplication.currentActivity);
                        listener = new Listener();
                        recognizer.Call("setRecognitionListener", listener);
                    }
                    var intent = new AndroidJavaObject("android.content.Intent", "android.speech.action.RECOGNIZE_SPEECH");
                    intent.Call<AndroidJavaObject>("putExtra", "android.speech.extra.LANGUAGE_MODEL", "free_form");
                    intent.Call<AndroidJavaObject>("putExtra", "android.speech.extra.LANGUAGE", pendingLang);
                    intent.Call<AndroidJavaObject>("putExtra", "android.speech.extra.PARTIAL_RESULTS", true);
                    intent.Call<AndroidJavaObject>("putExtra", "android.speech.extra.MAX_RESULTS", 5);
                    recognizer.Call("startListening", intent);
                }
                catch (Exception e)
                {
                    Debug.LogWarning("Android konuşma tanıma açılamadı: " + e.Message);
                    Post(EmitFail);
                }
            });
        }

        static void AndroidStop()
        {
            AndroidApplication.InvokeOnUIThread(() =>
            {
                try { recognizer?.Call("stopListening"); } catch { }
            });
        }

        // İlk sonucu yazıya çevir (Bundle -> ArrayList<String> -> ilk eleman)
        static string FirstResult(AndroidJavaObject bundle)
        {
            try
            {
                var list = bundle.Call<AndroidJavaObject>("getStringArrayList", "results_recognition");
                if (list == null || list.Call<int>("size") == 0) return "";
                // Birden çok tahmin gelirse hepsini yan yana koy: biri doğruysa kabul edilsin
                var sb = new System.Text.StringBuilder();
                int n = list.Call<int>("size");
                for (int i = 0; i < n; i++)
                {
                    if (i > 0) sb.Append(' ');
                    sb.Append(list.Call<AndroidJavaObject>("get", i).Call<string>("toString"));
                }
                return sb.ToString();
            }
            catch { return ""; }
        }

        // Java'daki RecognitionListener arayüzü (her metot adıyla gelir)
        class Listener : AndroidJavaProxy
        {
            public Listener() : base("android.speech.RecognitionListener") { }

            public override AndroidJavaObject Invoke(string methodName, AndroidJavaObject[] args)
            {
                switch (methodName)
                {
                    case "onPartialResults":
                    {
                        string t = FirstResult(args[0]);
                        Post(() => EmitText(t, false));
                        return null;
                    }
                    case "onResults":
                    {
                        string t = FirstResult(args[0]);
                        Post(() => { Listening = false; EmitText(t, true); });
                        return null;
                    }
                    case "onError":
                    {
                        int code = 0;
                        try { code = args[0].Call<int>("intValue"); } catch { }
                        // 6 = konuşma zaman aşımı, 7 = eşleşme yok: sadece "olmadı" say
                        if (code == 6 || code == 7) Post(() => { Listening = false; EmitText("", true); });
                        else Post(EmitFail);
                        return null;
                    }
                    case "equals":
                    case "hashCode":
                    case "toString":
                        return base.Invoke(methodName, args);
                    default:
                        return null; // onReadyForSpeech, onRmsChanged, ... boş geç
                }
            }
        }
#endif
    }
}
