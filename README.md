# Ollama Chat

A cross-platform chat application built with .NET MAUI that connects to a self-hosted [Ollama](https://ollama.com) instance. Provides a ChatGPT-like experience on **Windows** and **Android**.

![.NET MAUI](https://img.shields.io/badge/.NET_MAUI-10.0-blue)
![Platform](https://img.shields.io/badge/platform-Windows%20%7C%20Android-green)
![License](https://img.shields.io/badge/license-MIT-lightgrey)

## Features

- **Streaming responses** — Real-time token-by-token display with a thinking indicator
- **Model picker** — Select from all models installed on your Ollama server
- **Model management** — Browse the Ollama model library, pull new models with live progress, and delete installed models — all from the Settings tab
- **Multiple conversations** — Create, switch between, and delete conversations with persistent local history
- **Image support** — Attach images for multimodal models (e.g., LLaVA) with in-chat thumbnails
- **Response metrics** — See response time, token counts, tokens/sec, and GPU info on every reply
- **API key authentication** — Optional `X-API-Key` header for nginx-secured Ollama endpoints
- **System prompt** — Set a global system prompt for all new conversations
- **Enter key behavior** — Toggle between Enter-to-send and Enter-for-newline
- **Selectable text** — Copy any part of a conversation
- **Dark theme** — Modern dark UI

## Windows Screenshots

| Chat | Images |
|:---:|:---:|
| ![Chat](docimages/one.png) | ![Image](docimages/two.png) |

| Settings | Model Management |
|:---:|:---:|
| ![Settings](docimages/three.png) | ![Models](docimages/four.png) |

## Android Screenshots

| Chat | Settings | Model Management |
|:---:|:---:|:---:|
| ![Chat](docimages/aone.png) | ![Image](docimages/atwo.png) | ![Image](docimages/athree.png) |

---

## Requirements

### Software

| Requirement | Version |
|---|---|
| [Visual Studio 2022](https://visualstudio.microsoft.com/) | 17.8 or later |
| [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) | 10.0+ |
| .NET MAUI workload | Installed via Visual Studio or `dotnet workload install maui` |
| Windows App SDK | Included with Visual Studio MAUI workload |
| Android SDK | API 23+ (Android 6.0+), installed via Visual Studio |

### Ollama Server

You need a running [Ollama](https://ollama.com) instance accessible over the network. The app connects to the Ollama REST API (default port `11434`).

- **Known working version**: Ollama **0.23.2** (should work with any version supporting the `/api/chat` streaming endpoint, generally 0.1.0+)
- **Direct connection**: `http://<your-server>:11434`
- **Behind a reverse proxy (nginx)**: `https://<your-domain>/ollama`

#### Minimum Server Requirements

| Component | Minimum | Recommended |
|---|---|---|
| RAM | 8 GB | 16 GB+ |
| Disk | 10 GB free (per model) | SSD with 50 GB+ free |
| OS | Linux, macOS, or Windows | Linux (best GPU support) |

#### GPU Recommendations

A GPU is **not required** — Ollama can run on CPU only — but a CUDA-compatible NVIDIA GPU dramatically improves response speed.

| GPU VRAM | What You Can Run | Example GPUs |
|---|---|---|
| No GPU (CPU only) | Small models (1B–3B) | — |
| 2 GB | Small models (3B–7B, slow swapping) | NVIDIA Quadro P620 |
| 4 GB | 7B models comfortably | NVIDIA GTX 1650, T400 |
| 8 GB | 7B–14B models | NVIDIA RTX 3060, Tesla P4 |
| 16 GB | 14B–32B models | NVIDIA RTX 4080, Tesla T4 |
| 24 GB+ | 32B–70B models | NVIDIA RTX 3090/4090, A5000 |
| 48 GB+ | 70B+ models | NVIDIA A6000, dual-GPU setups |

> **Note:** Models larger than your VRAM will partially offload to CPU/RAM, which works but is significantly slower. When switching between models, Ollama unloads one and loads the other — on low-VRAM GPUs (2–4 GB), expect a 3–10 second delay during model swaps.

#### Supported GPU Platforms

- **NVIDIA** (CUDA) — Best supported. Requires [NVIDIA drivers](https://www.nvidia.com/Download/index.aspx) and CUDA toolkit. Most consumer (GeForce) and workstation (Quadro/Tesla) GPUs from Maxwell (2014+) onward are supported.
- **AMD** (ROCm) — Supported on Linux with ROCm 5.7+. See [Ollama AMD docs](https://github.com/ollama/ollama/blob/main/docs/gpu.md).
- **Apple Silicon** (Metal) — Natively supported on M1/M2/M3/M4 Macs with unified memory.

---

## Build & Deploy — Step by Step

### 1. Clone the repository

```bash
git clone https://github.com/ksaye/ollamaChat.git
cd ollamaChat
```

### 2. Install prerequisites

#### Option A: Visual Studio (recommended)

1. Open **Visual Studio Installer**
2. Under your VS 2022 installation, click **Modify**
3. Check the **.NET Multi-platform App UI development** workload
4. Click **Modify** to install

#### Option B: Command line

```bash
# Install the .NET 10 SDK from https://dotnet.microsoft.com/download/dotnet/10.0
# Then install the MAUI workload:
dotnet workload install maui
```

### 3. Open the solution

Open `OllamaChat.sln` in Visual Studio.

### 4. Build & Run on Windows

#### From Visual Studio

1. Set the target framework to **net10.0-windows10.0.19041.0** in the toolbar dropdown
2. Select **Windows Machine** as the debug target
3. Press **F5** (or click ▶ Start)

#### From the command line

```bash
cd OllamaChat
dotnet build -f net10.0-windows10.0.19041.0
dotnet run -f net10.0-windows10.0.19041.0
```

### 5. Build & Deploy on Android

#### From Visual Studio

1. Set the target framework to **net10.0-android** in the toolbar dropdown
2. Connect an Android device via USB (with USB debugging enabled) or start an Android emulator
3. Select your device/emulator as the debug target
4. Press **F5**

#### From the command line

```bash
# Build the APK
dotnet build -f net10.0-android

# Build and install directly to a connected device
dotnet build -f net10.0-android -t:Install

# Build a signed release APK
dotnet publish -f net10.0-android -c Release
```

The signed APK will be at:
```
bin/Release/net10.0-android/publish/com.ksaye.ollamachat-Signed.apk
```

---

## Configuration

All settings are configurable within the app under the **Settings** tab.

| Setting | Default | Description |
|---|---|---|
| Server URL | `http://localhost:11434` | Your Ollama server URL |
| API Key | *(pre-configured)* | `X-API-Key` header sent with all requests |
| GPU Name | *(empty)* | Displayed in response stats (e.g., "Quadro P620") |
| Enter sends message | On | When on, Enter sends the message; when off, Enter inserts a newline |
| System Prompt | *(empty)* | Injected as the first message in every new conversation |

### Connecting directly to Ollama (no reverse proxy)

Set the Server URL to:
```
http://<hostname-or-ip>:11434
```

Leave the API Key blank (Ollama doesn't require authentication by default).

### Securing with nginx (optional)

If your Ollama instance is behind nginx with API key authentication, add this to your nginx location block:

```nginx
location /ollama/ {
    if ($http_x_api_key != "YOUR_SECRET_KEY") {
        return 401;
    }
    proxy_pass http://localhost:11434/;
    proxy_set_header Host $host;
    proxy_buffering off;
}
```

Then set the Server URL to `https://your-domain/ollama` and enter your API key in Settings.

---

## Model Management

The Settings tab includes a **Model Management** section where you can:

1. **Browse** — Search the full Ollama model library (fetched live from ollama.com)
2. **Pull** — Download any model with a real-time progress bar (or type a model name manually)
3. **Delete** — Remove installed models you no longer need

Pulled models appear immediately in the model picker on the Chat tab.

---

## Architecture

```
OllamaChat.sln
└── OllamaChat/
    ├── Models/
    │   ├── ChatMessage.cs          Observable message model (text, images, stats)
    │   ├── Conversation.cs         Conversation with message list
    │   └── OllamaModel.cs          Ollama API DTOs (models, chat, pull)
    ├── Services/
    │   ├── OllamaService.cs        HTTP client: streaming chat, model management, GPU info
    │   └── ConversationService.cs  JSON file persistence for conversations
    ├── ViewModels/
    │   ├── ChatViewModel.cs        Chat logic, streaming, image attach, stats
    │   ├── ConversationListViewModel.cs  Conversation history
    │   └── SettingsViewModel.cs    Settings + model pull/delete
    ├── Views/
    │   ├── ChatPage.xaml/.cs       Main chat UI with model picker
    │   ├── ConversationListPage.xaml/.cs  History with swipe-to-delete
    │   └── SettingsPage.xaml/.cs   Settings form + model browser
    ├── Converters/
    │   └── Converters.cs           RoleToColorConverter, InvertBoolConverter
    ├── Platforms/
    │   ├── Android/                AndroidManifest, MainActivity
    │   └── Windows/                App.xaml, Package.appxmanifest
    ├── Resources/                  Styles, colors, icons, splash screen
    ├── App.xaml/.cs                Application entry point
    ├── AppShell.xaml/.cs           Tab navigation (Chat, History, Settings)
    └── MauiProgram.cs              DI registration for services & viewmodels
```

### Key Technologies

- [.NET MAUI](https://learn.microsoft.com/dotnet/maui/) — Cross-platform UI framework
- [CommunityToolkit.Mvvm](https://learn.microsoft.com/dotnet/communitytoolkit/mvvm/) — MVVM source generators (`[ObservableProperty]`, `[RelayCommand]`)
- [Ollama REST API](https://github.com/ollama/ollama/blob/main/docs/api.md) — Model management and chat completion with streaming

### Ollama API Endpoints Used

| Endpoint | Method | Purpose |
|---|---|---|
| `/api/tags` | GET | List installed models |
| `/api/chat` | POST | Chat completion (streaming) |
| `/api/ps` | GET | Running models & GPU/VRAM info |
| `/api/pull` | POST | Download a model (streaming progress) |
| `/api/delete` | DELETE | Remove an installed model |

---

## Troubleshooting

### "Cannot reach server"
- Verify your Ollama server is running: `curl http://<host>:11434/api/tags`
- Check the URL in Settings (include the port or path prefix)
- If using an API key, make sure it matches your nginx config

### Windows COM exception on startup
The project includes `<WindowsAppSDKSelfContained>true</WindowsAppSDKSelfContained>` in the csproj to avoid Windows App SDK COM registration errors. If you still see issues, ensure you have the latest Windows App SDK runtime installed.

### Slow responses / "Loading model, please wait..."
Ollama loads models into GPU/RAM on first use. If your GPU has limited VRAM (e.g., 2 GB), switching between models causes a swap delay of 3–10 seconds. This is normal.

### Android cleartext traffic
The Android manifest includes `android:usesCleartextTraffic="true"` to allow HTTP connections to local Ollama instances. For production, use HTTPS.

---

## License

MIT
