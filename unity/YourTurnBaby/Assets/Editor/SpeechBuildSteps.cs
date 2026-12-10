// ============================================================================
// SpeechBuildSteps.cs  -  Telefon derlemesinde konuşma tanıma ayarları
// ----------------------------------------------------------------------------
// Bu dosya sadece Unity editöründe, derleme sırasında çalışır. Oyunun içine
// girmez. Elle bir şey yapmana gerek yok.
//   Android: AndroidManifest'e mikrofon izni ve Android 11+ için konuşma
//            servisini görebilme satırı (<queries>) eklenir.
//   iOS    : Info.plist'e mikrofon ve konuşma tanıma izin açıklamaları,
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
    [PostProcessBuild(100)]
    public static void OnPostProcessBuild(BuildTarget target, string path)
    {
        if (target != BuildTarget.iOS) return;

        // Info.plist izin yazıları (iPhone izin sorarken bunları gösterir)
        string plistPath = Path.Combine(path, "Info.plist");
        var plist = new PlistDocument();
        plist.ReadFromFile(plistPath);
        var root = plist.root;
        if (!root.values.ContainsKey("NSMicrophoneUsageDescription"))
            root.SetString("NSMicrophoneUsageDescription", "Bebeğe kelime öğretirken sesini duymak için mikrofon kullanılır.");
        if (!root.values.ContainsKey("NSSpeechRecognitionUsageDescription"))
            root.SetString("NSSpeechRecognitionUsageDescription", "Söylediğin kelimeyi anlamak için konuşma tanıma kullanılır.");
        plist.WriteToFile(plistPath);

        // Speech.framework
        string projPath = PBXProject.GetPBXProjectPath(path);
        var proj = new PBXProject();
        proj.ReadFromFile(projPath);
        string fw = proj.GetUnityFrameworkTargetGuid();
        proj.AddFrameworkToProject(fw, "Speech.framework", false);
        proj.AddFrameworkToProject(fw, "AVFoundation.framework", false);
        proj.WriteToFile(projPath);
    }
}
#endif
