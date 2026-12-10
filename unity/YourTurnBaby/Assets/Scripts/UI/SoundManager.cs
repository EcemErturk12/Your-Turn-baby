// ============================================================================
// SoundManager.cs  -  Oyunun bütün sesleri (JS: playFile, sfx, SND, taskSnd)
// ----------------------------------------------------------------------------
// Ses dosyaları Assets/Resources/Sounds içinde:
//   bell, car, lull, page, walk, dryer, dryeroff, coo1-5   web'deki kayıtlar (düz)
//   r_cry, r_giggle, r_coo1-5, r_sleep, r_sleepb           "bebek telsizi" filtreli
//   r_whisper, r_click                                     telsizli, sentezden üretildi (.ogg)
//   sfx_ding, sfx_win, sfx_rip, sfx_tap, sfx_bad, sfx_quack, ring   kısa efektler
// Web oyunu bazı sesleri bebek telsizinden geliyormuş gibi süzüyordu (radio()).
// Burada o süzgeç dosyalara önceden uygulandı, "r_" ile başlayanlar onlar.
//
// Kullanım:  SoundManager.Play("car", 0.6f);   SoundManager.Sfx("ding");
// Ses kapalıysa (Ayarlar'daki "Ses" düğmesi) hiçbir şey çalmaz.
// ============================================================================
using System;
using System.Collections.Generic;
using UnityEngine;

namespace YourTurnBaby.UI
{
    public class SoundManager : MonoBehaviour
    {
        public static SoundManager Instance { get; private set; }

        // Ses açık mı? Telefon kapanıp açılınca da hatırlanır (JS: localStorage "ytb-snd")
        public static bool On
        {
            get => PlayerPrefs.GetInt("ytb-snd", 1) == 1;
            set
            {
                PlayerPrefs.SetInt("ytb-snd", value ? 1 : 0);
                PlayerPrefs.Save();
                if (!value && Instance != null) Instance.StopAll();
            }
        }

        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        readonly List<AudioSource> pool = new List<AudioSource>();

        // Belli bir süre sonra ya da şart bitince yavaşça kısılan sesler (JS: TSND)
        class TaskSound { public AudioSource src; public Func<bool> keep; public float end, min; }
        readonly List<TaskSound> taskSounds = new List<TaskSound>();
        readonly List<AudioSource> fading = new List<AudioSource>();

        AudioSource dryer; // saç kurutma makinesi (döngüde çalar)

        void Awake()
        {
            Instance = this;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public AudioClip Clip(string name)
        {
            if (clips.TryGetValue(name, out var c)) return c;
            c = Resources.Load<AudioClip>("Sounds/" + name);
            if (c == null) Debug.LogWarning("Ses bulunamadı: Resources/Sounds/" + name);
            clips[name] = c;
            return c;
        }

        AudioSource FreeSource()
        {
            foreach (var s in pool)
                if (!s.isPlaying && !fading.Contains(s) && s != dryer) return s;
            var n = gameObject.AddComponent<AudioSource>();
            n.playOnAwake = false;
            pool.Add(n);
            return n;
        }

        // Bir ses dosyasını çalar. Çalan sesi geri verir (durdurmak için), yoksa null.
        public static AudioSource Play(string name, float volume = 0.7f)
        {
            if (!On || Instance == null) return null;
            var clip = Instance.Clip(name);
            if (clip == null) return null;
            var src = Instance.FreeSource();
            src.clip = clip;
            src.volume = volume;
            src.loop = false;
            src.time = 0;
            src.Play();
            return src;
        }

        // Kısa efekt (JS: sfx). k = ding, win, rip, tap, bad, quack
        public static void Sfx(string k) => Play("sfx_" + k, 1f);

        // Ses en fazla maxSec saniye çalsın; keep() false olunca (en az minSec sonra) kısılsın (JS: taskSnd)
        public static void TaskSnd(AudioSource src, Func<bool> keep, float maxSec, float minSec = 0)
        {
            if (src == null || Instance == null) return;
            float now = Time.unscaledTime;
            Instance.taskSounds.Add(new TaskSound { src = src, keep = keep, end = maxSec > 0 ? now + maxSec : 0, min = now + minSec });
        }

        // Yavaşça kıs ve durdur (JS: fadeStop)
        public static void FadeStop(AudioSource src)
        {
            if (src == null || Instance == null || !src.isPlaying) return;
            if (!Instance.fading.Contains(src)) Instance.fading.Add(src);
        }

        public static void Stop(AudioSource src)
        {
            if (src != null) src.Stop();
        }

        // Fön sesi: 1.3 ile 4.5 saniye arası döner (JS: dryOn / dryOff)
        public static void DryerOn()
        {
            if (!On || Instance == null || Instance.dryer != null) return;
            var clip = Instance.Clip("dryer");
            if (clip == null) return;
            var src = Instance.FreeSource();
            src.clip = clip; src.volume = 0.6f; src.loop = false; src.time = 0;
            src.Play();
            Instance.dryer = src;
        }

        public static void DryerOff(bool sound = true)
        {
            if (Instance == null || Instance.dryer == null) return;
            Instance.dryer.Stop();
            Instance.dryer = null;
            if (sound) Play("dryeroff", 0.6f);
        }

        void StopAll()
        {
            foreach (var s in pool) s.Stop();
            taskSounds.Clear();
            fading.Clear();
            dryer = null;
        }

        void Update()
        {
            float now = Time.unscaledTime;

            // Görev sesleri: süresi dolunca ya da şart bitince kıs
            for (int i = taskSounds.Count - 1; i >= 0; i--)
            {
                var x = taskSounds[i];
                if (x.src == null || !x.src.isPlaying) { taskSounds.RemoveAt(i); continue; }
                if ((x.end > 0 && now > x.end) || (x.keep != null && !x.keep() && now > x.min))
                {
                    FadeStop(x.src);
                    taskSounds.RemoveAt(i);
                }
            }

            // Kısılan sesler: web'de 40 ms'de 0.08 azalıyordu = saniyede 2
            for (int i = fading.Count - 1; i >= 0; i--)
            {
                var s = fading[i];
                s.volume -= 2f * Time.unscaledDeltaTime;
                if (s.volume <= 0) { s.Stop(); fading.RemoveAt(i); }
            }

            // Fön döngüsü
            if (dryer != null)
            {
                if (dryer.time > 4.5f || !dryer.isPlaying)
                {
                    dryer.time = 1.3f;
                    if (!dryer.isPlaying) dryer.Play();
                }
            }
        }
    }
}
