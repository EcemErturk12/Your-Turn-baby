// ============================================================================
// SeparationSystem.cs  -  Ebeveynler ayrılınca çocuğun üzülmesi ve toparlanması
// ----------------------------------------------------------------------------
// Web oyunundaki karşılıkları:
//   sepSad      çocuk hâlâ üzgün mü (toparlanma %100 değilse)
//   startSep    ayarlardan "Ayrı" seçilince başlar
//   sepHeal     her görev +2, "Vakit geçir" +10, "Küçük hediye" +14
//   sepStep     üzgünken mutluluğun bir tavanı var, yavaşça da düşer
//   sepAct      kartın iki butonu: "time" ve "gift"
//   hapAdd/hapGet  okulda çocuğun mutluluğu (kh), öncesinde bebeğin (happy)
// Bu dosya da GameRules sınıfının devamı ("partial").
// ============================================================================
using System;

namespace YourTurnBaby.Core
{
    public partial class GameRules
    {
        public const int SepGiftCost = 15;   // hediyenin puan bedeli (JS: SEPG)
        const float SepTimeWait = 180;       // "Vakit geçir" 3 saatte bir

        // Çocuk ayrılık yüzünden üzgün mü? (JS: sepSad)
        public bool SepSad() => S.sep.on && S.sep.heal < 100;

        // Ayarlardaki "Aile durumu" şu an "Ayrı" mı?
        public bool Apart() => S.sep.on && S.sep.apart;

        // Mutluluğa ekle: okulda kh, öncesinde happy (JS: hapAdd)
        public void HapAdd(float d)
        {
            if (S.stage == 3) S.school.kh = Clamp(S.school.kh + d, 0, 100);
            else S.happy = Clamp(S.happy + d, 0, HappyMax);
        }

        public float HapGet() => S.stage == 3 ? S.school.kh : S.happy;

        // Ayrılık başlar (JS: startSep)
        public void StartSep()
        {
            S.sep = new SepState { on = true, at = S.minute, heal = 0, apart = true };
            float h = HapGet();
            HapAdd(Math.Min(0, 32 - h));   // mutluluk en fazla 32'ye iner
            KidSay("kSep", 300);
            BothV("nSep", -1);
        }

        // Toparlanmayı artır; 100 olunca çocuk barışır (JS: sepHeal)
        public void SepHeal(float n)
        {
            if (!SepSad()) return;
            S.sep.heal = Math.Min(100, S.sep.heal + n);
            if (S.sep.heal >= 100)
            {
                HapAdd(15);
                KidSay("kSepOk", 300);
                BothV("nSepOk", -1);
            }
        }

        // Her dakika (JS: sepStep): toparlanma ne kadar azsa mutluluk tavanı o kadar düşük
        void SepStep(float dg)
        {
            if (!SepSad()) return;
            float cap = 40 + S.sep.heal * 0.6f, h = HapGet();
            if (h > cap) HapAdd(cap - h);
            else HapAdd(-0.02f * dg);
        }

        // "Vakit geçir" ne zaman tekrar açılır
        public float SepTimeAt(ParentId pid) => pid == ParentId.A ? S.sep.tA : S.sep.tB;

        // Kart butonları (JS: sepAct). k = "time" ya da "gift"
        public void SepAct(ParentId pid, string k)
        {
            if (!SepSad() || (!S.solo && AtWork(pid))) return;
            var p = S.Parent(pid);
            if (k == "time")
            {
                if (SepTimeAt(pid) > S.minute) return;
                if (pid == ParentId.A) S.sep.tA = S.minute + SepTimeWait;
                else S.sep.tB = S.minute + SepTimeWait;
                Tire(pid, 8);
                SepHeal(10);
                HapAdd(6);
                if (S.stage == 3) Bond(pid, 3);
                NotifyV(Other(pid), "nSepTime", (int)pid);
            }
            else if (k == "gift")
            {
                if (p.pts < SepGiftCost) return;
                p.pts -= SepGiftCost;
                SepHeal(14);
                HapAdd(8);
                NotifyV(Other(pid), "nSepGift", (int)pid);
            }
        }

        // Ayarlardaki "Aile durumu" seçimi uygulanır (JS: id="go" içindeki kısım)
        void ApplySep(bool sep)
        {
            if (sep && !Apart()) StartSep();
            else if (!sep && S.sep.on)
            {
                S.sep.apart = false;
                S.sep.heal = 100;
            }
        }
    }
}
