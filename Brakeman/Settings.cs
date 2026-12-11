using System;
using System.IO;
using Newtonsoft.Json;

namespace Brakeman
{
    // Brakeman.json in the mod folder. Written with defaults on first run so players can edit it.
    internal sealed class Settings
    {
        public bool Enabled = true;
        public bool Sound = true;
        public float Volume = 1f;           // 0..2 like the game's own sliders; 1 = normal
        public bool ShowPanel = false;      // the old on-screen panel, as well as the voice
        public float CarLengthFeet = 50f;   // what one "car" means in a call
        public int MaxCars = 10;            // start calling at this many car lengths
        public bool Metric = false;         // show metres instead of feet beside the call
        public bool ShowAtTop = true;       // false = above the bottom of the screen

        // When he talks, by who's driving the selected engine.
        public bool CallManual = true;           // you're driving
        public bool CallYard = true;             // AI engineer, yard mode
        public bool CallWaypointCouple = true;   // AI engineer, waypoint set to couple to a car
        public bool CallWaypoint = false;        // AI engineer, any other waypoint
        public bool CallRoad = false;            // AI engineer, road mode

        [JsonIgnore] public float CarLengthMetres => Math.Max(5f, CarLengthFeet) * 0.3048f;

        internal static Settings Current = new Settings();
        private static string _path;
        internal static string ModDirectory;

        internal static void Load(string modDirectory)
        {
            ModDirectory = modDirectory;
            try
            {
                _path = Path.Combine(modDirectory ?? "", "Brakeman.json");
                if (File.Exists(_path))
                    Current = JsonConvert.DeserializeObject<Settings>(File.ReadAllText(_path)) ?? new Settings();
                Save();
            }
            catch (Exception e)
            {
                ModEntry.Log?.Warning("Brakeman: couldn't read Brakeman.json, using defaults: " + e.Message);
                Current = new Settings();
            }
        }

        internal static void Save()
        {
            if (string.IsNullOrEmpty(_path))
                return;
            try
            {
                File.WriteAllText(_path, JsonConvert.SerializeObject(Current, Formatting.Indented));
            }
            catch (Exception e)
            {
                ModEntry.Log?.Warning("Brakeman: couldn't save Brakeman.json: " + e.Message);
            }
        }
    }
}
