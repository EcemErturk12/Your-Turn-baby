// ============================================================================
// SpeechMatch.cs  -  "Konuşma öğret" görevinde söylenen kelime doğru mu?
// ----------------------------------------------------------------------------
// Web oyunundaki karşılıkları: norm, lev, wordHit, target
// Mikrofon ya da klavyeden gelen yazıyı, bebeğe öğretilecek kelimeyle
// karşılaştırır. Küçük yanlışlara izin verir (ör. "anee" = "anne"),
// çünkü konuşma tanıma bazen harf kaçırır.
// ============================================================================
using System;
using System.Globalization;
using System.Text;

namespace YourTurnBaby.Core
{
    public static class SpeechMatch
    {
        static readonly CultureInfo Tr = MakeTr();

        static CultureInfo MakeTr()
        {
            try { return new CultureInfo("tr-TR"); }
            catch { return CultureInfo.InvariantCulture; } // bazı cihazlarda dil verisi yoksa
        }

        // Sıradaki öğretilecek kelime (JS: target)
        public static string Target(GameState s) => Loc.Words[s.words % Loc.Words.Length];

        // Küçük harfe çevir, harf ve rakam dışındakileri boşluk yap (JS: norm)
        public static string Norm(string t)
        {
            if (string.IsNullOrEmpty(t)) return "";
            string low = t.ToLower(Loc.Lang == "tr" ? Tr : CultureInfo.InvariantCulture).Normalize(NormalizationForm.FormC);
            var sb = new StringBuilder();
            foreach (char c in low) sb.Append(char.IsLetterOrDigit(c) ? c : ' ');
            return string.Join(" ", sb.ToString().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries));
        }

        // İki kelime arasında kaç harf farkı var (JS: lev)
        public static int Lev(string a, string b)
        {
            var d = new int[a.Length + 1, b.Length + 1];
            for (int i = 0; i <= a.Length; i++) d[i, 0] = i;
            for (int j = 0; j <= b.Length; j++) d[0, j] = j;
            for (int i = 1; i <= a.Length; i++)
                for (int j = 1; j <= b.Length; j++)
                    d[i, j] = Math.Min(Math.Min(d[i - 1, j] + 1, d[i, j - 1] + 1), d[i - 1, j - 1] + (a[i - 1] == b[j - 1] ? 0 : 1));
            return d[a.Length, b.Length];
        }

        // Aynı harf üst üste tekrar ediyorsa teke indir: "annnee" -> "ane"
        static string Squeeze(string s)
        {
            var sb = new StringBuilder();
            foreach (char c in s) if (sb.Length == 0 || sb[sb.Length - 1] != c) sb.Append(c);
            return sb.ToString();
        }

        // Söylenen yazı hedef kelimeyi içeriyor mu? (JS: wordHit)
        public static bool Hit(string target, string text)
        {
            string w = Norm(target), tx = Norm(text);
            if (tx == "") return false;
            if ((" " + tx + " ").Contains(" " + w + " ")) return true;
            int tol = w.Length >= 5 ? 2 : w.Length >= 3 ? 1 : 0;
            foreach (var x in tx.Split(' '))
            {
                if (Lev(x, w) <= tol) return true;
                if (x.Length >= w.Length && x.StartsWith(w, StringComparison.Ordinal)) return true;
                if (Lev(Squeeze(x), Squeeze(w)) == 0) return true;
            }
            return Lev(tx.Replace(" ", ""), w) <= tol;
        }
    }
}
