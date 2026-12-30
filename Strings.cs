namespace RezaVoiceMixer
{
    internal sealed class Strings
    {
        public string Subtitle, MicStrip, GameStrip, PlayerStrip, MasterStrip;
        public string MicDevice, GameDevice, CableDevice, MonitorDevice;
        public string Mute, Bass, Mid, Treble, Gate, Compressor, Loop;
        public string ChooseFile, Play, Stop, Start, StopAll, Record, StopRecord;
        public string Monitor, MonitorVolume, SavePreset, LoadPreset, Language;
        public string CableMissing, DownloadCable, Ready, Running, Stopped;
        public string Help, NoDevice, CableMustBe, EchoWarning, ErrorPrefix;
        public string Recording, PresetSaved, PresetLoaded, FileChosen;
        public string HardwareInput, VirtualInput, VirtualInput2, HardwareOut, VirtualOut;
        public string HeadsetBus, DiscordBus, Menu, EngineOn, EngineOff;
        public string Recorder, Presets, Devices, RestartEngine, MonitorOn, SetupGuide;
        public string Input2, Input3, None, Mono, Solo, Pan, HardwareOutLabel;
        public string BusHeadset, BusOutput2, BusOutput3, BusDiscord, BusRecorder;
        public string Cassette, NoRecording;
        public string Input4, Input5, Virtual3, BusOutput4, BusOutput5, BusAlt;
        public string HardwareInputs, VirtualInputs, MasterBuses, Scene, DefaultScene;

        public static Strings English() => new Strings
        {
            Subtitle = "PRO STUDIO CONSOLE  •  48 kHz",
            MicStrip = "Microphone",
            GameStrip = "Game + Music",
            PlayerStrip = "Soundboard",
            MasterStrip = "Master",
            MicDevice = "Microphone device",
            GameDevice = "Capture sound from this output",
            CableDevice = "Output to Discord (virtual cable)",
            MonitorDevice = "Monitor output (headset)",
            Mute = "Mute",
            Bass = "LOW",
            Mid = "MID",
            Treble = "HI",
            Gate = "Noise gate",
            Compressor = "Compressor",
            Loop = "Loop",
            ChooseFile = "Choose file…",
            Play = "Play",
            Stop = "Stop",
            Start = "START",
            StopAll = "STOP",
            Record = "● Record mix",
            StopRecord = "■ Stop recording",
            Monitor = "Hear the mix (monitor) — careful, echo!",
            MonitorVolume = "Monitor volume",
            SavePreset = "Save preset",
            LoadPreset = "Load preset",
            Language = "Language",
            CableMissing = "VB-CABLE virtual cable is not installed. Install it, then reopen this app.",
            DownloadCable = "Download VB-CABLE (official site)",
            Ready = "Ready.",
            Running = "Live. In Discord set Input Device to CABLE Output.",
            Stopped = "Stopped.",
            Help =
                "Discord setup:\r\n" +
                "1) Install VB-CABLE (run Setup as administrator) and restart the PC.\r\n" +
                "2) Press START in this app.\r\n" +
                "3) Discord: Settings > Voice & Video > Input Device = CABLE Output.\r\n" +
                "4) Keep Discord Output Device on your headset.\r\n" +
                "5) Never set the Windows default output to CABLE Input, or it echoes.",
            NoDevice = "An audio device was not found. Check headset and microphone.",
            CableMustBe = "Output to Discord must be CABLE Input. Install VB-CABLE and reopen the app.",
            EchoWarning = "Do not capture game sound from CABLE Input, it echoes. Pick your headset output.",
            ErrorPrefix = "Error: ",
            Recording = "Recording the mix to WAV…",
            PresetSaved = "Preset saved.",
            PresetLoaded = "Preset loaded.",
            FileChosen = "File: ",
            HardwareInput = "HARDWARE INPUT 1",
            VirtualInput = "VIRTUAL INPUT",
            VirtualInput2 = "VIRTUAL INPUT 2",
            HardwareOut = "HARDWARE OUT",
            VirtualOut = "VIRTUAL OUT",
            HeadsetBus = "A1 · HEADSET",
            DiscordBus = "B1 · DISCORD",
            Menu = "Menu",
            EngineOn = "● Engine On",
            EngineOff = "○ Engine Off",
            Recorder = "● RECORDER",
            Presets = "Presets",
            Devices = "Devices",
            RestartEngine = "Restart Engine",
            MonitorOn = "MONITOR",
            SetupGuide = "Discord setup guide",
            Input2 = "Mic 2",
            Input3 = "Line",
            None = "— None —",
            Mono = "Mono",
            Solo = "Solo",
            Pan = "PAN",
            HardwareOutLabel = "Hardware Out",
            BusHeadset = "Headset",
            BusOutput2 = "Monitors",
            BusOutput3 = "Studio Out",
            BusDiscord = "Discord",
            BusRecorder = "Recorder",
            Cassette = "RECORDER / PLAYER",
            NoRecording = "No recording yet. Press the red record button first.",
            Input4 = "Line 2",
            Input5 = "Aux",
            Virtual3 = "Second Music",
            BusOutput4 = "HDMI Out",
            BusOutput5 = "Aux Out",
            BusAlt = "Stream Mix",
            HardwareInputs = "HARDWARE INPUTS",
            VirtualInputs = "VIRTUAL INPUTS",
            MasterBuses = "MASTER BUSES",
            Scene = "Scene",
            DefaultScene = "Default"
        };

        public static Strings Persian() => new Strings
        {
            Subtitle = "کنسول حرفه‌ای استودیو  •  48 kHz",
            MicStrip = "میکروفون",
            GameStrip = "بازی + آهنگ",
            PlayerStrip = "ساندبورد",
            MasterStrip = "خروجی اصلی",
            MicDevice = "دستگاه میکروفون",
            GameDevice = "صدای بازی و آهنگ از این خروجی گرفته می‌شه",
            CableDevice = "خروجی به دیسکورد (کابل مجازی)",
            MonitorDevice = "خروجی مانیتور (هدست)",
            Mute = "بی‌صدا",
            Bass = "بیس",
            Mid = "میانی",
            Treble = "زیر",
            Gate = "نویزگیر (گیت)",
            Compressor = "کمپرسور",
            Loop = "تکرار",
            ChooseFile = "انتخاب فایل…",
            Play = "پخش",
            Stop = "توقف",
            Start = "شروع",
            StopAll = "توقف",
            Record = "● ضبط میکس",
            StopRecord = "■ توقف ضبط",
            Monitor = "شنیدن میکس (مانیتور) — مواظب اکو باش!",
            MonitorVolume = "صدای مانیتور",
            SavePreset = "ذخیره پریست",
            LoadPreset = "بارگذاری پریست",
            Language = "زبان",
            CableMissing = "کابل مجازی VB-CABLE نصب نیست. اول نصبش کن، بعد این برنامه رو دوباره باز کن.",
            DownloadCable = "دانلود VB-CABLE از سایت رسمی",
            Ready = "آماده‌ست.",
            Running = "در حال پخشه. توی دیسکورد Input رو بذار روی CABLE Output.",
            Stopped = "متوقف شد.",
            Help =
                "راه‌اندازی دیسکورد:\r\n" +
                "۱) VB-CABLE رو نصب کن (Setup رو با Run as administrator اجرا کن) و سیستم رو ری‌استارت کن.\r\n" +
                "۲) توی این برنامه دکمه‌ی شروع رو بزن.\r\n" +
                "۳) توی دیسکورد: Settings ← Voice & Video ← Input Device رو بذار روی CABLE Output.\r\n" +
                "۴) Output Device دیسکورد همون هدست خودت بمونه.\r\n" +
                "۵) خروجی پیش‌فرض ویندوز رو روی CABLE Input نذار، وگرنه صدا برمی‌گرده و اکو می‌شه.",
            NoDevice = "یه دستگاه صدا پیدا نشد. هدست و میکروفون رو چک کن.",
            CableMustBe = "خروجی به دیسکورد باید CABLE Input باشه؛ VB-CABLE رو نصب کن و دوباره باز کن.",
            EchoWarning = "صدای بازی رو از CABLE Input نگیر، اکو می‌شه. خروجی هدستت رو انتخاب کن.",
            ErrorPrefix = "خطا: ",
            Recording = "در حال ضبط میکس روی فایل WAV…",
            PresetSaved = "پریست ذخیره شد.",
            PresetLoaded = "پریست بارگذاری شد.",
            FileChosen = "فایل: ",
            HardwareInput = "ورودی سخت‌افزاری ۱",
            VirtualInput = "ورودی مجازی",
            VirtualInput2 = "ورودی مجازی ۲",
            HardwareOut = "خروجی سخت‌افزاری",
            VirtualOut = "خروجی مجازی",
            HeadsetBus = "A1 · هدست",
            DiscordBus = "B1 · دیسکورد",
            Menu = "منو",
            EngineOn = "● موتور روشن",
            EngineOff = "○ موتور خاموش",
            Recorder = "● ضبط‌کننده",
            Presets = "پریست‌ها",
            Devices = "دستگاه‌ها",
            RestartEngine = "راه‌اندازی دوباره موتور",
            MonitorOn = "مانیتور",
            SetupGuide = "راهنمای راه‌اندازی دیسکورد",
            Input2 = "میکروفون ۲",
            Input3 = "لاین",
            None = "— هیچ‌کدام —",
            Mono = "مونو",
            Solo = "سولو",
            Pan = "پن",
            HardwareOutLabel = "خروجی سخت‌افزاری",
            BusHeadset = "هدست",
            BusOutput2 = "مانیتورها",
            BusOutput3 = "خروجی استودیو",
            BusDiscord = "دیسکورد",
            BusRecorder = "ضبط‌کننده",
            Cassette = "ضبط / پخش",
            NoRecording = "هنوز ضبطی نیست؛ اول دکمه‌ی قرمز ضبط رو بزن.",
            Input4 = "لاین ۲",
            Input5 = "ورودی کمکی",
            Virtual3 = "آهنگ دوم",
            BusOutput4 = "خروجی HDMI",
            BusOutput5 = "خروجی کمکی",
            BusAlt = "میکس استریم",
            HardwareInputs = "ورودی‌های سخت‌افزاری",
            VirtualInputs = "ورودی‌های مجازی",
            MasterBuses = "خروجی‌های اصلی",
            Scene = "صحنه",
            DefaultScene = "پیش‌فرض"
        };
    }
}
