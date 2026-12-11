using System.Collections.Generic;
using UnityEngine;

namespace Brakeman
{
    // The brakeman's radio: a small panel with the latest call ("3 cars", "Half a car",
    // "That'll do") and a gauge of car lengths left, plus a squelch burst on each new call.
    internal sealed class Radio : MonoBehaviour
    {
        internal Spotter Spotter;

        private const float RefHeight = 1080f;
        private const float W = 460f, H = 132f;

        // Car-length counts that get their own call, as a real brakeman counts them down.
        private static readonly int[] CallPoints = { 10, 8, 6, 5, 4, 3, 2, 1 };

        private string _call = "";
        private string _sub = "";
        private int _lastBucket = int.MaxValue;
        private float _callTime = -100f;
        private float _thatllDoUntil;
        private int _seenCoupled;
        private bool _warnedFast;
        private AudioSource _audio;
        private AudioClip _squelch, _key;
        private readonly List<Texture2D> _textures = new List<Texture2D>();
        private GUIStyle _title, _big, _small, _warn, _hint;
        private Texture2D _bg, _cellOff, _cellGreen, _cellAmber, _cellRed, _edge;

        private void Awake()
        {
            _audio = gameObject.AddComponent<AudioSource>();
            _audio.playOnAwake = false;
            _audio.spatialBlend = 0f;
            _squelch = Squelch.MakeBurst();
            _key = Squelch.MakeKeyUp();
        }

        private void OnDestroy()
        {
            foreach (Texture2D t in _textures)
                if (t != null)
                    Destroy(t);
            if (_squelch != null) Destroy(_squelch);
            if (_key != null) Destroy(_key);
        }

        private void Update()
        {
            if (Spotter == null)
                return;
            Settings set = Settings.Current;
            Sighting s = Spotter.Current;

            if (Spotter.CoupledEvents != _seenCoupled)
            {
                _seenCoupled = Spotter.CoupledEvents;
                Say("That'll do.", "Coupled to " + (Spotter.LastCoupledTo ?? "the car"), sound: true);
                _thatllDoUntil = Time.unscaledTime + 3.5f;
                _lastBucket = int.MaxValue;
                return;
            }

            if (!s.Active || !s.Moving)
            {
                if (!s.Active)
                    _lastBucket = int.MaxValue;
                return;
            }

            float cars = s.Gap / set.CarLengthMetres;
            int bucket = Bucket(cars);
            if (bucket < _lastBucket)
            {
                string call = bucket switch
                {
                    -1 => s.IsEndOfTrack ? "Easy... end of track!" : "Easy... easy...",
                    0 => "Half a car.",
                    1 => "One car.",
                    _ => bucket + " cars.",
                };
                Say(call, (s.IsEndOfTrack ? "to the end of the track" : "to " + s.TargetName), sound: true);
                _lastBucket = bucket;
            }
            else if (bucket > _lastBucket + 1)
            {
                // Backed away: allow the count to start again.
                _lastBucket = bucket;
            }

            bool tooFast = TooFast(cars, s.SpeedMph);
            if (tooFast && !_warnedFast && set.Sound)
                Play(_key);
            _warnedFast = tooFast;
        }

        // Whole-car calls 10..1, then 0 = half a car, -1 = easy (almost touching). Counts only
        // go down while closing in, so each call is made once.
        private static int Bucket(float cars)
        {
            if (cars <= 0.2f) return -1;
            if (cars <= 0.6f) return 0;
            // The smallest call point we haven't got closer than yet.
            for (int i = CallPoints.Length - 1; i >= 0; i--)
                if (cars <= CallPoints[i] + 0.5f)
                    return CallPoints[i];
            return 99;
        }

        // A sensible coupling speed is walking pace; allow more the further off we are.
        private static bool TooFast(float cars, float mph) => mph > 3.5f + cars * 1.6f;

        private void Say(string call, string sub, bool sound)
        {
            _call = call;
            _sub = sub;
            _callTime = Time.unscaledTime;
            if (sound && Settings.Current.Sound)
                Play(_squelch);
        }

        private void Play(AudioClip clip)
        {
            if (clip == null || _audio == null)
                return;
            _audio.PlayOneShot(clip, Mathf.Clamp01(Settings.Current.Volume));
        }

        private void OnGUI()
        {
            Event e = Event.current;
            if (e.type == EventType.KeyDown && e.keyCode == KeyCode.B && e.control && e.shift && !e.alt)
            {
                Settings.Current.Enabled = !Settings.Current.Enabled;
                Settings.Save();
                Say(Settings.Current.Enabled ? "Brakeman on the radio." : "Brakeman off the radio.", "Ctrl+Shift+B", sound: true);
                _thatllDoUntil = Time.unscaledTime + 2.5f;
                e.Use();
            }

            if (Spotter == null)
                return;
            Sighting s = Spotter.Current;
            bool showThatllDo = Time.unscaledTime < _thatllDoUntil;
            if (!s.Active && !showThatllDo)
                return;
            if (e.type != EventType.Repaint)
                return;

            EnsureStyles();
            float scale = Screen.height / RefHeight;
            Matrix4x4 was = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            float sw = Screen.width / scale;
            float y = Settings.Current.ShowAtTop ? 78f : RefHeight - H - 210f;
            var r = new Rect((sw - W) / 2f, y, W, H);
            Draw(r, s, showThatllDo);
            GUI.matrix = was;
        }

        private void Draw(Rect r, Sighting s, bool thatllDo)
        {
            Settings set = Settings.Current;
            GUI.DrawTexture(r, _bg);
            // Thin orange edge on the left, like a radio's dial light; bright just after a call.
            float since = Time.unscaledTime - _callTime;
            Color glow = Color.Lerp(new Color(1f, 0.62f, 0.2f, 1f), new Color(0.55f, 0.33f, 0.1f, 1f), Mathf.Clamp01(since / 1.2f));
            Color old = GUI.color;
            GUI.color = glow;
            GUI.DrawTexture(new Rect(r.x, r.y, 6f, r.height), _edge);
            GUI.color = old;

            GUI.Label(new Rect(r.x + 20f, r.y + 8f, 200f, 20f), "BRAKEMAN", _title);

            if (thatllDo || !s.Active)
            {
                GUI.Label(new Rect(r.x + 20f, r.y + 30f, r.width - 40f, 50f), _call, _big);
                GUI.Label(new Rect(r.x + 20f, r.y + 84f, r.width - 40f, 24f), _sub, _small);
                return;
            }

            float cars = s.Gap / set.CarLengthMetres;
            string dist = set.Metric ? $"{s.Gap:0} m" : $"{s.Gap / 0.3048f:0} ft";
            GUI.Label(new Rect(r.x + 20f, r.y + 8f, r.width - 40f, 20f), $"{dist}  ·  {s.SpeedMph:0.0} mph", _hint);
            GUI.Label(new Rect(r.x + 20f, r.y + 28f, r.width - 40f, 46f), _call, _big);

            bool fast = TooFast(cars, s.SpeedMph);
            if (fast)
                GUI.Label(new Rect(r.x + 20f, r.y + 34f, r.width - 40f, 40f), "SLOW DOWN", _warn);

            // Gauge: one cell per car length, filled for what's left, red as it closes up.
            int n = Mathf.Clamp(set.MaxCars, 1, 30);
            float gx = r.x + 20f, gy = r.y + 82f, gw = r.width - 40f, gh = 16f;
            float cw = gw / n;
            for (int i = 0; i < n; i++)
            {
                float fill = Mathf.Clamp01(cars - i);
                var cell = new Rect(gx + i * cw + 1f, gy, cw - 2f, gh);
                GUI.DrawTexture(cell, _cellOff);
                if (fill > 0f)
                {
                    Texture2D tex = cars <= 1.5f ? _cellRed : cars <= 4f ? _cellAmber : _cellGreen;
                    GUI.DrawTexture(new Rect(cell.x, cell.y, cell.width * fill, cell.height), tex);
                }
            }
            GUI.Label(new Rect(r.x + 20f, r.y + 102f, r.width - 40f, 22f), _sub, _small);
        }

        private void EnsureStyles()
        {
            if (_title != null)
                return;
            _bg = Solid(new Color(0.09f, 0.09f, 0.10f, 0.94f));
            _edge = Solid(Color.white);
            _cellOff = Solid(new Color(0.25f, 0.25f, 0.27f, 1f));
            _cellGreen = Solid(new Color(0.35f, 0.72f, 0.36f, 1f));
            _cellAmber = Solid(new Color(0.95f, 0.66f, 0.15f, 1f));
            _cellRed = Solid(new Color(0.88f, 0.25f, 0.2f, 1f));

            _title = new GUIStyle(GUI.skin.label) { fontSize = 14, fontStyle = FontStyle.Bold };
            _title.normal.textColor = new Color(0.94f, 0.49f, 0.10f);
            _hint = new GUIStyle(GUI.skin.label) { fontSize = 15, alignment = TextAnchor.UpperRight };
            _hint.normal.textColor = new Color(0.75f, 0.75f, 0.75f);
            _big = new GUIStyle(GUI.skin.label) { fontSize = 36, fontStyle = FontStyle.Bold };
            _big.normal.textColor = new Color(0.96f, 0.95f, 0.92f);
            _warn = new GUIStyle(GUI.skin.label) { fontSize = 20, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleRight };
            _warn.normal.textColor = new Color(1f, 0.35f, 0.28f);
            _small = new GUIStyle(GUI.skin.label) { fontSize = 15 };
            _small.normal.textColor = new Color(0.72f, 0.72f, 0.72f);
        }

        private Texture2D Solid(Color c)
        {
            var t = new Texture2D(1, 1) { hideFlags = HideFlags.HideAndDontSave };
            t.SetPixel(0, 0, c);
            t.Apply();
            _textures.Add(t);
            return t;
        }
    }
}
