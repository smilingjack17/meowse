# meowse

meowse is an independent Windows desktop pet made for fun. It animates a small cat alongside a miniature keyboard and mouse. The cat follows typing and pointer movement, reacts to clicks, and naps when idle.

![Looping preview of the meowse desktop cat](media/meowse.gif)

<details>
<summary>Screenshot</summary>

![meowse desktop cat with its keyboard and mouse](media/meowse.png)

</details>

[Watch the demo (MP4)](media/meowse.mp4?raw=true) · [Download meowse.exe](https://github.com/smilingjack17/meowse/releases/latest/download/meowse.exe)

## Run on Windows

Download `meowse.exe` from the release and run it on Windows 10 or 11 x64 with .NET Framework 4.8. The app is portable. Right-click the cat or its tray icon for size, language, click-through, and input tracking controls.

## Input and privacy

meowse is not a keylogger. It receives Windows Raw Input while other apps are in focus so it can animate the corresponding keys and mouse controls. It keeps transient scan codes, button state, and motion in memory for animation. It does not reconstruct typed text, save a keyboard or mouse history, or send that data anywhere. The app has no network client or telemetry. It stores the selected language and any optional cat image locally.

Select **Pause input** from the tray menu to unregister keyboard and mouse input and clear the current input state.

meowse is a hobby project provided as-is. The Windows executable is unsigned. Downloading and using it are your responsibility. You can inspect the source and build the executable yourself.

## Build from source

Run `.\build-meowse.ps1 -Test` in PowerShell on Windows x64. The binary is written to `work\meowse.exe`.

## Türkçe

meowse, eğlence için yapılmış bağımsız bir Windows masaüstü kedisidir. Klavye ve fare hareketlerinize tepki verir. Sağ tık menüsünden dili, boyutu ve giriş takibini değiştirebilirsiniz.

meowse bir tuş kaydedici (keylogger) değildir. Animasyon için Windows Raw Input üzerinden geçici tuş, fare düğmesi ve hareket durumunu bellekte tutar. Yazdığınız metni oluşturmaz, giriş geçmişi kaydetmez ve bu verileri göndermez. Ağ bağlantısı ve telemetri kullanmaz. Dil tercihi ve seçtiğiniz isteğe bağlı kedi görseli yerel olarak saklanır.

**Giriş takibini duraklat** seçeneği klavye ve fare dinlemesini kapatıp geçici giriş durumunu temizler. Windows uygulaması imzasızdır ve olduğu gibi sunulur. İndirme ve kullanım sorumluluğu kullanıcıya aittir.
