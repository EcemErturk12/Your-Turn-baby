# Your turn, baby: Unity sürümü

Bu klasör oyunun Unity (C#) sürümü içindir. Web oyunu (`www/`) ve mevcut Android build (`android/`) olduğu gibi çalışmaya devam eder; bu klasör onlara dokunmaz.

Plan ve adım adım görevler: https://claude.ai/artifact/DGUQwjsefk7H2fVspj4QVe

## İlk kurulum (Adım 0)

1. Unity Hub'ı kur, Hub'dan en güncel **Unity 6 LTS** sürümünü **Android Build Support** modülüyle kur.
2. Bilgisayarına bir kez: `git lfs install`
3. Unity Hub > **New project** > **Universal 2D** şablonu.
   - Project name: `YourTurnBaby`
   - Location: bu `unity` klasörü
   - Sonuç: `unity/YourTurnBaby/`
4. Projeyi açıp kapattıktan sonra `git status` çalıştır. `Library/`, `Temp/`, `Logs/` listede görünmemeli.
5. `unity/YourTurnBaby/` içindeki `Assets/`, `Packages/`, `ProjectSettings/` klasörlerini commit'le.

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
