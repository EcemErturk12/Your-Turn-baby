// ============================================================================
// PhoneUI.Sound.cs  -  Odadan gelen sesler (JS: soundTick)
// ----------------------------------------------------------------------------
// Saniyede 4 kez bakılır:
//   - Yatıdaki çocuk gece arayınca telefon çalar
//   - Bebek ağlıyorsa (okulda: çocuk telefonda ağlıyorsa) ağlama sesi
//   - Uyuyorsa nefes sesi
//   - Bebek mutluyken ara sıra agucuk sesleri
//   - Arkadaşı varken kıkırdama, gece geç saatte fısıldaşma
// Kurulum, doğum günü, reklam ya da mini oyun açıkken oda sesleri susar.
// ============================================================================
using UnityEngine;
using YourTurnBaby.Core;

namespace YourTurnBaby.UI
{
    public partial class PhoneUI
    {
        float sndTimer;                // 0.25 sn sayacı
        float cryT, gigT, cooT, zzT;   // bir sonraki ses ne zaman çalabilir (gerçek saniye)
        float lastCall;                // son çalan telefonun dakikası
        AudioSource zzAud;             // çalan uyku sesi
        float settleRT;                // ninniden 10 sn sonra bebek uykuya dalar (JS: settleRT)

        void SetupSound()
        {
            if (GetComponent<SoundManager>() == null) gameObject.AddComponent<SoundManager>();
        }

        // GameRules.SoundCue olayı: kurallardan gelen sesler
        void OnSoundCue(string k)
        {
            if (k == "bell") SoundManager.Play("bell", 0.7f);
            else if (k == "car") SoundManager.TaskSnd(SoundManager.Play("car", 0.6f), null, 4.5f);
            else if (k == "walk") SoundManager.TaskSnd(SoundManager.Play("walk", 0.6f), null, 4f);
        }

        // Bebek uykuya dalarken ninni ya da masal (JS: act "lull")
        void DoLullaby(bool story)
        {
            if (!R.CanLullaby(current)) return;
            R.Lullaby(current, story);
            SoundManager.Sfx("ding");
            settleRT = Time.unscaledTime + 10f;
            System.Func<bool> settling = () => R.IsSettling && S.stage < 3;
            if (story) SoundManager.TaskSnd(SoundManager.Play("page", 0.8f), settling, 6.5f, 3f);
            else SoundManager.TaskSnd(SoundManager.Play("lull", 0.7f), settling, 15f, 6f);
            refreshTimer = 0;
        }

        void ZzStop()
        {
            if (zzAud != null) { zzAud.Stop(); zzAud = null; zzT = 0; }
        }

        void TickSound()
        {
            sndTimer -= Time.unscaledDeltaTime;
            if (sndTimer > 0) return;
            sndTimer = 0.25f;
            float now = Time.unscaledTime;

            // Ninniden 10 saniye sonra bebek uyur
            if (S.settleLulled && R.IsSettling && settleRT > 0 && now > settleRT)
            {
                S.settleUntil = S.minute;
                settleRT = 0;
                refreshTimer = 0;
            }

            if (!SoundManager.On || !S.started || setup != null || bdRes != null || adItem != null || game != null)
            {
                ZzStop();
                return;
            }

            var sch = S.school;
            float called = S.stage == 3 && sch.sleep.on ? sch.sleep.called : 0;

            // Gece telefonu
            if (called > 0 && called != lastCall)
            {
                lastCall = called;
                ZzStop();
                SoundManager.Play("ring", 1f);
                cryT = now + 3.6f;
                return;
            }

            string mode = R.CamMode();
            string mood = R.Mood();
            int h = (int)(S.minute / 60) % 24;
            bool late = h >= 22 || h < 7;
            bool cry = S.stage < 3 ? mood == "cry" : called > 0;

            if (cry) ZzStop();
            if (cry && now > cryT)
            {
                cryT = now + 4.7f;
                SoundManager.Play("r_cry", 0.75f);
                return;
            }

            bool hostAwake = S.stage == 3 && sch.host.on && S.minute >= sch.host.from && sch.host.awake;
            bool preB = !R.Bedtime();
            bool gig = (mode == "host" && (!late || hostAwake)) || (mode == "away" && !late && !(called > 0));
            bool asleep = !cry && ((mode == "host" && late && !hostAwake) || (mode == "away" && late)
                                   || mode == "bed" || (mode == "baby" && mood == "sleep"));

            if (asleep)
            {
                if (now > zzT)
                {
                    string zk = mode == "baby" || S.stage < 3 ? "r_sleepb" : "r_sleep";
                    var clip = SoundManager.Instance != null ? SoundManager.Instance.Clip(zk) : null;
                    zzT = now + (clip != null ? Mathf.Max(4f, clip.length - 0.15f) : 4.2f);
                    zzAud = SoundManager.Play(zk, 0.55f);
                }
                return;
            }
            ZzStop();

            // Bebek agucukları: 22-42 saniyede bir (ilk seferde susar, sadece sayacı kurar)
            if (mode == "baby" && S.stage < 3 && !cry && !R.IsSettling && (mood == "happy" || mood == "fussy") && now > cooT)
            {
                if (cooT > 0) SoundManager.Play("r_coo" + Random.Range(1, 6), 0.45f);
                cooT = now + 22f + Random.value * 20f;
            }

            // Arkadaşla kıkırdama ya da gece fısıldaşma
            if (gig && now > gigT)
            {
                gigT = now + 11f + Random.value * 7f;
                if (late || (!preB && mode != "away")) SoundManager.Play("r_whisper", 1f);
                else SoundManager.Play("r_giggle", 0.7f);
            }
        }
    }
}
