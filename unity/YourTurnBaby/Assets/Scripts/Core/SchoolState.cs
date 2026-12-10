// ============================================================================
// SchoolState.cs  -  Okul döneminin verisi (6 yaş ve sonrası)
// ----------------------------------------------------------------------------
// Web oyunundaki karşılığı: S.sch nesnesi (enterSchool içinde kuruluyor).
//
// Bu dosyada SADECE veri var. Kurallar Systems/SchoolSystem.cs içinde.
//
// ÖNEMLİ: Unity'nin JSON aracı (JsonUtility) bir sınıf alanını "null" olarak
// kaydedemez; kaydedip açınca boş bir nesne olur. Bu yüzden web'de "null"
// olabilen her şeyin (soru, yatı, misafir...) bir "on" alanı var:
//   on = false  ->  web'deki null (yok)
//   on = true   ->  var, diğer alanlar geçerli
// Ebeveyn için de sayı kullanıyoruz: -1 = kimse, 0 = A, 1 = B.
// ============================================================================
using System;
using System.Collections.Generic;

namespace YourTurnBaby.Core
{
    // Çocuğun bir arkadaşı (JS: fr = {n, f})
    [Serializable]
    public class KidFriend
    {
        public string n = "";      // çocuğun adı
        public string f = "";      // arkadaş ailenin kodu, boş = rastgele sınıf arkadaşı
        public int when = -1;      // yatı/misafir: 0 bu gece, 1 yarın, 2 iki gün sonra (-1 yok)
        public float dur;          // dışarı çıkma: en fazla kaç dakika
        public float back;         // dışarı çıkma: en geç ne zaman evde
        public string nx = "";     // dışarı çıkma: sıradaki programın adı (dil anahtarı)
        public float nt = -1;      // dışarı çıkma: sıradaki programın saati

        public KidFriend Copy() => (KidFriend)MemberwiseClone();
    }

    // Haftalık programdaki bir iş: ödev, kurs, veli toplantısı, gösteri (JS: mk())
    [Serializable]
    public class SchoolItem
    {
        public string k;          // benzersiz anahtar, ör. "0-12" ya da "L1-12"
        public string id;         // "math", "swim", "pick", "meet", "show" ...
        public float at;          // başlama dakikası
        public int owner = -1;    // kim üstlendi: -1 kimse, 0 A, 1 B
        public bool done, missed;
        public string by = "";    // kim yaptı: "A", "B", "sitter", "tutor"
        public bool warn, open;   // 30 dk önce uyarı gitti mi, başladı mı
        public bool cx;           // misafir yüzünden iptal edildi
        public float sitAt;       // bakıcı ne zaman yapacak
        public bool ho;           // işteki ebeveynden devredildi
        public string c = "";     // gösteri: hangi kursun gösterisi
        public bool attA, attB;   // gösteri: kim izlemeye gitti

        public bool Att(ParentId p) => p == ParentId.A ? attA : attB;
        public void SetAtt(ParentId p) { if (p == ParentId.A) attA = true; else attB = true; }
    }

    // Çocuğun sorusu (JS: s.ev)
    [Serializable]
    public class KidQuestion
    {
        public bool on;
        public int i;              // hangi soru (Loc.Ev ve EVEFF sırası)
        public float at;           // ne zaman soruldu
        public int ansA = -1, ansB = -1;  // cevaplar, -1 = cevap yok
        public bool hasFr;
        public KidFriend fr = new KidFriend();
        public bool askA = true, askB = true; // kimlere soruldu (işte olan sorulmaz)

        public int Ans(ParentId p) => p == ParentId.A ? ansA : ansB;
        public void SetAns(ParentId p, int v) { if (p == ParentId.A) ansA = v; else ansB = v; }
        public bool Asks(ParentId p) => p == ParentId.A ? askA : askB;
    }

    // Sorunun sonucu (JS: s.evRes)
    [Serializable]
    public class KidAnswer
    {
        public bool on;
        public int i;
        public bool hasFr;
        public KidFriend fr = new KidFriend();
        public string key = "";   // "evAgree", "evDis", "evOne", "evHome", "evSolo", "evNone", "evTalk"
        public int opt = -1;      // geçerli olan seçenek
        public int who = -1;      // tek cevap verdiyse kim
        public int upset = -1;    // çocuk kime küstü
    }

    // Farklı cevap verince "konuşalım" (JS: s.talk)
    [Serializable]
    public class ParentTalk
    {
        public bool on;
        public int i;
        public bool hasFr;
        public KidFriend fr = new KidFriend();
        public int aA, aB;        // iki ebeveynin cevabı
        public int prop = -1;     // önerilen ortak cevap
        public int by = -1;       // kim önerdi
        public float until;       // ne zamana kadar konuşulabilir
    }

    // Kurs oylaması (JS: s.vote)
    [Serializable]
    public class CourseVote
    {
        public bool on;
        public string A = "", B = "";
        public float at;

        public string Of(ParentId p) => p == ParentId.A ? A : B;
        public void Set(ParentId p, string v) { if (p == ParentId.A) A = v; else B = v; }
    }

    // Veli toplantısı sonucu (JS: s.meet)
    [Serializable]
    public class MeetResult
    {
        public bool on;
        public string res = "";   // "Good", "Ok", "Bad"
        public string weak = "";  // en zayıf ders
        public bool att;          // toplantıya gidildi mi
    }

    // Çocuk arkadaşında yatıya kalıyor (JS: s.sleep)
    [Serializable]
    public class Sleepover
    {
        public bool on;
        public KidFriend fr = new KidFriend();
        public float from, to;
        public float call = -1;   // gece yarısı arayacağı dakika, -1 = aramayacak
        public float called;      // aradıysa ne zaman (0 = aramadı)
        public bool gone;         // arabayla bırakıldı (ses için)
        public bool triedA, triedB; // telefonda sakinleştirmeyi denedi mi

        public bool Tried(ParentId p) => p == ParentId.A ? triedA : triedB;
        public void SetTried(ParentId p) { if (p == ParentId.A) triedA = true; else triedB = true; }
    }

    // Arkadaşı bizde yatıya kalıyor (JS: s.host)
    [Serializable]
    public class HostNight
    {
        public bool on;
        public KidFriend fr = new KidFriend();
        public float from, to;
        public bool awake;        // gece fısıldaşıp uyumuyorlar mı
        public bool tired;        // uyumadılar, ertesi gün yorgun
        public bool warned;       // bir kez uyarıldı
    }

    // Arkadaşıyla dışarı çıktı (JS: s.out)
    [Serializable]
    public class Outing
    {
        public bool on;
        public KidFriend fr = new KidFriend();
        public int i;             // hangi soru (7 dondurma, 8 bisiklet, 9 park, 10 sinema)
        public float from, to;
    }

    // Arkadaş aile çocuğa bakıyor (JS: s.care2) ya da rica bekleniyor (JS: s.req)
    [Serializable]
    public class FriendCare
    {
        public bool on;
        public KidFriend fr = new KidFriend();
        public string fid = "";   // rica: hangi aile
        public string kind = "";  // "work" (işteyken) ya da "night" (baş başa akşam)
        public float from, to, at;
        public int when;
        public int by = -1;
        public bool gone;
    }

    // Arkadaş aile bizden rica ediyor (JS: s.ask2) ya da çocukları bizde (JS: s.visit)
    [Serializable]
    public class FriendVisit
    {
        public bool on;
        public string fid = "";
        public KidFriend fr = new KidFriend();
        public float from, to, at;
    }

    // Okul beslenmesi (JS: s.lunch)
    [Serializable]
    public class Lunchbox
    {
        public int d = -1;        // hangi gün
        public string st = "";    // "todo", "made", "canteen", "none", "hungry"
        public string by = "";    // "A", "B", "sitter"
        public bool warn, sit, w2, said;
    }

    // Çocuğun konuşma balonu (JS: s.bub = {key, v, until})
    [Serializable]
    public class KidBubble
    {
        public bool on;
        public string key = "";
        public int from = -1;     // {name}/{ref} için hangi ebeveyn
        public string item = "";  // {item} için dil anahtarı
        public float until;
    }

    [Serializable]
    public class SchoolState
    {
        public float act;              // kurs ilerlemesi 0-100
        public string course = "";     // seçilen kurs, boş = henüz seçilmedi
        public string course2 = "";    // farklı oy verildiyse ikinci kurs
        public List<string> offers = new List<string>();
        // Notlar (JS: gr = {math, lang, sci, eng, soc})
        public float math = 70, lang = 70, sci = 70, eng = 70, soc = 70;
        public MeetResult meet = new MeetResult();
        public KidQuestion ev = new KidQuestion();
        public KidAnswer evRes = new KidAnswer();
        public float nextEv;
        public List<int> evUsed = new List<int>();
        public float kh = 80;          // çocuğun mutluluğu
        public KidBubble bub = new KidBubble();
        public List<SchoolItem> items = new List<SchoolItem>();
        public int d0;                 // bu haftanın ilk günü
        public ParentTalk talk = new ParentTalk();
        public CourseVote vote = new CourseVote();
        public float burn;             // iki kurs yorgunluğu
        public bool burnOut;
        public float burnAt;
        public string lastDrop = "";
        public string cust = "";       // kendi yazdıkları kursun adı
        public Sleepover sleep = new Sleepover();
        public HostNight host = new HostNight();
        public Outing outing = new Outing();
        public FriendCare care2 = new FriendCare();
        public FriendCare req = new FriendCare();
        public FriendVisit ask2 = new FriendVisit();
        public FriendVisit visit = new FriendVisit();
        public Lunchbox lunch = new Lunchbox();
        public int bellD = -1;
        public float nextAsk;

        // Ders notunu adıyla oku/yaz. "act" (kurs) ve "school"/"show" not değil.
        public bool HasGrade(string k) => k == "math" || k == "lang" || k == "sci" || k == "eng" || k == "soc";

        public float Grade(string k)
        {
            switch (k)
            {
                case "math": return math;
                case "lang": return lang;
                case "sci": return sci;
                case "eng": return eng;
                case "soc": return soc;
            }
            return 0;
        }

        public void SetGrade(string k, float v)
        {
            v = Math.Max(0, Math.Min(100, v));
            switch (k)
            {
                case "math": math = v; break;
                case "lang": lang = v; break;
                case "sci": sci = v; break;
                case "eng": eng = v; break;
                case "soc": soc = v; break;
            }
        }

        public SchoolItem Item(string k)
        {
            foreach (var it in items) if (it.k == k) return it;
            return null;
        }
    }
}
