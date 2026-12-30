using System;
using System.IO;
using System.Text.Json;

namespace RezaVoiceMixer
{
    // Console state, Potato scale. Strips: 0-4 hardware inputs,
    // 5 game+music, 6 soundboard, 7 second loopback. Buses: 0-4 A1-A5,
    // 5 B1 Discord, 6 B2 recorder, 7 B3 alt/second cable.
    // Routing is a bitmask per strip (bit = bus index).
    internal sealed class Preset
    {
        public string Language { get; set; } = "en";
        public int[] StripVolumes { get; set; } = { 100, 100, 100, 100, 100, 70, 90, 70 };
        public bool[] StripMuted { get; set; } = new bool[8];
        public bool[] StripMono { get; set; } = new bool[8];
        public bool[] StripSolo { get; set; } = new bool[8];
        public int[] StripPan { get; set; } = new int[8]; // -50..50
        public int[][] StripEq { get; set; } = EmptyEq();
        public int[] GateDb { get; set; } = { -60, -60, -60, -60, -60 };
        public int[] CompAmount { get; set; } = new int[5]; // 0..100
        public int[] Routing { get; set; } = { 32, 32, 32, 32, 32, 32, 32, 32 }; // B1 only
        public int[] BusVolumes { get; set; } = { 50, 80, 80, 80, 80, 100, 100, 100 };
        public bool[] BusMuted { get; set; } = new bool[8];
        public int[][] BusEq { get; set; } = EmptyEq();
        public bool Loop { get; set; }
        // StripDevices: 5 hardware + game loopback + second loopback.
        public string[] StripDevices { get; set; } = new string[7];
        public string[] BusDevices { get; set; } = new string[8];

        // Legacy v1 fields, read once so old settings carry over.
        public int MicVolume { get; set; } = -1;
        public int GameVolume { get; set; } = -1;
        public int PlayerVolume { get; set; } = -1;
        public int MasterVolume { get; set; } = -1;
        public int MonitorVolume { get; set; } = -1;
        public string MicDevice { get; set; }
        public string GameDevice { get; set; }
        public string CableDevice { get; set; }
        public string MonitorDevice { get; set; }

        private static int[][] EmptyEq()
        {
            var eq = new int[8][];
            for (int i = 0; i < 8; i++) eq[i] = new int[3];
            return eq;
        }

        public static string SettingsPath =>
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "settings.json");

        public void Save(string path)
        {
            File.WriteAllText(path,
                JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
        }

        public static Preset Load(string path)
        {
            Preset preset = null;
            try
            {
                if (File.Exists(path))
                    preset = JsonSerializer.Deserialize<Preset>(File.ReadAllText(path));
            }
            catch { }
            preset = preset ?? new Preset();
            preset.Normalize();
            return preset;
        }

        private void Normalize()
        {
            MigrateFiveStripLayout();
            StripVolumes = Fix(StripVolumes, 8, new[] { 100, 100, 100, 100, 100, 70, 90, 70 });
            StripMuted = Fix(StripMuted, 8);
            StripMono = Fix(StripMono, 8);
            StripSolo = Fix(StripSolo, 8);
            StripPan = Fix(StripPan, 8, new int[8]);
            StripEq = FixEq(StripEq);
            GateDb = Fix(GateDb, 5, new[] { -60, -60, -60, -60, -60 });
            CompAmount = Fix(CompAmount, 5, new int[5]);
            Routing = Fix(Routing, 8, new[] { 32, 32, 32, 32, 32, 32, 32, 32 });
            BusVolumes = Fix(BusVolumes, 8, new[] { 50, 80, 80, 80, 80, 100, 100, 100 });
            BusMuted = Fix(BusMuted, 8);
            BusEq = FixEq(BusEq);
            StripDevices = Fix(StripDevices, 7);
            BusDevices = Fix(BusDevices, 8);

            if (MicVolume >= 0) StripVolumes[0] = MicVolume;
            if (GameVolume >= 0) StripVolumes[5] = GameVolume;
            if (PlayerVolume >= 0) StripVolumes[6] = PlayerVolume;
            if (MasterVolume >= 0) BusVolumes[5] = MasterVolume;
            if (MonitorVolume >= 0) BusVolumes[0] = MonitorVolume;
            if (StripDevices[0] == null) StripDevices[0] = MicDevice;
            if (StripDevices[5] == null) StripDevices[5] = GameDevice;
            if (BusDevices[5] == null) BusDevices[5] = CableDevice;
            if (BusDevices[0] == null) BusDevices[0] = MonitorDevice;
        }

        // The earlier 5-strip/5-bus layout stored shorter arrays; expand
        // them into the 8x8 layout instead of throwing settings away.
        private void MigrateFiveStripLayout()
        {
            if (StripVolumes != null && StripVolumes.Length == 5)
            {
                StripVolumes = new[]
                {
                    StripVolumes[0], StripVolumes[1], StripVolumes[2], 100, 100,
                    StripVolumes[3], StripVolumes[4], 70
                };
            }
            if (Routing != null && Routing.Length == 5)
            {
                var routing = new int[8];
                for (int i = 0; i < 8; i++) routing[i] = 32;
                int[] stripMap = { 0, 1, 2, 5, 6 };
                for (int i = 0; i < 5; i++)
                {
                    int old = Routing[i], mapped = 0;
                    if ((old & 1) != 0) mapped |= 1;        // A1
                    if ((old & 2) != 0) mapped |= 2;        // A2
                    if ((old & 4) != 0) mapped |= 4;        // A3
                    if ((old & 8) != 0) mapped |= 32;       // B1
                    if ((old & 16) != 0) mapped |= 64;      // B2
                    routing[stripMap[i]] = mapped;
                }
                Routing = routing;
            }
            if (BusVolumes != null && BusVolumes.Length == 5)
            {
                BusVolumes = new[]
                {
                    BusVolumes[0], BusVolumes[1], BusVolumes[2], 80, 80,
                    BusVolumes[3], BusVolumes[4], 100
                };
            }
            if (StripDevices != null && StripDevices.Length == 4)
            {
                StripDevices = new[]
                {
                    StripDevices[0], StripDevices[1], StripDevices[2], null, null,
                    StripDevices[3], null
                };
            }
            if (BusDevices != null && BusDevices.Length == 5)
            {
                BusDevices = new[]
                {
                    BusDevices[0], BusDevices[1], BusDevices[2], null, null,
                    BusDevices[3], BusDevices[4], null
                };
            }
        }

        private static int[] Fix(int[] values, int length, int[] fallback)
        {
            if (values == null || values.Length != length) return (int[])fallback.Clone();
            return values;
        }

        private static bool[] Fix(bool[] values, int length)
        {
            if (values == null || values.Length != length) return new bool[length];
            return values;
        }

        private static string[] Fix(string[] values, int length)
        {
            if (values == null || values.Length != length) return new string[length];
            return values;
        }

        private static int[][] FixEq(int[][] values)
        {
            var result = new int[8][];
            for (int i = 0; i < 8; i++)
                result[i] = values != null && values.Length > i && values[i] != null && values[i].Length == 3
                    ? values[i] : new int[3];
            return result;
        }
    }
}
