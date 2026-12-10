// ============================================================================
// FriendSystem.cs  -  Arkadaş aileler
// ----------------------------------------------------------------------------
// Web oyunundaki karşılığı: FRPOOL, addFriend(), frStep() ve
// "fradd", "frdemo", "frrm" tıklamaları.
//
// Şimdilik sunucu yok: kod girilince havuzdan rastgele bir aile eklenir,
// istek 20 oyun dakikası sonra kendiliğinden kabul edilir.
// Okul döneminde (Bölüm 5) arkadaş ailelerden bakım/yatı isteği eklenecek.
// ============================================================================
using System;
using System.Collections.Generic;

namespace YourTurnBaby.Core
{
    public partial class GameRules
    {
        // Örnek aileler: anne/baba adları ve çocuğun adı (JS: FRPOOL)
        static readonly string[][] FriendPool =
        {
            new[] { "Deniz", "Ali", "Ada" },
            new[] { "Selin", "Burak", "Can" },
            new[] { "Zeynep", "Ece", "Mert" },
            new[] { "Jonas", "Lukas", "Mia" },
            new[] { "Ayşe", "Emre", "Elif" },
            new[] { "Sam", "Noah", "Lily" },
        };

        public bool CanAddDemoFriend => S.friends.Count < FriendPool.Length;

        public FriendFamily FindFriend(string id) => S.friends.Find(f => f.id == id);

        // Kodla aile ekle. Kod 6 karakter olmalı, zaten ekli ya da kendi kodumuz olmamalı.
        public bool AddFriendByCode(ParentId pid, string input)
        {
            var clean = "";
            foreach (var ch in (input ?? "").ToUpperInvariant())
                if (char.IsLetterOrDigit(ch)) clean += ch;
            if (clean.Length != 6) return false;
            string code = clean.Substring(0, 3) + "-" + clean.Substring(3);
            if (FindFriend(code) != null || code == S.famCode) return false;
            AddFriend(pid, code);
            return true;
        }

        public void AddDemoFriend(ParentId pid) => AddFriend(pid, GameConstants.NewFamilyCode());

        // Havuzdan henüz eklenmemiş bir aile seç (JS: addFriend)
        void AddFriend(ParentId pid, string code)
        {
            var pool = new List<string[]>();
            foreach (var x in FriendPool)
                if (!S.friends.Exists(f => f.kid == x[2])) pool.Add(x);
            if (pool.Count == 0) return;
            var pick = pool[rng.Next(pool.Count)];
            var f = new FriendFamily
            {
                id = code, a = pick[0], b = pick[1], kid = pick[2],
                age = 5 + rng.Next(4),
                look = new Look { r = "n", sk = rng.Next(4), hc = rng.Next(5), hs = rng.Next(6) },
                pendUntil = S.minute + 20,
            };
            S.friends.Add(f);
            Notify(Other(pid), "nFrReq", "", (int)pid, 0, f.FamilyName);
        }

        public void RemoveFriend(string id) => S.friends.RemoveAll(f => f.id == id);

        // Bekleyen istekler zamanı gelince kabul edilir (JS: frStep)
        void FriendStep()
        {
            foreach (var f in S.friends)
            {
                if (f.pendUntil > 0 && S.minute >= f.pendUntil)
                {
                    f.pendUntil = 0;
                    NotifyBoth("nFrOk", "", -1, 0, f.FamilyName);
                }
            }
        }
    }
}
