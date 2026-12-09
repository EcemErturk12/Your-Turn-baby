# Your turn, baby: Unity sürümü

Bu klasör oyunun Unity (C#) sürümü içindir. Web oyunu (`www/`) ve mevcut Android build (`android/`) olduğu gibi çalışmaya devam eder; bu klasör onlara dokunmaz.

Plan ve adım adım görevler: https://claude.ai/artifact/DGUQwjsefk7H2fVspj4QVe

## İlk kurulum (Adım 0)

Proje klasörü (`unity/YourTurnBaby/`) ve ilk C# kodları hazır. Unity Hub ile yeni proje oluşturmana gerek yok, var olanı açacaksın.

1. Unity Hub'dan **Unity 6.7 LTS**'i **Android Build Support** modülüyle kur.
2. Bilgisayarına bir kez: `git lfs install`
3. Repoyu klonla (ya da GitHub Desktop ile aç).
4. Unity Hub > **Projects** > **Add** (ya da "Open") > **Add project from disk** > `unity/YourTurnBaby` klasörünü seç.
5. Projeyi aç. İlk açılış birkaç dakika sürer; Unity eksik ayar dosyalarını kendisi oluşturur.
6. `git status` çalıştır: `Library/`, `Temp/`, `Logs/` listede görünmemeli. Unity'nin yeni oluşturduğu `Packages/`, `ProjectSettings/` ve `.meta` dosyalarını commit'le.

## İlk çalıştırma

1. Hierarchy panelinde sağ tık > **Create Empty**. Adını `Oyun` yap.
2. `Oyun` seçiliyken Inspector'da **Add Component** > `GameClock` yaz ve ekle.
3. Yine **Add Component** > `DebugPanel` ekle.
4. Üstteki **Play** düğmesine bas. Saat ilerler, görevler gelir, butonlarla görevleri yaparsın.
5. **File > Save** ile sahneyi `Assets/Scenes/Main.unity` olarak kaydet.

## Klasör düzeni (Assets içinde)

```
Assets/
  Art/        tasarımcının çizimleri (png, psb)
  Audio/      sesler (www/snd'den kopyalanacak)
  Prefabs/
  Scenes/
  Scripts/
    Core/     GameState, GameClock, SaveSystem
    Systems/  TaskManager, GrowthSystem, SchoolSystem...
    UI/
    MiniGames/
  Data/       ScriptableObject'ler (görevler, dersler)
```

## Kurallar

- `.meta` dosyalarını her zaman commit'le.
- Aynı sahneyi iki kişi aynı anda düzenlemesin.
- İmza anahtarı (`.jks`) asla repoya girmez.
