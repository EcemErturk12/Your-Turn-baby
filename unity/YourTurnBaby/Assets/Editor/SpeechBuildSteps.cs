// ============================================================================
// SpeechBuildSteps.cs  -  Telefon derlemesinde konuşma tanıma ayarları
// ----------------------------------------------------------------------------
// Bu dosya sadece Unity editöründe, derleme sırasında çalışır. Oyunun içine
// girmez. Elle bir şey yapmana gerek yok.
//   Android: AndroidManifest'e mikrofon izni ve Android 11+ için konuşma
//            servisini görebilme satırı (<queries>) eklenir.
//   iOS    : Info.plist'e mikrofon ve konuşma tanıma izin açıklamaları
//            (Türkçe, İngilizce, Almanca; telefonun diline göre seçilir),
//            Xcode projesine Speech.framework eklenir.
// ============================================================================
#if UNITY_ANDROID
using System.IO;
using System.Xml;
using UnityEditor.Android;

public class SpeechAndroidManifest : IPostGenerateGradleAndroidProject
{
    public int callbackOrder => 100;

    const string AndroidNs = "http://schemas.android.com/apk/res/android";

    public void OnPostGenerateGradleAndroidProject(string path)
    {
        string file = Path.Combine(path, "src", "main", "AndroidManifest.xml");
        if (!File.Exists(file)) return;
        var doc = new XmlDocument();
        doc.Load(file);
        var manifest = doc.DocumentElement;
        if (manifest == null) return;

        // Mikrofon izni
        if (!doc.InnerXml.Contains("android.permission.RECORD_AUDIO"))
        {
            var perm = doc.CreateElement("uses-permission");
            perm.SetAttribute("name", AndroidNs, "android.permission.RECORD_AUDIO");
            manifest.AppendChild(perm);
        }

        // Android 11 ve sonrası: konuşma tanıma servisini görebilmek için
        if (!doc.InnerXml.Contains("android.speech.RecognitionService"))
        {
            var queries = doc.CreateElement("queries");
            var intent = doc.CreateElement("intent");
            var action = doc.CreateElement("action");
            action.SetAttribute("name", AndroidNs, "android.speech.RecognitionService");
            intent.AppendChild(action);
            queries.AppendChild(intent);
            manifest.AppendChild(queries);
        }
        doc.Save(file);
    }
}
#endif

#if UNITY_IOS
using System.IO;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEditor.iOS.Xcode;

public static class SpeechIosBuild
{
    // Dil -> [mikrofon yazısı, konuşma tanıma yazısı]
    static readonly System.Collections.Generic.Dictionary<string, string[]> Texts =
        new System.Collections.Generic.Dictionary<string, string[]>
    {
        { "tr", new[] { "Bebeğe kelime öğretirken sesini duymak için mikrofon kullanılır.",
                        "Söylediğin kelimeyi anlamak için konuşma tanıma kullanılır." } },
        { "en", new[] { "The microphone is used to hear you while you teach the baby words.",
                        "Speech recognition is used to understand the word you say." } },
        { "de", new[] { "Das Mikrofon wird benutzt, um dich zu hören, während du dem Baby Wörter beibringst.",
                        "Spracherkennung wird benutzt, um das Wort zu verstehen, das du sagst." } },
    };

    [PostProcessBuild(100)]
    public static void OnPostProcessBuild(BuildTarget target, string path)
    {
        if (target != BuildTarget.iOS) return;

        // Info.plist izin yazıları (iPhone izin sorarken bunları gösterir).
        // iPhone bu yazıyı oyunun dilinden değil, TELEFONUN dilinden seçer.
        // Bu yüzden her dil için ayrı bir InfoPlist.strings dosyası yazıyoruz:
        // telefon Türkçeyse Türkçe, Almancaysa Almanca, diğer her dilde İngilizce çıkar.
        string plistPath = Path.Combine(path, "Info.plist");
        var plist = new PlistDocument();
        plist.ReadFromFile(plistPath);
        var root = plist.root;
        root.SetString("NSMicrophoneUsageDescription", Texts["en"][0]);
        root.SetString("NSSpeechRecognitionUsageDescription", Texts["en"][1]);
        var langs = root.CreateArray("CFBundleLocalizations");
        foreach (var l in Texts.Keys) langs.AddString(l);
        plist.WriteToFile(plistPath);

        string projPath = PBXProject.GetPBXProjectPath(path);
        var proj = new PBXProject();
        proj.ReadFromFile(projPath);

        // tr.lproj / en.lproj / de.lproj klasörleri ve içindeki InfoPlist.strings
        string mainTarget = proj.GetUnityMainTargetGuid();
        foreach (var kv in Texts)
        {
            string folder = kv.Key + ".lproj";
            string dir = Path.Combine(path, folder);
            Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, "InfoPlist.strings"),
                "\"NSMicrophoneUsageDescription\" = \"" + kv.Value[0] + "\";\n" +
                "\"NSSpeechRecognitionUsageDescription\" = \"" + kv.Value[1] + "\";\n",
                new System.Text.UTF8Encoding(false));
            if (!proj.ContainsFileByProjectPath(folder))
            {
                string guid = proj.AddFolderReference(folder, folder);
                proj.AddFileToBuild(mainTarget, guid);
            }
        }

        // Speech.framework
        string fw = proj.GetUnityFrameworkTargetGuid();
        proj.AddFrameworkToProject(fw, "Speech.framework", false);
        proj.AddFrameworkToProject(fw, "AVFoundation.framework", false);
        proj.WriteToFile(projPath);
    }
}
#endif
