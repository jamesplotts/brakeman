using HarmonyLib;
using Railroader.Modding;
using UnityEngine;

namespace Brakeman
{
    // Entry point for Railroader's built-in mod loader (0.6+).
    public sealed class ModEntry : IModEntryPoint
    {
        internal static IModLogger Log;
        private const string HarmonyId = "jamesplotts.brakeman";
        private GameObject _host;
        private Harmony _harmony;

        public void OnModLoad(IModContext context)
        {
            Log = context.Log;
            Settings.Load(context.ModDirectory);
            _host = new GameObject("Brakeman");
            Object.DontDestroyOnLoad(_host);
            Spotter spotter = _host.AddComponent<Spotter>();
            _host.AddComponent<Radio>().Spotter = spotter;
            try
            {
                _harmony = new Harmony(HarmonyId);
                _harmony.PatchAll(typeof(ModEntry).Assembly);
            }
            catch (System.Exception e)
            {
                Log.Warning("Brakeman: no settings page (edit Brakeman.json instead): " + e.Message);
            }
        }

        public void OnModUnload()
        {
            _harmony?.UnpatchAll(HarmonyId);
            _harmony = null;
            if (_host != null)
                Object.Destroy(_host);
            _host = null;
            Log = null;
        }
    }
}
