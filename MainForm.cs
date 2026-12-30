using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using NAudio.CoreAudioApi;

namespace RezaVoiceMixer
{
    // Studio console in black and gold (Stitch design): five hardware
    // input strips and three virtual strips on the left, eight master
    // buses (A1-A5 physical, B1-B3 virtual) on the right, cassette
    // recorder and hardware-out selectors in the top bar.
    internal sealed class MainForm : Form
    {
        private const int Strips = 8;
        private const int Buses = 8;
        private static readonly string[] BusNames =
            { "A1", "A2", "A3", "A4", "A5", "B1", "B2", "B3" };
        private static readonly Color[] StripAccents =
        {
            Theme.Gold, Theme.Gold, Theme.Gold, Theme.Gold, Theme.Gold,
            Theme.Green, Theme.Blue, Color.FromArgb(210, 168, 255)
        };

        private readonly AudioEngine engine = new AudioEngine();
        private readonly MMDeviceEnumerator enumerator = new MMDeviceEnumerator();
        private readonly List<MMDevice> microphones = new List<MMDevice>();
        private readonly List<MMDevice> outputs = new List<MMDevice>();
        private Strings s = Strings.English();
        private string language = "en";
        private string playerFile;
        private string lastRecording;
        private bool loadingDevices;

        private Label subtitle, statusLabel, cableWarning, helpLabel, fileLabel;
        private Label engineLabel, hardwareOutLabel, cassetteLabel, languageLabel;
        private Label hardwareGroupLabel, virtualGroupLabel, masterGroupLabel;
        private Label counterLabel, footerLabel;
        private string sceneName;
        private DateTime recordStartedAt;
        private readonly Label[] stripHeaders = new Label[Strips];
        private readonly Label[] stripTitles = new Label[Strips];
        private readonly Label[] busTitles = new Label[Buses];
        private readonly Label[] busNames = new Label[Buses];
        private readonly Label[] busDeviceLabels = new Label[Buses];
        private ComboBox languageBox;
        private readonly ComboBox[] stripDeviceBoxes = new ComboBox[Strips];
        private readonly ComboBox[] busDeviceBoxes = new ComboBox[Buses];
        private readonly KnobControl[,] stripEqKnobs = new KnobControl[Strips, 3];
        private readonly KnobControl[] gateKnobs = new KnobControl[5];
        private readonly KnobControl[] compKnobs = new KnobControl[5];
        private readonly KnobControl[] panKnobs = new KnobControl[Strips];
        private readonly KnobControl[,] busEqKnobs = new KnobControl[Buses, 3];
        private readonly ToggleButton[] monoButtons = new ToggleButton[Strips];
        private readonly ToggleButton[] soloButtons = new ToggleButton[Strips];
        private readonly ToggleButton[] muteButtons = new ToggleButton[Strips];
        private readonly ToggleButton[,] routeButtons = new ToggleButton[Strips, Buses];
        private readonly ToggleButton[] busMuteButtons = new ToggleButton[Buses];
        private readonly FaderControl[] stripFaders = new FaderControl[Strips];
        private readonly MeterControl[] stripMeters = new MeterControl[Strips];
        private readonly FaderControl[] busFaders = new FaderControl[Buses];
        private readonly MeterControl[] busMeters = new MeterControl[Buses];
        private readonly float[] stripLevels = new float[Strips];
        private readonly float[] busLevels = new float[Buses];

        private Button startButton, menuButton, cableButton;
        private Button chooseFileButton, playFileButton, stopFileButton;
        private ToggleButton loopButton;
        private Button recordButton, savePresetButton, loadPresetButton;
        private Button devicesButton, restartButton;
        private Button cassetteRecord, cassettePlay, cassetteStop;
        private CassettePanel cassette;
        private ContextMenuStrip menu;
        private ToolStripMenuItem menuSave, menuLoad, menuGuide, menuCable;
        private Timer meterTimer;

        public MainForm()
        {
            Text = "Reza Voice Mixer";
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
            ClientSize = new Size(1940, 900);
            MinimumSize = new Size(1940, 900);
            BackColor = Theme.Back;
            ForeColor = Theme.TextMain;
            Font = new Font("Segoe UI", 9.5f);
            StartPosition = FormStartPosition.CenterScreen;

            var saved = Preset.Load(Preset.SettingsPath);
            language = saved.Language == "fa" ? "fa" : "en";

            BuildUi();
            LoadDevices(null);
            ApplyPreset(saved);
            ApplyLanguage();

            engine.Failed += message =>
            {
                if (IsDisposed) return;
                BeginInvoke((Action)(() =>
                {
                    engine.Stop();
                    UpdateStartButton();
                    SetStatus(s.ErrorPrefix + message);
                }));
            };
            engine.Player.Finished += () =>
            {
                if (!IsDisposed) BeginInvoke((Action)(() => playFileButton.Enabled = true));
            };

            meterTimer = new Timer { Interval = 60 };
            meterTimer.Tick += (sender, e) =>
            {
                for (int i = 0; i < Strips; i++)
                {
                    float peak = engine.Strips != null ? engine.Strips[i].Peak : 0;
                    stripLevels[i] = Math.Max(peak, stripLevels[i] * 0.82f);
                    stripMeters[i].Level = stripLevels[i];
                }
                for (int i = 0; i < Buses; i++)
                {
                    float peak = engine.Buses != null ? engine.Buses[i].Peak : 0;
                    busLevels[i] = Math.Max(peak, busLevels[i] * 0.82f);
                    busMeters[i].Level = busLevels[i];
                }
                bool recording = engine.Buses != null &&
                                 engine.Buses[AudioEngine.B2].Recording;
                if (recording)
                {
                    var elapsed = DateTime.Now - recordStartedAt;
                    counterLabel.Text = elapsed.ToString(@"hh\:mm\:ss") + "  •  WAV 48 kHz";
                    cassette.ReelAngle += 0.35f;
                    cassette.Invalidate();
                }
            };
            meterTimer.Start();

            FormClosing += (sender, e) =>
            {
                CollectPreset().Save(Preset.SettingsPath);
                engine.Dispose();
            };
        }

        // ---------------------------------------------------------- UI

        private void BuildUi()
        {
            var topBar = new SectionPanel
            {
                Size = new Size(1908, 86),
                Location = new Point(16, 8)
            };
            Controls.Add(topBar);
            var title = new Label
            {
                Text = "REZA MIXER",
                Font = new Font("Segoe UI", 24f, FontStyle.Bold),
                ForeColor = Theme.Gold,
                AutoSize = true,
                BackColor = Color.Transparent,
                Location = new Point(18, 8)
            };
            topBar.Controls.Add(title);
            subtitle = new Label
            {
                ForeColor = Theme.TextDim,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                AutoSize = false,
                Size = new Size(420, 22),
                BackColor = Color.Transparent,
                Location = new Point(20, 52)
            };
            topBar.Controls.Add(subtitle);

            BuildCassette(topBar);

            engineLabel = new Label
            {
                Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                ForeColor = Theme.TextDim,
                AutoSize = true,
                BackColor = Color.Transparent,
                Location = new Point(1314, 8)
            };
            topBar.Controls.Add(engineLabel);
            menuButton = FlatButton(1314, 36, 90, 34);
            menuButton.Click += (sender, e) =>
                menu.Show(menuButton, new Point(0, menuButton.Height));
            topBar.Controls.Add(menuButton);
            menu = new ContextMenuStrip { BackColor = Theme.Card, ForeColor = Theme.TextMain };
            menuSave = new ToolStripMenuItem();
            menuSave.Click += OnSavePreset;
            menuLoad = new ToolStripMenuItem();
            menuLoad.Click += OnLoadPreset;
            menuGuide = new ToolStripMenuItem();
            menuGuide.Click += (sender, e) =>
                MessageBox.Show(this, s.Help, "Reza Voice Mixer");
            menuCable = new ToolStripMenuItem();
            menuCable.Click += (sender, e) => OpenCableSite();
            menu.Items.AddRange(new ToolStripItem[] { menuSave, menuLoad, menuGuide, menuCable });

            languageLabel = new Label
            {
                ForeColor = Theme.Gold,
                AutoSize = true,
                BackColor = Color.Transparent,
                Location = new Point(1420, 44)
            };
            topBar.Controls.Add(languageLabel);
            languageBox = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Size = new Size(110, 28),
                Location = new Point(1484, 38),
                BackColor = Theme.Card,
                ForeColor = Theme.TextMain,
                FlatStyle = FlatStyle.Flat
            };
            languageBox.Items.AddRange(new object[] { "English", "فارسی" });
            languageBox.SelectedIndex = language == "fa" ? 1 : 0;
            languageBox.SelectedIndexChanged += (sender, e) =>
            {
                language = languageBox.SelectedIndex == 1 ? "fa" : "en";
                ApplyLanguage();
                CollectPreset().Save(Preset.SettingsPath);
            };
            topBar.Controls.Add(languageBox);

            startButton = new Button
            {
                Font = new Font("Segoe UI", 16f, FontStyle.Bold),
                Size = new Size(284, 66),
                Location = new Point(1610, 10),
                BackColor = Theme.Gold,
                ForeColor = Color.Black,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            startButton.FlatAppearance.BorderSize = 0;
            startButton.Click += (sender, e) => OnStartStop();
            topBar.Controls.Add(startButton);

            // Hardware Out / bus device selectors row.
            var outBar = new SectionPanel
            {
                Size = new Size(1908, 42),
                Location = new Point(16, 100)
            };
            Controls.Add(outBar);
            hardwareOutLabel = new Label
            {
                ForeColor = Theme.Gold,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                AutoSize = false,
                Size = new Size(150, 30),
                BackColor = Color.Transparent,
                Location = new Point(12, 8)
            };
            outBar.Controls.Add(hardwareOutLabel);
            for (int bus = 0; bus < Buses; bus++)
            {
                int x = 166 + bus * 217;
                busDeviceLabels[bus] = new Label
                {
                    Text = BusNames[bus],
                    ForeColor = bus >= 5 ? Theme.Gold : Theme.TextDim,
                    Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                    AutoSize = false,
                    Size = new Size(32, 28),
                    BackColor = Color.Transparent,
                    Location = new Point(x, 9)
                };
                outBar.Controls.Add(busDeviceLabels[bus]);
                int captured = bus;
                busDeviceBoxes[bus] = DeviceCombo(x + 34, 7, 176);
                busDeviceBoxes[bus].SelectedIndexChanged += (sender, e) =>
                    OnBusDeviceChanged(captured);
                outBar.Controls.Add(busDeviceBoxes[bus]);
            }

            hardwareGroupLabel = GroupLabel(16, 782);
            virtualGroupLabel = GroupLabel(806, 466);
            masterGroupLabel = GroupLabel(1288, 636);
            for (int strip = 0; strip < Strips; strip++)
                BuildStrip(strip);
            for (int bus = 0; bus < Buses; bus++)
                BuildBus(bus);

            // Bottom row.
            recordButton = FlatButton(16, 708, 220, 40);
            recordButton.Click += OnRecord;
            Controls.Add(recordButton);
            savePresetButton = FlatButton(248, 708, 170, 40);
            savePresetButton.Click += OnSavePreset;
            Controls.Add(savePresetButton);
            loadPresetButton = FlatButton(430, 708, 170, 40);
            loadPresetButton.Click += OnLoadPreset;
            Controls.Add(loadPresetButton);
            devicesButton = FlatButton(612, 708, 150, 40);
            devicesButton.Click += (sender, e) => LoadDevices(CollectPreset());
            Controls.Add(devicesButton);
            restartButton = FlatButton(774, 708, 200, 40);
            restartButton.Click += OnRestartEngine;
            Controls.Add(restartButton);
            var footer = new SectionPanel
            {
                Size = new Size(1908, 30),
                Location = new Point(16, 862)
            };
            Controls.Add(footer);
            footerLabel = new Label
            {
                ForeColor = Theme.TextDim,
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                AutoSize = false,
                Size = new Size(1500, 30),
                BackColor = Color.Transparent,
                TextAlign = ContentAlignment.MiddleLeft,
                Location = new Point(14, 0)
            };
            footer.Controls.Add(footerLabel);
            var credit = new Label
            {
                Text = "by Samdsr0971",
                ForeColor = Theme.Gold,
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                AutoSize = false,
                Size = new Size(200, 30),
                BackColor = Color.Transparent,
                TextAlign = ContentAlignment.MiddleRight,
                Location = new Point(1694, 0)
            };
            footer.Controls.Add(credit);

            cableWarning = new Label
            {
                ForeColor = Color.FromArgb(255, 170, 60),
                AutoSize = false,
                Size = new Size(1300, 28),
                Location = new Point(16, 756),
                Visible = false
            };
            Controls.Add(cableWarning);
            cableButton = FlatButton(1340, 752, 384, 34);
            cableButton.Visible = false;
            cableButton.Click += (sender, e) => OpenCableSite();
            Controls.Add(cableButton);

            statusLabel = new Label
            {
                ForeColor = Theme.TextDim,
                AutoSize = false,
                Size = new Size(1908, 26),
                Location = new Point(16, 790)
            };
            Controls.Add(statusLabel);
            helpLabel = new Label
            {
                ForeColor = Theme.TextDim,
                AutoSize = false,
                Size = new Size(1908, 44),
                Location = new Point(16, 816)
            };
            Controls.Add(helpLabel);
        }

        private void BuildCassette(Control parent)
        {
            cassette = new CassettePanel
            {
                Size = new Size(400, 78),
                Location = new Point(864, 4)
            };
            parent.Controls.Add(cassette);
            cassetteLabel = new Label
            {
                ForeColor = Theme.TextDim,
                Font = new Font("Segoe UI", 8f, FontStyle.Bold),
                AutoSize = false,
                Size = new Size(200, 16),
                TextAlign = ContentAlignment.MiddleCenter,
                Location = new Point(100, 2),
                BackColor = Color.Transparent
            };
            cassette.Controls.Add(cassetteLabel);
            counterLabel = new Label
            {
                Text = "00:00:00  •  WAV 48 kHz",
                ForeColor = Theme.Gold,
                Font = new Font("Consolas", 10f, FontStyle.Bold),
                AutoSize = false,
                Size = new Size(200, 20),
                TextAlign = ContentAlignment.MiddleCenter,
                Location = new Point(100, 20),
                BackColor = Color.Transparent
            };
            cassette.Controls.Add(counterLabel);
            cassetteRecord = new Button
            {
                Text = "●",
                Font = new Font("Segoe UI", 12f, FontStyle.Bold),
                Size = new Size(52, 30),
                Location = new Point(124, 46),
                BackColor = Theme.ControlBack,
                ForeColor = Theme.Red,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            cassetteRecord.FlatAppearance.BorderColor = Theme.CardEdge;
            cassetteRecord.Click += OnRecord;
            cassette.Controls.Add(cassetteRecord);
            cassettePlay = CassetteButton("▶", 182);
            cassettePlay.Click += OnCassettePlay;
            cassetteStop = CassetteButton("■", 240);
            cassetteStop.Click += (sender, e) =>
            {
                engine.Player.Stop();
                playFileButton.Enabled = true;
                if (engine.Buses != null && engine.Buses[AudioEngine.B2].Recording)
                    OnRecord(sender, e);
            };
        }

        private Button CassetteButton(string text, int x)
        {
            var button = new Button
            {
                Text = text,
                Font = new Font("Segoe UI", 11f, FontStyle.Bold),
                Size = new Size(52, 30),
                Location = new Point(x, 46),
                BackColor = Theme.ControlBack,
                ForeColor = Theme.Gold,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            button.FlatAppearance.BorderColor = Theme.CardEdge;
            cassette.Controls.Add(button);
            return button;
        }

        private void BuildStrip(int strip)
        {
            var card = new StripCard
            {
                Accent = StripAccents[strip],
                Size = new Size(150, 534),
                Location = new Point(16 + strip * 158, 170)
            };
            Controls.Add(card);

            stripHeaders[strip] = CenterLabel(card, 8, 8f, Theme.TextDim, true);
            stripTitles[strip] = CenterLabel(card, 26, 11.5f, StripAccents[strip], true);

            if (strip == 6)
            {
                chooseFileButton = FlatButton(6, 54, 138, 28);
                chooseFileButton.Font = new Font("Segoe UI", 8.5f);
                chooseFileButton.Click += OnChooseFile;
                card.Controls.Add(chooseFileButton);
                fileLabel = new Label
                {
                    ForeColor = Theme.TextDim,
                    Font = new Font("Segoe UI", 7.5f),
                    AutoSize = false,
                    Size = new Size(138, 26),
                    TextAlign = ContentAlignment.MiddleCenter,
                    Location = new Point(6, 84)
                };
                card.Controls.Add(fileLabel);
                playFileButton = FlatButton(6, 112, 44, 28);
                playFileButton.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
                playFileButton.Click += OnPlayFile;
                card.Controls.Add(playFileButton);
                stopFileButton = FlatButton(53, 112, 44, 28);
                stopFileButton.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
                stopFileButton.Click += (sender, e) =>
                {
                    engine.Player.Stop();
                    playFileButton.Enabled = true;
                };
                card.Controls.Add(stopFileButton);
                loopButton = new ToggleButton
                {
                    Size = new Size(44, 28),
                    Location = new Point(100, 112),
                    Font = new Font("Segoe UI", 8.5f, FontStyle.Bold)
                };
                loopButton.Toggled += (sender, e) => PushSettings();
                card.Controls.Add(loopButton);
            }
            else
            {
                stripDeviceBoxes[strip] = DeviceCombo(6, 54, 138);
                stripDeviceBoxes[strip].Font = new Font("Segoe UI", 8f);
                card.Controls.Add(stripDeviceBoxes[strip]);
            }

            int knobY = strip == 6 ? 140 : 88;
            if (strip < 5)
            {
                gateKnobs[strip] = Knob(card, 4, knobY, -60, -10, -60, StripAccents[strip]);
                compKnobs[strip] = Knob(card, 52, knobY, 0, 100, 0, StripAccents[strip]);
            }
            panKnobs[strip] = Knob(card, strip < 5 ? 100 : 52, knobY, -50, 50, 0, StripAccents[strip]);

            int eqY = knobY + 68;
            for (int band = 0; band < 3; band++)
                stripEqKnobs[strip, band] =
                    Knob(card, 4 + band * 48, eqY, -12, 12, 0, StripAccents[strip]);

            int chipY = eqY + 72;
            monoButtons[strip] = Chip(card, 4, chipY);
            soloButtons[strip] = Chip(card, 52, chipY);
            muteButtons[strip] = Chip(card, 100, chipY);
            muteButtons[strip].Accent = Theme.Red;

            int faderY = chipY + 36;
            stripMeters[strip] = new MeterControl
            {
                Size = new Size(13, strip == 6 ? 118 : 146),
                Location = new Point(48, faderY)
            };
            card.Controls.Add(stripMeters[strip]);
            stripFaders[strip] = new FaderControl
            {
                Accent = StripAccents[strip],
                Size = new Size(46, strip == 6 ? 118 : 146),
                Location = new Point(66, faderY)
            };
            stripFaders[strip].ValueChanged += (sender, e) => PushSettings();
            card.Controls.Add(stripFaders[strip]);

            for (int bus = 0; bus < Buses; bus++)
            {
                int capturedBus = bus;
                var button = new ToggleButton
                {
                    Text = BusNames[bus],
                    Size = new Size(32, 26),
                    Location = new Point(6 + (bus % 4) * 35, 466 + (bus / 4) * 30),
                    Font = new Font("Segoe UI", 8.5f, FontStyle.Bold)
                };
                button.Toggled += (sender, e) => PushSettings();
                routeButtons[strip, capturedBus] = button;
                card.Controls.Add(button);
            }
        }

        private void BuildBus(int bus)
        {
            var card = new StripCard
            {
                Accent = bus >= 5 ? Theme.Gold : Theme.GoldDim,
                Size = new Size(68, 534),
                Location = new Point(1288 + bus * 76, 170)
            };
            Controls.Add(card);

            busTitles[bus] = new Label
            {
                Text = BusNames[bus],
                Font = new Font("Segoe UI", 13f, FontStyle.Bold),
                ForeColor = Theme.Gold,
                AutoSize = false,
                Size = new Size(68, 24),
                TextAlign = ContentAlignment.MiddleCenter,
                Location = new Point(0, 8)
            };
            card.Controls.Add(busTitles[bus]);
            busNames[bus] = new Label
            {
                Font = new Font("Segoe UI", 7.5f),
                ForeColor = Theme.TextDim,
                AutoSize = false,
                Size = new Size(68, 28),
                TextAlign = ContentAlignment.MiddleCenter,
                Location = new Point(0, 34)
            };
            card.Controls.Add(busNames[bus]);

            for (int band = 0; band < 3; band++)
                busEqKnobs[bus, band] = Knob(card, 8, 66 + band * 68, -12, 12, 0, Theme.Gold);

            busMeters[bus] = new MeterControl
            {
                Size = new Size(12, 150),
                Location = new Point(10, 282)
            };
            card.Controls.Add(busMeters[bus]);
            busFaders[bus] = new FaderControl
            {
                Size = new Size(40, 150),
                Location = new Point(26, 282)
            };
            busFaders[bus].ValueChanged += (sender, e) => PushSettings();
            card.Controls.Add(busFaders[bus]);

            busMuteButtons[bus] = new ToggleButton
            {
                Accent = Theme.Red,
                Size = new Size(56, 30),
                Location = new Point(6, 466),
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold)
            };
            busMuteButtons[bus].Toggled += (sender, e) => PushSettings();
            card.Controls.Add(busMuteButtons[bus]);
        }

        private Label CenterLabel(Control parent, int y, float size, Color color, bool bold)
        {
            var label = new Label
            {
                Font = new Font("Segoe UI", size, bold ? FontStyle.Bold : FontStyle.Regular),
                ForeColor = color,
                AutoSize = false,
                Size = new Size(parent.Width, 20),
                TextAlign = ContentAlignment.MiddleCenter,
                Location = new Point(0, y)
            };
            parent.Controls.Add(label);
            return label;
        }

        private ComboBox DeviceCombo(int x, int y, int width)
        {
            return new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                DropDownWidth = 300,
                Size = new Size(width, 26),
                Location = new Point(x, y),
                BackColor = Theme.Back,
                ForeColor = Theme.TextMain,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 8.5f)
            };
        }

        private KnobControl Knob(Control parent, int x, int y, int min, int max,
            int defaultValue, Color accent)
        {
            var knob = new KnobControl
            {
                Minimum = min,
                Maximum = max,
                DefaultValue = defaultValue,
                Accent = accent,
                Size = new Size(46, 64),
                Location = new Point(x, y)
            };
            knob.SetValueQuiet(defaultValue);
            knob.ValueChanged += (sender, e) => PushSettings();
            parent.Controls.Add(knob);
            return knob;
        }

        private ToggleButton Chip(Control parent, int x, int y)
        {
            var chip = new ToggleButton
            {
                Size = new Size(44, 28),
                Location = new Point(x, y),
                Font = new Font("Segoe UI", 8f, FontStyle.Bold)
            };
            chip.Toggled += (sender, e) => PushSettings();
            parent.Controls.Add(chip);
            return chip;
        }

        private Button FlatButton(int x, int y, int width, int height)
        {
            var button = new Button
            {
                Size = new Size(width, height),
                Location = new Point(x, y),
                BackColor = Theme.Card,
                ForeColor = Theme.Gold,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            button.FlatAppearance.BorderColor = Theme.GoldDim;
            return button;
        }

        private Label GroupLabel(int x, int width)
        {
            var label = new Label
            {
                ForeColor = Theme.Gold,
                Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                AutoSize = false,
                Size = new Size(width, 22),
                TextAlign = ContentAlignment.MiddleCenter,
                Location = new Point(x, 146)
            };
            Controls.Add(label);
            return label;
        }

        private static void OpenCableSite() =>
            Process.Start(new ProcessStartInfo("https://vb-audio.com/Cable/")
                { UseShellExecute = true });

        // ------------------------------------------------------- devices

        private void LoadDevices(Preset keep)
        {
            loadingDevices = true;
            microphones.Clear();
            outputs.Clear();
            foreach (var device in enumerator.EnumerateAudioEndPoints(DataFlow.Capture, DeviceState.Active))
                microphones.Add(device);
            foreach (var device in enumerator.EnumerateAudioEndPoints(DataFlow.Render, DeviceState.Active))
                outputs.Add(device);

            for (int strip = 0; strip < Strips; strip++)
            {
                var box = stripDeviceBoxes[strip];
                if (box == null) continue;
                box.Items.Clear();
                if (strip >= 1 && strip <= 4 || strip == 7)
                    box.Items.Add(s.None);
                var list = strip < 5 ? microphones : outputs;
                foreach (var device in list)
                    box.Items.Add(device.FriendlyName);
            }
            for (int bus = 0; bus < Buses; bus++)
            {
                var box = busDeviceBoxes[bus];
                box.Items.Clear();
                if (bus != 0 && bus != AudioEngine.B1)
                    box.Items.Add(s.None);
                foreach (var device in outputs)
                    box.Items.Add(device.FriendlyName);
            }

            int cableIndex = outputs.FindIndex(d =>
                d.FriendlyName.IndexOf("CABLE Input", StringComparison.OrdinalIgnoreCase) >= 0);
            cableWarning.Visible = cableIndex < 0;
            cableButton.Visible = cableIndex < 0;

            if (keep != null)
            {
                ApplyDeviceSelections(keep);
            }
            else
            {
                SelectDefault(stripDeviceBoxes[0], microphones, DataFlow.Capture, false);
                for (int strip = 1; strip <= 4; strip++)
                    stripDeviceBoxes[strip].SelectedIndex = 0; // None
                SelectDefault(stripDeviceBoxes[5], outputs, DataFlow.Render, false);
                stripDeviceBoxes[7].SelectedIndex = 0; // None
                SelectDefault(busDeviceBoxes[0], outputs, DataFlow.Render, false);
                for (int bus = 1; bus < Buses; bus++)
                    if (bus != AudioEngine.B1)
                        busDeviceBoxes[bus].SelectedIndex = 0; // None
                busDeviceBoxes[AudioEngine.B1].SelectedIndex =
                    cableIndex >= 0 ? cableIndex : (outputs.Count > 0 ? 0 : -1);
            }
            loadingDevices = false;
        }

        private void SelectDefault(ComboBox box, List<MMDevice> devices, DataFlow flow, bool hasNone)
        {
            if (box.Items.Count == 0) return;
            try
            {
                var fallback = enumerator.GetDefaultAudioEndpoint(flow, Role.Multimedia);
                int index = devices.FindIndex(d => d.ID == fallback.ID);
                box.SelectedIndex = index >= 0 ? index + (hasNone ? 1 : 0) : 0;
            }
            catch { box.SelectedIndex = 0; }
        }

        private MMDevice SelectedStripDevice(int strip)
        {
            var box = stripDeviceBoxes[strip];
            if (box == null || box.SelectedIndex < 0) return null;
            bool hasNone = strip >= 1 && strip <= 4 || strip == 7;
            int index = box.SelectedIndex - (hasNone ? 1 : 0);
            var list = strip < 5 ? microphones : outputs;
            return index >= 0 && index < list.Count ? list[index] : null;
        }

        private MMDevice SelectedBusDevice(int bus)
        {
            var box = busDeviceBoxes[bus];
            if (box.SelectedIndex < 0) return null;
            bool hasNone = bus != 0 && bus != AudioEngine.B1;
            int index = box.SelectedIndex - (hasNone ? 1 : 0);
            return index >= 0 && index < outputs.Count ? outputs[index] : null;
        }

        private void OnBusDeviceChanged(int bus)
        {
            if (loadingDevices || !engine.Running) return;
            var device = SelectedBusDevice(bus);
            if (bus == AudioEngine.B1 &&
                (device == null || device.FriendlyName.IndexOf(
                    "CABLE Input", StringComparison.OrdinalIgnoreCase) < 0))
            {
                SetStatus(s.CableMustBe);
                return;
            }
            try { engine.SetBusDevice(bus, device); }
            catch (Exception ex) { SetStatus(s.ErrorPrefix + ex.Message); }
        }

        // ------------------------------------------------------ language

        private void ApplyLanguage()
        {
            s = language == "fa" ? Strings.Persian() : Strings.English();
            bool fa = language == "fa";
            subtitle.Text = s.Subtitle;
            menuButton.Text = s.Menu;
            menuSave.Text = s.SavePreset;
            menuLoad.Text = s.LoadPreset;
            menuGuide.Text = s.SetupGuide;
            menuCable.Text = s.DownloadCable;
            languageLabel.Text = s.Language;
            hardwareOutLabel.Text = s.HardwareOutLabel;
            cassetteLabel.Text = s.Cassette;
            hardwareGroupLabel.Text = s.HardwareInputs;
            virtualGroupLabel.Text = s.VirtualInputs;
            masterGroupLabel.Text = s.MasterBuses;
            UpdateFooter();

            string[] headers =
            {
                s.HardwareInput,
                fa ? "ورودی سخت‌افزاری ۲" : "HARDWARE INPUT 2",
                fa ? "ورودی سخت‌افزاری ۳" : "HARDWARE INPUT 3",
                fa ? "ورودی سخت‌افزاری ۴" : "HARDWARE INPUT 4",
                fa ? "ورودی سخت‌افزاری ۵" : "HARDWARE INPUT 5",
                s.VirtualInput + " (VAIO)",
                s.VirtualInput2 + " (AUX)",
                fa ? "ورودی مجازی ۳" : "VIRTUAL INPUT 3"
            };
            string[] titles =
            {
                s.MicStrip, s.Input2, s.Input3, s.Input4, s.Input5,
                s.GameStrip, s.PlayerStrip, s.Virtual3
            };
            for (int strip = 0; strip < Strips; strip++)
            {
                stripHeaders[strip].Text = headers[strip];
                stripTitles[strip].Text = titles[strip];
                monoButtons[strip].Text = s.Mono;
                soloButtons[strip].Text = s.Solo;
                muteButtons[strip].Text = s.Mute;
                panKnobs[strip].Caption = s.Pan;
                panKnobs[strip].Invalidate();
                stripEqKnobs[strip, 0].Caption = s.Bass;
                stripEqKnobs[strip, 1].Caption = s.Mid;
                stripEqKnobs[strip, 2].Caption = s.Treble;
                for (int band = 0; band < 3; band++)
                    stripEqKnobs[strip, band].Invalidate();
                if (strip < 5)
                {
                    gateKnobs[strip].Caption = fa ? "گیت" : "GATE";
                    compKnobs[strip].Caption = fa ? "کمپ" : "COMP";
                    gateKnobs[strip].Invalidate();
                    compKnobs[strip].Invalidate();
                }
            }
            string[] busNameTexts =
            {
                s.BusHeadset, s.BusOutput2, s.BusOutput3, s.BusOutput4,
                s.BusOutput5, s.BusDiscord, s.BusRecorder, s.BusAlt
            };
            for (int bus = 0; bus < Buses; bus++)
            {
                busNames[bus].Text = busNameTexts[bus];
                busMuteButtons[bus].Text = s.Mute;
                busEqKnobs[bus, 0].Caption = s.Bass;
                busEqKnobs[bus, 1].Caption = s.Mid;
                busEqKnobs[bus, 2].Caption = s.Treble;
                for (int band = 0; band < 3; band++)
                    busEqKnobs[bus, band].Invalidate();
            }

            chooseFileButton.Text = s.ChooseFile;
            playFileButton.Text = s.Play;
            stopFileButton.Text = s.Stop;
            loopButton.Text = s.Loop;
            savePresetButton.Text = s.SavePreset;
            loadPresetButton.Text = s.LoadPreset;
            devicesButton.Text = s.Devices;
            restartButton.Text = s.RestartEngine;
            cableWarning.Text = s.CableMissing;
            cableButton.Text = s.DownloadCable;
            helpLabel.Text = s.Help;
            fileLabel.Text = playerFile == null ? "" : s.FileChosen + Path.GetFileName(playerFile);
            SyncRecordButtons();
            UpdateStartButton();
            if (!engine.Running) SetStatus(s.Ready);
        }

        // -------------------------------------------------------- engine

        private void PushSettings()
        {
            if (engine.Strips == null) return;
            bool anySolo = false;
            for (int strip = 0; strip < Strips; strip++)
                anySolo |= soloButtons[strip].On;

            for (int strip = 0; strip < Strips; strip++)
            {
                var processor = engine.Strips[strip];
                processor.Volume = stripFaders[strip].Value / 100f;
                processor.Muted = muteButtons[strip].On;
                processor.SoloMuted = anySolo && !soloButtons[strip].On;
                processor.Mono = monoButtons[strip].On;
                processor.Pan = panKnobs[strip].Value / 50f;
                processor.SetEq(stripEqKnobs[strip, 0].Value,
                    stripEqKnobs[strip, 1].Value, stripEqKnobs[strip, 2].Value);
                if (strip < 5)
                {
                    processor.GateThresholdDb = gateKnobs[strip].Value;
                    processor.CompAmount = compKnobs[strip].Value / 100f;
                }
                for (int bus = 0; bus < Buses; bus++)
                    processor.Route[bus] = routeButtons[strip, bus].On;
            }
            engine.Player.Loop = loopButton.On;
            if (engine.Buses != null)
            {
                for (int bus = 0; bus < Buses; bus++)
                {
                    engine.Buses[bus].Volume = busFaders[bus].Value / 100f;
                    engine.Buses[bus].Muted = busMuteButtons[bus].On;
                    engine.Buses[bus].SetEq(busEqKnobs[bus, 0].Value,
                        busEqKnobs[bus, 1].Value, busEqKnobs[bus, 2].Value);
                }
            }
        }

        private void OnStartStop()
        {
            if (engine.Running)
            {
                engine.Stop();
                SyncRecordButtons();
                UpdateStartButton();
                SetStatus(s.Stopped);
                return;
            }
            StartEngine();
        }

        private void OnRestartEngine(object sender, EventArgs e)
        {
            if (engine.Running) engine.Stop();
            StartEngine();
        }

        private void StartEngine()
        {
            var game = SelectedStripDevice(5);
            var second = SelectedStripDevice(7);
            var cable = SelectedBusDevice(AudioEngine.B1);
            if (game == null || cable == null)
            {
                SetStatus(s.NoDevice);
                return;
            }
            if (cable.FriendlyName.IndexOf("CABLE Input", StringComparison.OrdinalIgnoreCase) < 0)
            {
                SetStatus(s.CableMustBe);
                return;
            }
            var b3 = SelectedBusDevice(AudioEngine.B3);
            if (game.ID == cable.ID || (second != null && second.ID == cable.ID) ||
                (b3 != null && (b3.ID == game.ID || b3.ID == cable.ID ||
                                (second != null && b3.ID == second.ID))))
            {
                SetStatus(s.EchoWarning);
                return;
            }
            try
            {
                var hardware = new MMDevice[5];
                for (int i = 0; i < 5; i++)
                    hardware[i] = SelectedStripDevice(i);
                var buses = new MMDevice[Buses];
                for (int bus = 0; bus < Buses; bus++)
                    buses[bus] = SelectedBusDevice(bus);
                engine.Start(hardware, game, second, buses);
                PushSettings();
                UpdateStartButton();
                SetStatus(s.Running);
            }
            catch (Exception ex)
            {
                engine.Stop();
                UpdateStartButton();
                SetStatus(s.ErrorPrefix + ex.Message);
            }
        }

        private void UpdateStartButton()
        {
            startButton.Text = engine.Running ? s.StopAll : s.Start;
            startButton.BackColor = engine.Running ? Color.FromArgb(180, 60, 50) : Theme.Gold;
            startButton.ForeColor = engine.Running ? Color.White : Color.Black;
            engineLabel.Text = engine.Running ? s.EngineOn : s.EngineOff;
            engineLabel.ForeColor = engine.Running ? Theme.Green : Theme.TextDim;
            for (int strip = 0; strip < Strips; strip++)
                if (stripDeviceBoxes[strip] != null)
                    stripDeviceBoxes[strip].Enabled = !engine.Running;
            devicesButton.Enabled = !engine.Running;
        }

        // ------------------------------------------------------- actions

        private void OnChooseFile(object sender, EventArgs e)
        {
            using (var dialog = new OpenFileDialog
            {
                Filter = "Audio files|*.mp3;*.wav;*.wma;*.m4a;*.aac;*.flac|All files|*.*"
            })
            {
                if (dialog.ShowDialog(this) == DialogResult.OK)
                {
                    playerFile = dialog.FileName;
                    fileLabel.Text = s.FileChosen + Path.GetFileName(playerFile);
                }
            }
        }

        private void OnPlayFile(object sender, EventArgs e)
        {
            if (playerFile == null) { OnChooseFile(sender, e); if (playerFile == null) return; }
            if (!engine.Running) { SetStatus(s.Ready); return; }
            try
            {
                engine.Player.Loop = loopButton.On;
                engine.Player.Play(playerFile);
                playFileButton.Enabled = false;
            }
            catch (Exception ex) { SetStatus(s.ErrorPrefix + ex.Message); }
        }

        private void OnCassettePlay(object sender, EventArgs e)
        {
            if (lastRecording == null || !File.Exists(lastRecording))
            {
                SetStatus(s.NoRecording);
                return;
            }
            if (!engine.Running) { SetStatus(s.Ready); return; }
            try
            {
                engine.Player.Loop = false;
                engine.Player.Play(lastRecording);
                SetStatus(s.FileChosen + Path.GetFileName(lastRecording));
            }
            catch (Exception ex) { SetStatus(s.ErrorPrefix + ex.Message); }
        }

        private void OnRecord(object sender, EventArgs e)
        {
            var recorder = engine.Buses != null ? engine.Buses[AudioEngine.B2] : null;
            if (recorder != null && recorder.Recording)
            {
                recorder.StopRecording();
                counterLabel.Text = "00:00:00  •  WAV 48 kHz";
                SyncRecordButtons();
                SetStatus(s.Stopped);
                return;
            }
            if (!engine.Running || recorder == null) { SetStatus(s.Ready); return; }
            using (var dialog = new SaveFileDialog
            {
                Filter = "WAV audio|*.wav",
                FileName = "reza-mix-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".wav"
            })
            {
                if (dialog.ShowDialog(this) == DialogResult.OK)
                {
                    try
                    {
                        recorder.StartRecording(dialog.FileName);
                        recordStartedAt = DateTime.Now;
                        lastRecording = dialog.FileName;
                        SyncRecordButtons();
                        SetStatus(s.Recording);
                    }
                    catch (Exception ex) { SetStatus(s.ErrorPrefix + ex.Message); }
                }
            }
        }

        private void SyncRecordButtons()
        {
            bool recording = engine.Buses != null &&
                             engine.Buses[AudioEngine.B2].Recording;
            recordButton.Text = recording ? s.StopRecord : s.Recorder;
            recordButton.ForeColor = recording ? Theme.Red : Theme.Gold;
            cassette.Recording = recording;
            cassette.Invalidate();
        }

        private void OnSavePreset(object sender, EventArgs e)
        {
            using (var dialog = new SaveFileDialog { Filter = "Preset JSON|*.json", FileName = "preset.json" })
            {
                if (dialog.ShowDialog(this) == DialogResult.OK)
                {
                    CollectPreset().Save(dialog.FileName);
                    sceneName = Path.GetFileNameWithoutExtension(dialog.FileName);
                    UpdateFooter();
                    SetStatus(s.PresetSaved);
                }
            }
        }

        private void OnLoadPreset(object sender, EventArgs e)
        {
            using (var dialog = new OpenFileDialog { Filter = "Preset JSON|*.json" })
            {
                if (dialog.ShowDialog(this) == DialogResult.OK)
                {
                    var preset = Preset.Load(dialog.FileName);
                    ApplyPreset(preset);
                    ApplyDeviceSelections(preset);
                    PushSettings();
                    sceneName = Path.GetFileNameWithoutExtension(dialog.FileName);
                    UpdateFooter();
                    SetStatus(s.PresetLoaded);
                }
            }
        }

        // -------------------------------------------------------- preset

        private Preset CollectPreset()
        {
            var preset = new Preset { Language = language, Loop = loopButton.On };
            for (int strip = 0; strip < Strips; strip++)
            {
                preset.StripVolumes[strip] = stripFaders[strip].Value;
                preset.StripMuted[strip] = muteButtons[strip].On;
                preset.StripMono[strip] = monoButtons[strip].On;
                preset.StripSolo[strip] = soloButtons[strip].On;
                preset.StripPan[strip] = panKnobs[strip].Value;
                for (int band = 0; band < 3; band++)
                    preset.StripEq[strip][band] = stripEqKnobs[strip, band].Value;
                int routing = 0;
                for (int bus = 0; bus < Buses; bus++)
                    if (routeButtons[strip, bus].On) routing |= 1 << bus;
                preset.Routing[strip] = routing;
                if (strip < 5)
                {
                    preset.GateDb[strip] = gateKnobs[strip].Value;
                    preset.CompAmount[strip] = compKnobs[strip].Value;
                }
            }
            for (int bus = 0; bus < Buses; bus++)
            {
                preset.BusVolumes[bus] = busFaders[bus].Value;
                preset.BusMuted[bus] = busMuteButtons[bus].On;
                for (int band = 0; band < 3; band++)
                    preset.BusEq[bus][band] = busEqKnobs[bus, band].Value;
                preset.BusDevices[bus] = SelectedName(busDeviceBoxes[bus]);
            }
            int[] stripDeviceIndex = { 0, 1, 2, 3, 4, 5, 7 };
            for (int i = 0; i < stripDeviceIndex.Length; i++)
                preset.StripDevices[i] = SelectedName(stripDeviceBoxes[stripDeviceIndex[i]]);
            return preset;
        }

        private string SelectedName(ComboBox box)
        {
            var name = box?.SelectedItem as string;
            return name == s.None ? null : name;
        }

        private void ApplyPreset(Preset p)
        {
            for (int strip = 0; strip < Strips; strip++)
            {
                stripFaders[strip].SetValueQuiet(Clamp(p.StripVolumes[strip], 0, 150));
                muteButtons[strip].SetOnQuiet(p.StripMuted[strip]);
                monoButtons[strip].SetOnQuiet(p.StripMono[strip]);
                soloButtons[strip].SetOnQuiet(p.StripSolo[strip]);
                panKnobs[strip].SetValueQuiet(Clamp(p.StripPan[strip], -50, 50));
                for (int band = 0; band < 3; band++)
                    stripEqKnobs[strip, band].SetValueQuiet(Clamp(p.StripEq[strip][band], -12, 12));
                for (int bus = 0; bus < Buses; bus++)
                    routeButtons[strip, bus].SetOnQuiet((p.Routing[strip] & (1 << bus)) != 0);
                if (strip < 5)
                {
                    gateKnobs[strip].SetValueQuiet(Clamp(p.GateDb[strip], -60, -10));
                    compKnobs[strip].SetValueQuiet(Clamp(p.CompAmount[strip], 0, 100));
                }
            }
            for (int bus = 0; bus < Buses; bus++)
            {
                busFaders[bus].SetValueQuiet(Clamp(p.BusVolumes[bus], 0, 150));
                busMuteButtons[bus].SetOnQuiet(p.BusMuted[bus]);
                for (int band = 0; band < 3; band++)
                    busEqKnobs[bus, band].SetValueQuiet(Clamp(p.BusEq[bus][band], -12, 12));
            }
            loopButton.SetOnQuiet(p.Loop);
            ApplyDeviceSelections(p);
        }

        private void ApplyDeviceSelections(Preset p)
        {
            loadingDevices = true;
            int[] stripDeviceIndex = { 0, 1, 2, 3, 4, 5, 7 };
            for (int i = 0; i < stripDeviceIndex.Length; i++)
                SelectByName(stripDeviceBoxes[stripDeviceIndex[i]], p.StripDevices[i]);
            for (int bus = 0; bus < Buses; bus++)
                SelectByName(busDeviceBoxes[bus], p.BusDevices[bus]);
            loadingDevices = false;
        }

        private static int Clamp(int v, int min, int max) => Math.Max(min, Math.Min(max, v));

        private void SelectByName(ComboBox box, string name)
        {
            if (box == null) return;
            if (string.IsNullOrEmpty(name))
            {
                if (box.Items.Count > 0 && (box.Items[0] as string) == s.None)
                    box.SelectedIndex = 0;
                return;
            }
            int index = box.Items.IndexOf(name);
            if (index >= 0) box.SelectedIndex = index;
        }

        private void UpdateFooter()
        {
            footerLabel.Text = "48 kHz  •  Stereo  •  " + s.Scene + ": " +
                               (sceneName ?? s.DefaultScene);
        }

        private void SetStatus(string text) => statusLabel.Text = text;
    }
}
