// ============================================================================
// WorkSchedule.cs  -  İş saatleri ve bakıcı
// ----------------------------------------------------------------------------
// Web oyunundaki karşılıkları:
//   act "work"  -> SetWorkHours()   bugün kaç saat çalışacağını seçer (günde bir kez)
//   act "ws"    -> SetWorkStart()   işe kaçta başlıyor
//   overlap()   -> Overlap()        iki ebeveynin aynı anda işte olduğu saatler
//   reward "hire" -> HireSitter()   bugün için bakıcı tutar
//
// Kural özeti: İşteyken görev gelirse partnere geçer. İkiniz de işteyseniz
// ve bakıcı tuttuysanız görevleri bakıcı yapar (%20 ihtimalle bir hata yapar).
// Çalışmak yorar: her saat için 7 enerji.
//
// Not: Web oyununda bakıcı reklam izleyerek ya da satın alarak tutuluyor.
// Mağaza Bölüm 6'da gelecek; şimdilik HireSitter doğrudan çalışıyor.
// ============================================================================
namespace YourTurnBaby.Core
{
    public partial class GameRules
    {
        public bool CanSetWork(ParentId pid) => S.Parent(pid).workDay != Today && S.Parent(pid).napUntil == 0;

        // hours: 0 (bugün çalışmıyorum), 4, 6, 8 gibi
        public void SetWorkHours(ParentId pid, int hours)
        {
            if (!CanSetWork(pid)) return;
            var p = S.Parent(pid);
            p.workDay = Today;
            p.workHours = hours;
            Tire(pid, 7 * hours);
            if (hours > 0) Notify(Other(pid), "nWork", "", (int)pid, hours);
        }

        public void SetWorkStart(ParentId pid, int hour)
        {
            S.Parent(pid).workStart = hour;
        }

        // İkinizin de bugün işte olduğu saat aralığı. Yoksa false döner.
        // "out" parametresi: metot birden fazla değer döndürebilsin diye.
        public bool Overlap(out float start, out float end)
        {
            start = end = 0;
            var a = S.parentA;
            if (S.solo)
            {
                if (a.workDay != Today || a.workHours <= 0) return false;
                start = a.workStart; end = a.workStart + a.workHours;
                return true;
            }
            var b = S.parentB;
            if (a.workDay != Today || b.workDay != Today || a.workHours <= 0 || b.workHours <= 0) return false;
            start = System.Math.Max(a.workStart, b.workStart);
            end = System.Math.Min(a.workStart + a.workHours, b.workStart + b.workHours);
            return end > start;
        }

        public bool CanHireSitter() => S.stage < 3 && S.sitterDay != Today && Overlap(out _, out _);

        public void HireSitter(ParentId pid)
        {
            if (!CanHireSitter()) return;
            S.sitterDay = Today;
            NotifyBoth("nHired", "", (int)pid);
        }
    }
}
