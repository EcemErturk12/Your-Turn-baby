// ============================================================================
// ShopSystem.cs  -  Mağaza, reklam videoları ve ödüller
// ----------------------------------------------------------------------------
// Web oyunundaki karşılığı: PRICE, vidsLeft, watch(), reward(), sitterOK,
// "buy", "frz" ve "unlno" tıklamaları.
//
// Ürünler (item):
//   coffee  Kahve: dinlenme +40, uyuyakaldıysan uyandırır
//   sitter  Bakıcı çağır: sırası sende olan görevi senin yerine yapar (puan yok)
//   fz      Zaman dondurma: 3 hak, her biri açık görevleri 2 saat durdurur
//   heal    Hızlı iyileştirme: doktoru beklemeden iyileştirir
//   hire    Bakıcı (bugün): ikiniz de işteyken bakıcı bakar
//   unl     2 gün sınırsız enerji (sadece videoyla, teklif gelince)
//
// Her ürün ya parayla alınır (demo: ücret alınmaz) ya da reklam izlenerek.
// Günde 3 reklam hakkı var. Reklam süresi gerçek saniyedir ve bu sırada oyun durur.
// Gerçek ödeme ve reklam (IAP, AdMob) Adım 11'de bağlanacak.
// ============================================================================
using System;
using System.Collections.Generic;
using System.Globalization;

namespace YourTurnBaby.Core
{
    public partial class GameRules
    {
        // Fiyat basamakları (JS: PTIER) ve Türk lirası fiyatları (JS: TIERS.TRY)
        static readonly Dictionary<string, int> PriceTier = new Dictionary<string, int>
        {
            { "lunch", 0 }, { "coffee", 0 }, { "heal", 0 }, { "sitter", 1 }, { "hire", 1 }, { "fz", 2 }, { "tutor", 2 },
        };
        static readonly decimal[] TryPrices = { 19.99m, 29.99m, 49.99m };

        // Ekranda görünen fiyat, ör. "₺19,99" (zaman dondurma: "₺49,99 (3)")
        public static string Price(string item)
        {
            if (!PriceTier.TryGetValue(item, out int tier)) return "";
            string p = "₺" + TryPrices[tier].ToString("0.00", CultureInfo.GetCultureInfo("tr-TR"));
            return item == "fz" ? p + " (3)" : p;
        }

        // Bugün kalan reklam hakkı (JS: vidsLeft)
        public int AdsLeft(ParentId pid)
        {
            var p = S.Parent(pid);
            return p.adDay == Today ? 3 - p.adCount : 3;
        }

        // Reklamı başlat: hakkı düşer ve kaç saniye süreceğini verir. Hak yoksa false.
        // Ödül, süre bitince Reward() ile verilir (bunu arayüz yapar).
        public bool StartAd(ParentId pid, string item, out int seconds)
        {
            seconds = 0;
            if (AdsLeft(pid) <= 0) return false;
            var p = S.Parent(pid);
            if (p.adDay != Today) { p.adDay = Today; p.adCount = 0; }
            p.adCount++;
            seconds = item == "unl" ? 60 : (item == "hire" || item == "lunch") ? 30 : 3;
            return true;
        }

        // Satın al (demo: ücret alınmaz). Zaman dondurma 3 hak verir.
        public void Buy(ParentId pid, string item) => Reward(pid, item, item == "fz" ? 3 : 1);

        // Bakıcı çağırmak için sırası sende olan açık bir görev olmalı (JS: sitterOK)
        public bool SitterOK(ParentId pid)
        {
            if (S.stage >= 3) return false;
            foreach (var t in S.tasks)
                if (t.id != "talk" && t.owner == pid && t.isOpen) return true;
            return false;
        }

        // Mağazadaki "Satın al" butonu açık mı?
        public bool CanBuy(ParentId pid, string item)
        {
            switch (item)
            {
                case "coffee": return S.Parent(pid).rest < 100;
                case "sitter": return SitterOK(pid);
                case "heal": return S.sick;
                case "hire": return CanHireSitter();
                default: return true;
            }
        }

        // Ürünün etkisi (JS: reward)
        public void Reward(ParentId pid, string item, int n)
        {
            var p = S.Parent(pid);
            if (SchoolReward(pid, item)) return; // özel ders, ödev yardımı, kantin (SchoolSystem.cs)
            switch (item)
            {
                case "coffee":
                    p.rest = Math.Min(100, p.rest + 40 * n);
                    WakeUp(pid);
                    break;
                case "fz":
                    p.freezes += n;
                    break;
                case "heal":
                    if (S.sick)
                    {
                        S.sick = false;
                        foreach (var t in S.tasks) t.misses = 0;
                        NotifyBoth("nCured");
                    }
                    break;
                case "hire":
                    S.sitterDay = Today;
                    NotifyBoth("nHired", "", (int)pid);
                    break;
                case "unl":
                    p.unlimitedUntil = S.minute + 2 * 1440;
                    p.offerUnlUntil = 0;
                    p.rest = 100;
                    WakeUp(pid);
                    Notify(Other(pid), "nUnl", "", (int)pid);
                    break;
                case "sitter":
                    foreach (var t in S.tasks)
                        if (t.id != "talk" && t.owner == pid && t.isOpen) { DoTask(pid, t.id, true); break; }
                    break;
            }
            Notify(pid, "nReward", "", -1, 0, "it_" + item);
        }

        void WakeUp(ParentId pid)
        {
            var p = S.Parent(pid);
            if (p.napUntil <= 0) return;
            p.napUntil = 0;
            Notify(Other(pid), "nWoke", "", (int)pid);
        }

        // Zaman dondurma hakkını kullan: açık görevlerin sayacı 2 saat durur
        public bool CanUseFreeze(ParentId pid) => S.Parent(pid).freezes > 0;

        public void UseFreeze(ParentId pid)
        {
            var p = S.Parent(pid);
            if (p.freezes <= 0) return;
            p.freezes--;
            S.frozenUntil = Math.Max(S.minute, S.frozenUntil) + 120;
            NotifyBoth("nFreeze", "", (int)pid);
        }

        // "Sınırsız enerji" teklifini reddet (JS: unlno)
        public void DeclineUnlimited(ParentId pid) => S.Parent(pid).offerUnlUntil = 0;
        public bool UnlimitedOffered(ParentId pid) => S.Parent(pid).offerUnlUntil > S.minute;
        public bool UnlimitedOn(ParentId pid) => S.Parent(pid).unlimitedUntil > S.minute;
    }
}
