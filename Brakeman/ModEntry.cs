using Railroader.Modding;
using UnityEngine;

namespace Brakeman
{
    // Entry point for Railroader's built-in mod loader (0.6+).
    public sealed class ModEntry : IModEntryPoint
    {
        internal static IModLogger Log;
        private GameObject _host;

        public void OnModLoad(IModContext context)
        {
            Log = context.Log;
            Settings.Load(context.ModDirectory);
            _host = new GameObject("Brakeman");
            Object.DontDestroyOnLoad(_host);
            Spotter spotter = _host.AddComponent<Spotter>();
            _host.AddComponent<Radio>().Spotter = spotter;
        }

        public void OnModUnload()
        {
            if (_host != null)
                Object.Destroy(_host);
            _host = null;
            Log = null;
        }
    }
}
