// ============================================================================
// YTBSpeech.mm  -  iPhone konuşma tanıma (Apple Speech)
// ----------------------------------------------------------------------------
// SpeechInput.cs bu dosyadaki üç fonksiyonu çağırır:
//   _ytbSpeechAvailable  cihazda konuşma tanıma var mı
//   _ytbSpeechStart      izin iste, mikrofonu aç, dinlemeye başla
//   _ytbSpeechStop       dur
// Sonuçlar "SpeechInput" isimli Unity nesnesine UnitySendMessage ile gider:
//   OnNativePartial(yazı)  söylerken anlık tahmin
//   OnNativeFinal(yazı)    son hali
//   OnNativeError(neden)   izin yok / mikrofon açılamadı
//   OnNativeState(durum)   "listening" ya da "idle"
// Speech.framework'ü Xcode projesine Editor/SpeechBuildSteps.cs ekler.
// ============================================================================
#import <Foundation/Foundation.h>
#import <AVFoundation/AVFoundation.h>
#import <Speech/Speech.h>

extern "C" void UnitySendMessage(const char* obj, const char* method, const char* msg);

static SFSpeechRecognizer* ytbRec = nil;
static AVAudioEngine* ytbEngine = nil;
static SFSpeechAudioBufferRecognitionRequest* ytbReq = nil;
static SFSpeechRecognitionTask* ytbTask = nil;

static void YTBSend(const char* method, NSString* text)
{
    UnitySendMessage("SpeechInput", method, text ? [text UTF8String] : "");
}

static void YTBCleanup()
{
    if (ytbEngine) {
        [ytbEngine stop];
        [[ytbEngine inputNode] removeTapOnBus:0];
        ytbEngine = nil;
    }
    if (ytbReq) { [ytbReq endAudio]; ytbReq = nil; }
    if (ytbTask) { [ytbTask cancel]; ytbTask = nil; }
    // Oyunun seslerini normal çalmaya geri döndür
    [[AVAudioSession sharedInstance] setCategory:AVAudioSessionCategoryAmbient error:nil];
}

static void YTBBegin(NSString* lang)
{
    YTBCleanup();
    ytbRec = [[SFSpeechRecognizer alloc] initWithLocale:[NSLocale localeWithLocaleIdentifier:lang]];
    if (!ytbRec || !ytbRec.isAvailable) { YTBSend("OnNativeError", @"unavailable"); return; }

    AVAudioSession* session = [AVAudioSession sharedInstance];
    NSError* err = nil;
    [session setCategory:AVAudioSessionCategoryPlayAndRecord
                    mode:AVAudioSessionModeMeasurement
                 options:AVAudioSessionCategoryOptionDefaultToSpeaker | AVAudioSessionCategoryOptionMixWithOthers
                   error:&err];
    [session setActive:YES withOptions:AVAudioSessionSetActiveOptionNotifyOthersOnDeactivation error:&err];

    ytbEngine = [[AVAudioEngine alloc] init];
    ytbReq = [[SFSpeechAudioBufferRecognitionRequest alloc] init];
    ytbReq.shouldReportPartialResults = YES;

    AVAudioInputNode* input = [ytbEngine inputNode];
    AVAudioFormat* format = [input outputFormatForBus:0];
    SFSpeechAudioBufferRecognitionRequest* req = ytbReq;
    [input installTapOnBus:0 bufferSize:1024 format:format block:^(AVAudioPCMBuffer* buffer, AVAudioTime* when) {
        [req appendAudioPCMBuffer:buffer];
    }];
    [ytbEngine prepare];
    if (![ytbEngine startAndReturnError:&err]) {
        YTBCleanup();
        YTBSend("OnNativeError", @"engine");
        return;
    }
    YTBSend("OnNativeState", @"listening");

    ytbTask = [ytbRec recognitionTaskWithRequest:ytbReq resultHandler:^(SFSpeechRecognitionResult* result, NSError* error) {
        BOOL done = NO;
        if (result) {
            NSString* text = result.bestTranscription.formattedString;
            done = result.isFinal;
            dispatch_async(dispatch_get_main_queue(), ^{
                YTBSend(done ? "OnNativeFinal" : "OnNativePartial", text);
            });
        }
        if (error || done) {
            dispatch_async(dispatch_get_main_queue(), ^{
                YTBCleanup();
                YTBSend("OnNativeState", @"idle");
            });
        }
    }];
}

extern "C" {

bool _ytbSpeechAvailable()
{
    return NSClassFromString(@"SFSpeechRecognizer") != nil;
}

void _ytbSpeechStart(const char* lang)
{
    NSString* l = [NSString stringWithUTF8String:(lang ? lang : "tr-TR")];
    [SFSpeechRecognizer requestAuthorization:^(SFSpeechRecognizerAuthorizationStatus status) {
        dispatch_async(dispatch_get_main_queue(), ^{
            if (status != SFSpeechRecognizerAuthorizationStatusAuthorized) {
                YTBSend("OnNativeError", @"auth");
                return;
            }
            [[AVAudioSession sharedInstance] requestRecordPermission:^(BOOL granted) {
                dispatch_async(dispatch_get_main_queue(), ^{
                    if (!granted) { YTBSend("OnNativeError", @"mic"); return; }
                    YTBBegin(l);
                });
            }];
        });
    }];
}

void _ytbSpeechStop()
{
    // Sesi kesip son sonucu bekle; sonuç gelince temizlenir
    if (ytbEngine) {
        [ytbEngine stop];
        [[ytbEngine inputNode] removeTapOnBus:0];
        ytbEngine = nil;
    }
    if (ytbReq) [ytbReq endAudio];
}

}
