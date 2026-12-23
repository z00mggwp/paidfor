# Contributing

- `src/Rules.cs` decides what is slow. It asks the computer nothing, so each rule has a test in `tests/Tests.cs`.
- `src/Probe.cs` asks Windows.
- `src/Window.cs` draws the receipt, `src/Words.cs` has the texts in English and Turkish.

```
powershell -ExecutionPolicy Bypass -File build.ps1 -Tests
build\tests.exe
build\paidfor.exe --picture build\window.png en
```

The compiler of Windows only knows C# 5, so no `$"..."` and no `?.`.

A false alarm is worse than a missing one: people will open their PC because of it. When Windows is not sure, leave the part out.
