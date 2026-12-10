// ============================================================================
// ChatSystem.cs  -  Partnerle mesajlaşma
// ----------------------------------------------------------------------------
// Web oyunundaki karşılıkları:
//   sendMsg(pid, t) -> SendMessage()
//   unread(pid)     -> UnreadCount()
//   msgHTML         -> (ekran kısmı Bölüm 3'te) MarkRead() mesaj sekmesi açılınca
//
// Mesajlar en fazla 200 karakter, en fazla son 60 mesaj saklanır.
// Tek ebeveyn modunda mesajlaşma yok.
// ============================================================================
namespace YourTurnBaby.Core
{
    public partial class GameRules
    {
        public void SendMessage(ParentId pid, string text)
        {
            text = (text ?? "").Trim();
            if (text.Length > 200) text = text.Substring(0, 200);
            if (text.Length == 0 || S.solo) return;

            S.chat.Add(new ChatMessage { from = pid, text = text, at = S.minute });
            if (S.chat.Count > 60) S.chat.RemoveAt(0);

            S.Parent(pid).chatRead = S.chat.Count; // kendi mesajını okumuş say
            Notify(Other(pid), "nMsg", "", (int)pid, 0, text);
        }

        // Hazır cevaplardan birini gönder (0-5)
        public void SendQuickMessage(ParentId pid, int index)
        {
            if (index < 0 || index >= GameConstants.QuickMessages.Length) return;
            SendMessage(pid, Loc.Get("mq" + (index + 1))); // seçili dilde
        }

        public int UnreadCount(ParentId pid)
        {
            int n = 0;
            for (int i = S.Parent(pid).chatRead; i < S.chat.Count; i++)
                if (S.chat[i].from != pid) n++;
            return n;
        }

        public void MarkRead(ParentId pid)
        {
            S.Parent(pid).chatRead = S.chat.Count;
        }
    }
}
