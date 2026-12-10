// ============================================================================
// BirthdaySystem.cs  -  Doğum günü ve hediyeler
// ----------------------------------------------------------------------------
// Web oyunundaki karşılıkları:
//   ageStep()   -> AgeStep()       yaş kontrolü, 1 gün önceden hediye seçimini açar
//   birthday(n) -> Birthday(n)     hediyeleri değerlendirir, yaşı ve evreyi artırır
//   giftOpts(n) -> GiftOptions(n)  sunulacak 4 hediye
//   act "gbuy"  -> BuyGift()       ebeveyn puanıyla hediye alır
//
// Kural özeti: Doğum gününden 1 oyun günü önce iki ebeveyne de "hediye al"
// bildirimi gider. Seçeneklerden biri mutlaka bebeğin sevdiği bir şeydir.
// Sevdiği hediyeyi alan bağ +20 ve puan +10 kazanır. Hediyeyi unutan bağ -30
// ve puan -20 kaybeder. Her yıl bebeğin sevdiği şeylerden biri değişir.
//
// Bu dosya GameRules sınıfının devamı ("partial"). O yüzden S, Notify,
// AddPoints gibi her şeye doğrudan erişebiliyor.
// ============================================================================
using System;
using System.Collections.Generic;

namespace YourTurnBaby.Core
{
    // Doğum günü penceresinde gösterilecek sonuç (JS: bd)
    public class BirthdayResult
    {
        public int age;
        public int fromStage, toStage;
        public string giftA = "", giftB = "";  // boş = unuttu
        public bool lovedA, lovedB;
        public string newLike;                 // bu yıl yeni sevmeye başladığı şey
        public bool demo;                      // Ayarlar'dan "Okula geç" ile (hediye yok)
    }

    public partial class GameRules
    {
        // Her oyun dakikasında Step() içinden çağrılır
        void AgeStep()
        {
            float nextBirthday = S.born + (S.age + 1) * GameConstants.Year;

            // Doğum gününe 1 gün kala hediye seçimi açılır
            if (!S.gift.active && S.minute >= nextBirthday - GameConstants.MinutesPerDay)
            {
                S.gift.active = true;
                S.gift.forAge = S.age + 1;
                S.gift.giftA = S.gift.giftB = "";
                S.gift.options = GiftOptions(S.age + 1);
                NotifyBoth("nBdTom", "", -1, S.age + 1);
                KidSay("kBdTom", 600);
            }

            if (AgeNow > S.age) Birthday(AgeNow);
        }

        void Birthday(int n)
        {
            var res = new BirthdayResult { age = n, fromStage = S.stage };
            bool forgot = false;
            int loved = 0;

            foreach (var pid in Parents())
            {
                string g = S.gift.active ? S.gift.Of(pid) : "";
                if (pid == ParentId.A) res.giftA = g; else res.giftB = g;

                if (g == "")
                {
                    forgot = true;
                    Bond(pid, -30);
                    LosePoints(pid, 20);
                    Notify(pid, "nForgotBd");
                }
                else
                {
                    bool ok = S.likes.Contains(GameConstants.FindGift(g).like);
                    if (ok) { loved++; Bond(pid, 20); AddPoints(pid, 10); }
                    else Bond(pid, 2);
                    if (pid == ParentId.A) res.lovedA = ok; else res.lovedB = ok;
                    Notify(pid, ok ? "nLove" : "nMeh", "", -1, 0, "g_" + g);
                }
            }

            int d = forgot ? -15 : loved * 5;
            if (S.stage == 3) S.school.kh = Math.Max(0, Math.Min(100, S.school.kh + d));
            else S.happy = Math.Max(0, Math.Min(100, S.happy + d));

            // Her yıl sevdiği şeylerden biri değişir
            var pool = new List<string>();
            foreach (var x in GameConstants.Interests)
                if (!S.likes.Contains(x)) pool.Add(x);
            string newLike = pool[rng.Next(pool.Count)];
            S.likes[rng.Next(S.likes.Count)] = newLike;
            res.newLike = newLike;

            S.gift.active = false;
            S.age = n;

            // Evre: 1 yaş emekleme, 2 yaş konuşma, 6 yaş okul
            int newStage = n >= 6 ? 3 : n >= 2 ? 2 : n >= 1 ? 1 : 0;
            if (newStage == 3 && S.stage < 3)
            {
                EnterSchool(true); // okula başlıyor (bildirim EnterSchool içinde)
            }
            else
            {
                if (newStage > S.stage) S.stage = newStage;
                NotifyBoth("nBday", "", -1, n);
                if (res.fromStage < 2 && S.stage == 2) NotifyBoth("nUnlock");
            }
            res.toStage = S.stage;
            if (S.stage == 3) KidSay(forgot ? "kForgotBd" : loved > 0 ? "kLoveG" : "kMehG", 480);
            BirthdayReached?.Invoke(res);
        }

        // 4 hediye: biri mutlaka bebeğin sevdiği bir şey, 3'ü rastgele (JS: giftOpts)
        public List<string> GiftOptions(int forAge)
        {
            bool kid = forAge >= 3;
            var hit = new List<string>();
            var miss = new List<string>();
            foreach (var g in GameConstants.Gifts)
            {
                if (g.kidAge != kid) continue;
                if (S.likes.Contains(g.like)) hit.Add(g.id); else miss.Add(g.id);
            }
            Shuffle(miss);
            var pick = new List<string>();
            if (hit.Count > 0) pick.Add(hit[rng.Next(hit.Count)]);
            for (int i = 0; i < 3 && i < miss.Count; i++) pick.Add(miss[i]);
            Shuffle(pick);
            return pick;
        }

        public bool CanBuyGift(ParentId pid, string giftId)
        {
            var g = GameConstants.FindGift(giftId);
            return S.gift.active && S.gift.Of(pid) == "" && g != null
                && S.gift.options.Contains(giftId) && S.Parent(pid).pts >= g.cost;
        }

        public void BuyGift(ParentId pid, string giftId)
        {
            if (!CanBuyGift(pid, giftId)) return;
            LosePoints(pid, GameConstants.FindGift(giftId).cost);
            S.gift.Set(pid, giftId);
            Notify(Other(pid), "nGiftB", "", (int)pid);
        }

        // Çocukla bağı değiştir, 0-100 arasında tut (JS: bond)
        public void Bond(ParentId pid, float n)
        {
            var p = S.Parent(pid);
            p.bond = Math.Max(0, Math.Min(100, p.bond + n));
            // Bağ 30'un altına düşünce bir kez uyar (okul döneminde)
            if (p.bond < 30 && !p.lowBond)
            {
                p.lowBond = true;
                Notify(pid, "nDistant");
                KidSay("kDistant", 180, (int)pid);
            }
            if (p.bond >= 40) p.lowBond = false;
        }

        // Listeyi karıştırır (Fisher-Yates). JS'teki sort(()=>Math.random()-.5) yerine.
        void Shuffle<T>(List<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }
    }
}
