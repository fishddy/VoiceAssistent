<p align="center"><img src="docs/AppIcon.png" alt="Voice Assistent icon" width="128"></p>

# Voice Assistent

[![release](https://img.shields.io/github/v/release/fishddy/VoiceAssistent)](https://github.com/fishddy/VoiceAssistent/releases/latest)
[![CI](https://github.com/fishddy/VoiceAssistent/actions/workflows/test.yml/badge.svg)](https://github.com/fishddy/VoiceAssistent/actions/workflows/test.yml)
[![downloads](https://img.shields.io/github/downloads/fishddy/VoiceAssistent/total)](https://github.com/fishddy/VoiceAssistent/releases)
![repo size](https://img.shields.io/github/repo-size/fishddy/VoiceAssistent)
![top language](https://img.shields.io/github/languages/top/fishddy/VoiceAssistent)

A Windows tray application that listens to a microphone for a wake phrase ("hey james"). When it hears it, a semi-transparent overlay with rounded corners appears on the main monitor and shows what you say. After a short pause, what you said is sent to ChatGPT and the answer appears right below it in the overlay. The overlay stays open until you say a close phrase ("thanks james" or "danke james"), then the app goes back to waiting for the wake phrase.

Speech recognition runs locally. Only the transcribed text is sent to ChatGPT.

## Download

No coding knowledge or .NET installation is needed to use the app on Windows 10 or 11 (64-bit):

1. Download `VoiceAssistent.exe` from the [latest release](https://github.com/fishddy/VoiceAssistent/releases/latest).
2. Double-click it.
3. If Windows shows "Windows protected your PC", click **More info**, then **Run anyway**. The app is not code-signed, so Windows warns about it.

The requirements below about a microphone, a speech recognizer and an internet connection still apply. The .NET SDK is only needed to build from source.

## Updates

When the downloaded `VoiceAssistent.exe` starts, it asks GitHub for the latest release. If that release is newer, it downloads the new `VoiceAssistent.exe`, checks it against the SHA-256 fingerprint GitHub lists for it, replaces itself and restarts. If the app's folder isn't writable, for example `Program Files`, the update goes to `%LOCALAPPDATA%\VoiceAssistent\App` instead, and the original copy hands over to that newer copy whenever it is started. A progress bar in the top right corner shows the download. If the check or download fails, for example without an internet connection, the current version simply keeps running.

Versions run with `dotnet run` or built without `PublishSingleFile` never update themselves. To publish an update, raise `<Version>` in `src/VoiceAssistent/VoiceAssistent.csproj`, merge it into `main` and push a tag with the same version, e.g. `git tag v1.5.0` and `git push origin v1.5.0`. The Release workflow then runs the tests, builds the single-file `VoiceAssistent.exe` and creates the GitHub release with it. It stops if the tag doesn't match the project version. The Test workflow runs the tests for every pull request and every push to `main`.

## Requirements

- Windows 10 or 11 (64-bit)
- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- A microphone
- At least one Windows speech recognizer for the wake phrase (Settings > Time & Language > Speech). The recognizer matching your Windows display language is used by default.
- An internet connection, for the one-time speech model download and for ChatGPT answers
- About 550 MB of disk space for the default speech model and about 130 MB for the two answer voices, all downloaded once on first start
- Speakers or headphones to hear the answers
- The Microsoft Edge WebView2 Runtime for ChatGPT answers. It is preinstalled on current Windows versions.
- Recommended: a graphics card with a Vulkan driver (any current NVIDIA, AMD or Intel GPU). Without one, speech recognition runs on the CPU and needs a smaller model.

## Getting started

```powershell
git clone https://github.com/fishddy/VoiceAssistent.git
```

```powershell
cd VoiceAssistent
```

```powershell
dotnet run --project src/VoiceAssistent
```

On first start the speech model and the answer voices are downloaded; a tray notification shows while that happens. After that, say "hey james", ask your question, and say "thanks james" or "danke james" to close the overlay. To ask a follow-up question in the same ChatGPT chat, say "hey james" again once the answer is there. The follow-up phrase can be changed separately from the wake phrase.

To run the tests:

```powershell
dotnet test
```

The app runs in the system tray. Right-click the tray icon for **Settings…** and **Exit**; double-clicking the icon also opens the settings.

## How it works

1. Audio is captured from the selected microphone (or the Windows default) and converted to 16 kHz mono.
2. The wake phrase is detected with the classic Windows speech engine (`System.Speech`). Because that engine also matches similar-sounding phrases, the recognized audio is then transcribed with Whisper, and the overlay only opens if the transcript contains one of the wake phrases as whole words.
3. After the wake phrase, speech is transcribed with [Whisper](https://github.com/openai/whisper) through [Whisper.net](https://github.com/sandrohanea/whisper.net). The text in the overlay is refreshed about once a second while you talk and finalized after a short pause.
4. When you stop talking for the configured pause, what you said is sent to ChatGPT as a single question. The answer appears below your question, in an indented card marked "ChatGPT", while it is being written. While ChatGPT is answering, anything you say is ignored, except the close phrase. The status line at the top shows "Listening…" with a pulsing dot while a question is taken, and a hint to say the follow-up phrase once the answer is complete. Then say the follow-up phrase ("hey james" by default) to ask a follow-up question in the same chat; it stops the answer being read aloud. Text after the follow-up phrase in the same sentence becomes part of the question, so "hey james, and what about Spain?" works in one go.
5. When the answer is complete, it is read aloud with a [Piper](https://github.com/rhasspy/piper) voice through [sherpa-onnx](https://github.com/k2-fsa/sherpa-onnx). This runs locally on the CPU and costs nothing. With the automatic setting, the German or English voice is picked from the words in the answer. Saying the close phrase stops the reading. Pronunciation comes from [espeak-ng](https://github.com/espeak-ng/espeak-ng), which sherpa-onnx includes under the GPL-3.0 license.

Models are stored in `%LOCALAPPDATA%\VoiceAssistent\Models`, and the answer voices in its `Voices` subfolder.

Whisper runs on the GPU through Vulkan when a Vulkan-capable graphics driver is installed and falls back to the CPU otherwise. On the CPU, the large models take many seconds per sentence; choose `Small` or `Base` in that case.

## ChatGPT

The app uses the free ChatGPT website, not the paid API. When the overlay opens, it starts an off-screen browser window (WebView2) with chatgpt.com, types your question into the page and reads the answer from it. The browser is closed again as soon as the answer is complete, so it uses no memory while the app waits for the wake phrase.

- Each time the overlay opens, a new ChatGPT conversation starts. Exactly one message is sent per overlay session: your question, preceded by the configured instructions, which ask ChatGPT to keep answers short.
- The browser window always stays hidden, so ChatGPT is used without logging in. If ChatGPT is not ready or does not answer, the reason is shown in the overlay.
- The browser profile (cookies and site data) is stored in `%LOCALAPPDATA%\VoiceAssistent\ChatGpt`.

Automating the ChatGPT website is not covered by OpenAI's terms of use, which only allow programmatic access through their API, so your ChatGPT account could be restricted. The page structure also changes from time to time; the element lookups are kept in `src/VoiceAssistent/Chat/ChatGptBridge.js` so they can be updated in one place.

## Settings window

The tray settings window changes the most common options:

- **Microphone**: the input device, with a live level meter to check that it picks up your voice.
- **Box position**: the screen corner and the distance from the screen edge.
- **Phrases**: the phrases that open the box, ask a follow-up question and close it, one per line.
- **ChatGPT**: the instructions sent with each question and the pause before sending.
- **Speech recognition**: the transcription language and the Whisper model. Larger models are more accurate but slower.
- **Spoken answers**: a checkbox to turn reading aloud on or off, whether answers are read in German, English or both, which German and English voice to use, and how loud they are.
- **Updates**: whether new versions are installed automatically when the app starts, and the installed version.

Saving restarts the listener with the new settings. Settings are saved to `%APPDATA%\VoiceAssistent\appsettings.json`. Once that file exists, it is used instead of the bundled defaults.

## Configuration file

The bundled defaults live in `appsettings.json` next to the executable (`src/VoiceAssistent/appsettings.json` in the source tree). Missing values fall back to their defaults; invalid values are reported on startup.

| Setting | Default | Description |
| --- | --- | --- |
| `Audio.InputDeviceId` | `null` | Windows endpoint ID of the microphone. `null`, or a device that is no longer connected, uses the Windows default recording device. |
| `Speech.WakePhraseCulture` | `null` | Language of the wake phrase recognizer, e.g. `de-DE`. `null` picks the installed one matching the Windows display language. |
| `Speech.WakePhrases` | `["hey james"]` | Phrases that open the overlay. Extra spellings can help recognizers of other languages match the pronunciation. At least one phrase must be spelled the way Whisper writes it (e.g. `hey james`), because the Whisper check compares the transcript with these phrases. |
| `Speech.WakePhraseMinimumConfidence` | `0.6` | Confidence (0 to 1) the Windows speech engine needs before the Whisper check runs. Lower it if the wake phrase is often missed. |
| `Speech.FollowUpPhrases` | `["hey james"]` | Phrases that start a follow-up question once an answer is complete. Text after the phrase in the same sentence becomes part of the question. Case and punctuation are ignored; the phrase must be whole words. |
| `Speech.ClosePhrases` | `["thanks james", "danke james"]` | The overlay closes when a transcribed sentence ends with one of these phrases. Case and punctuation are ignored; the phrase must be whole words. |
| `Speech.TranscriptionLanguage` | `null` | Whisper language code such as `de` or `en`, `auto` to detect it, or `null` for the Windows display language. |
| `Speech.TranscriptionModel` | `LargeV3Turbo` | `LargeV3Turbo`, `Medium`, `Small` or `Base`. |
| `Speech.ReadAnswersAloud` | `true` | Read ChatGPT's answers aloud. When `false`, no voices are downloaded. |
| `Speech.AnswerVoice` | `Automatic` | `Automatic` reads each answer with the German or English voice, depending on its words. `German` or `English` always uses that voice. When the answer gives no clear hint, the transcription language decides. |
| `Speech.GermanVoice` | `de_DE-thorsten-medium` | German voice: `de_DE-thorsten-medium`, `de_DE-thorsten-high`, `de_DE-karlsson-low`, `de_DE-pavoque-low`, `de_DE-kerstin-low`, `de_DE-ramona-low` or `de_DE-eva_k-x_low`. |
| `Speech.EnglishVoice` | `en_US-lessac-medium` | English voice: `en_US-lessac-medium`, `en_US-lessac-high`, `en_US-amy-medium`, `en_US-kristin-medium`, `en_US-ljspeech-medium`, `en_US-hfc_female-medium`, `en_US-ryan-medium`, `en_US-joe-medium`, `en_US-john-medium`, `en_US-norman-medium`, `en_US-bryce-medium`, `en_US-hfc_male-medium`, `en_GB-alba-medium`, `en_GB-cori-medium`, `en_GB-jenny_dioco-medium`, `en_GB-alan-medium` or `en_GB-northern_english_male-medium`. You can listen to them at the [Piper voice samples](https://rhasspy.github.io/piper-samples/). |
| `Speech.AnswerVolume` | `0.1` | Volume of the spoken answers, from `0` (silent) to `1` (full volume). It is relative to the Windows volume. |
| `Chat.Instructions` | Short-answer instructions | Text placed before the first message of each conversation. Empty sends no instructions. |
| `Chat.SendAfterPauseSeconds` | `1` | Seconds of silence after a finished sentence before it is sent (at most 10). |
| `Overlay.Corner` | `TopRight` | `TopLeft`, `TopRight`, `BottomLeft` or `BottomRight` of the main monitor's work area. |
| `Overlay.Margin` | `24` | Distance from the screen edges. |
| `Overlay.Width` | `460` | Overlay width. |
| `Overlay.MaxHeight` | `480` | Maximum height of the conversation area before it scrolls. |
| `Overlay.CornerRadius` | `16` | Rounding of the overlay corners. |
| `Overlay.BackgroundOpacity` | `0.85` | Background opacity from 0 (invisible) to 1 (solid). |
| `Overlay.FontSize` | `16` | Text font size. |
| `Updates.InstallAutomatically` | `true` | Install a newer release from GitHub when the app starts. Only the single-file `VoiceAssistent.exe` updates itself. |

Sizes are in device-independent pixels.
