using System;
using System.Collections.Generic;
using Game.Messages;
using Model;
using Model.AI;
using Track;
using UnityEngine;

namespace Brakeman
{
    // What the brakeman sees from the leading end of the selected engine's cut.
    internal struct Sighting
    {
        public bool Active;          // something worth calling is ahead
        public float Gap;            // metres from our leading coupler to it
        public bool IsEndOfTrack;    // the thing ahead is the end of the track, not a car
        public string TargetName;    // "D&RGW 5512" or "end of track"
        public float SpeedMph;
        public bool Moving;
    }

    // Every few frames, walks the track out from whichever end of the selected engine's cut is
    // moving, and finds the first car (or the end of the track) in the way. Read-only: it never
    // touches the train.
    internal sealed class Spotter : MonoBehaviour
    {
        private const float Interval = 0.15f;
        private const float Step = 1f;           // metres between probes along the track
        private const float ProbeRadius = 0.9f;
        private const float MovingMps = 0.08f;   // ~0.2 mph
        private const float HoldAfterStop = 4f;  // keep showing the last call this long after stopping

        internal Sighting Current;
        internal int CoupledEvents;      // bumps when the cut gains a car while we were closing in
        internal string LastCoupledTo;

        private float _next;
        private float _lastMovingTime = -100f;
        private string _locoId;
        private int _cutCount;
        private bool _wasClose;
        private string _closeTarget;
        private readonly HashSet<string> _cutIds = new HashSet<string>();
        private readonly List<Car> _cut = new List<Car>();

        private void Update()
        {
            if (Time.unscaledTime < _next)
                return;
            _next = Time.unscaledTime + Interval;
            try
            {
                Scan();
            }
            catch (Exception e)
            {
                Current = default;
                ModEntry.Log?.Error("Brakeman: " + e);
                _next = Time.unscaledTime + 5f; // don't spam the log
            }
        }

        // Whether to talk for how this engine is being driven (see the Call* settings). By default
        // only when a coupling is the point: you're driving, the AI engineer is in yard mode, or
        // it's heading for a waypoint set to couple to a car.
        private static bool WorthCalling(BaseLocomotive loco)
        {
            Settings set = Settings.Current;
            Orders orders = new AutoEngineerPersistence(loco.KeyValueObject).Orders;
            switch (orders.Mode)
            {
                case AutoEngineerMode.Off:
                    return set.CallManual;
                case AutoEngineerMode.Yard:
                    return set.CallYard;
                case AutoEngineerMode.Waypoint:
                    bool couple = orders.Waypoint.HasValue && !string.IsNullOrEmpty(orders.Waypoint.Value.CoupleToCarId);
                    return couple ? set.CallWaypointCouple : set.CallWaypoint;
                case AutoEngineerMode.Road:
                    return set.CallRoad;
                default:
                    return false;
            }
        }

        private void Scan()
        {
            TrainController tc = TrainController.Shared;
            Graph graph = Graph.Shared;
            BaseLocomotive loco = (Settings.Current.Enabled && tc != null && graph != null) ? tc.SelectedLocomotive : null;
            if (loco == null || loco.IsInBardo || loco.set == null)
            {
                Current = default;
                _locoId = null;
                return;
            }

            _cut.Clear();
            _cutIds.Clear();
            foreach (Car c in loco.EnumerateCoupled())
            {
                _cut.Add(c);
                _cutIds.Add(c.id);
            }

            // A car joined the cut while we were closing on it: that's a coupling.
            if (_locoId == loco.id && _cut.Count > _cutCount && _wasClose)
            {
                CoupledEvents++;
                LastCoupledTo = _closeTarget;
                _wasClose = false;
            }
            _locoId = loco.id;
            _cutCount = _cut.Count;

            if (!WorthCalling(loco))
            {
                Current = default;
                _wasClose = false;
                return;
            }

            float speed = Mathf.Abs(loco.velocity);
            bool moving = speed > MovingMps;
            if (moving)
                _lastMovingTime = Time.unscaledTime;

            if (!moving)
            {
                // Stopped: keep the last call up for a moment, then go quiet.
                if (Current.Active && Time.unscaledTime - _lastMovingTime < HoldAfterStop)
                {
                    Current.Moving = false;
                    Current.SpeedMph = 0f;
                }
                else
                {
                    Current = default;
                }
                return;
            }

            float range = Settings.Current.CarLengthMetres * Mathf.Clamp(Settings.Current.MaxCars, 1, 30) + 2f;
            Sighting best = default;
            best.Gap = float.MaxValue;

            foreach (Car car in _cut)
            {
                foreach (Car.End end in Ends)
                {
                    if (car.CoupledTo(car.EndToLogical(end)) != null)
                        continue;
                    // Only look out of the end that's leading. Each car's velocity is signed
                    // along its own F end.
                    bool leading = end == Car.End.F ? car.velocity > MovingMps : car.velocity < -MovingMps;
                    if (!leading)
                        continue;
                    Location start = end == Car.End.F ? car.LocationF : car.LocationR.Flipped();
                    if (Look(tc, graph, start, range, out float gap, out Car hit, out bool eot) && gap < best.Gap)
                    {
                        best.Active = true;
                        best.Gap = gap;
                        best.IsEndOfTrack = eot;
                        best.TargetName = eot ? "end of track" : hit.Ident.ToString();
                    }
                }
            }

            best.SpeedMph = speed * 2.23694f;
            best.Moving = true;
            if (!best.Active)
                best.Gap = 0f;
            Current = best;

            _wasClose = best.Active && !best.IsEndOfTrack && best.Gap < Settings.Current.CarLengthMetres * 1.5f;
            if (_wasClose)
                _closeTarget = best.TargetName;
        }

        private static readonly Car.End[] Ends = { Car.End.F, Car.End.R };

        // Walk out from an outward-facing coupler location, probing for a car that isn't ours.
        private bool Look(TrainController tc, Graph graph, Location start, float range, out float gap, out Car hit, out bool endOfTrack)
        {
            gap = 0f;
            hit = null;
            endOfTrack = false;
            Location loc = start;
            float d = 0f;
            while (d < range)
            {
                float step = d == 0f ? 0.5f : Step;
                try
                {
                    loc = graph.Current.LocationByMoving(loc, step, false, Graph.EndOfTrackHandling.Throw);
                }
                catch (EndOfTrack)
                {
                    endOfTrack = true;
                    gap = d;
                    return true;
                }
                catch (SwitchAgainstMovement)
                {
                    return false;
                }
                d += step;
                Car c = tc.CheckForCarAtPoint(graph.GetPosition(loc), ProbeRadius);
                if (c != null && !_cutIds.Contains(c.id))
                {
                    hit = c;
                    gap = Mathf.Max(0f, d - ProbeRadius * 0.5f);
                    return true;
                }
            }
            return false;
        }
    }
}
