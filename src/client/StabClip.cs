using System;
using System.Collections.Generic;
using System.Numerics;
using Newtonsoft.Json.Linq;

namespace FixBayonets
{
    /// <summary>
    /// The stab's motion: per track (a first-person rig transform), per frame, the change from the clip's first frame
    /// in the rig's space. From stab_clip.json (tools/export_stab_clip.py) or made from the procedural thrust.
    /// No Unity types: tested alone.
    /// </summary>
    public class StabClip
    {
        public const string Gun = "Weapon_root_anim";
        public const string LeftUpperarm = "Base HumanLUpperarm";
        public const string RightUpperarm = "Base HumanRUpperarm";
        private const float ProceduralFps = 60f;
        private const float MinHitTime = 1e-4f;

        private readonly float _fps;
        private readonly int _frames;
        private readonly Dictionary<string, (Vector3 p, Quaternion q)[]> _tracks;

        public float Duration { get; }

        /// <summary>
        /// Whether the elbows' bend goals turn with the upper arms. True for a Blender clip (the arms turn about the
        /// shoulders, so the elbows follow). False for the procedural thrust: its arms only slide forward with the gun,
        /// and the goals, which hang under the gun, already slid with it.
        /// </summary>
        public bool ElbowGoalsFollowArms { get; private set; } = true;
        /// <summary>The marker's time, or 40% of the clip as the procedural thrust.</summary>
        public float HitTime { get; }

        private StabClip(float fps, Dictionary<string, (Vector3, Quaternion)[]> tracks, int frames, float? hitFrame)
        {
            _fps = fps;
            _tracks = tracks;
            _frames = frames;
            Duration = (frames - 1) / fps;
            // At least one tiny step in: the stab's first frame starts at 0, and the hit is caught when time crosses it.
            float hit = hitFrame.HasValue ? Math.Min(hitFrame.Value / fps, Duration) : Duration * ThrustCurve.PeakAt;
            HitTime = Math.Max(hit, MinHitTime);
        }

        /// <summary>Null when the file is empty, unreadable, or holds no usable track.</summary>
        public static StabClip Parse(string json)
        {
            try
            {
                JObject root = JObject.Parse(json ?? "");
                float fps = root.Value<float?>("fps") ?? 0f;
                if (!IsFinite(fps) || fps <= 0f || !(root["tracks"] is JObject tracksJson))
                {
                    return null;
                }
                var tracks = new Dictionary<string, (Vector3, Quaternion)[]>();
                int frames = int.MaxValue;
                foreach (KeyValuePair<string, JToken> track in tracksJson)
                {
                    var list = new List<(Vector3, Quaternion)>();
                    foreach (JToken f in track.Value)
                    {
                        float[] v = f.ToObject<float[]>();
                        if (v == null || v.Length != 7 || !Array.TrueForAll(v, IsFinite))
                        {
                            return null;
                        }
                        var q = new Quaternion(v[3], v[4], v[5], v[6]);
                        if (q.LengthSquared() < 1e-6f)
                        {
                            return null;
                        }
                        list.Add((new Vector3(v[0], v[1], v[2]), Quaternion.Normalize(q)));
                    }
                    if (list.Count < 2)
                    {
                        return null;
                    }
                    // Every track must cover the whole clip, or it would end away from rest and jump back.
                    if (frames != int.MaxValue && list.Count != frames)
                    {
                        return null;
                    }
                    tracks[track.Key] = list.ToArray();
                    frames = list.Count;
                }
                if (tracks.Count == 0)
                {
                    return null;
                }
                JToken hit = root["hit"];
                float? hitFrame = hit == null || hit.Type == JTokenType.Null ? (float?)null : hit.Value<float>();
                if (hitFrame.HasValue && !IsFinite(hitFrame.Value))
                {
                    return null;
                }
                return new StabClip(fps, tracks, frames, hitFrame);
            }
            catch (Exception)
            {
                return null;
            }
        }

        /// <summary>The procedural thrust as a clip: the gun straight forward (the rig's +z) by ThrustCurve.</summary>
        public static StabClip FromProcedural(float distance, float total)
        {
            int frames = (int)Math.Ceiling(total * ProceduralFps) + 1;
            var gun = new (Vector3, Quaternion)[frames];
            for (int i = 0; i < frames; i++)
            {
                gun[i] = (new Vector3(0f, 0f, ThrustCurve.Offset(i / ProceduralFps, total, distance)), Quaternion.Identity);
            }
            // The upper arms slide with the gun, as in the Blender reference (tools/add_procedural_reference.py): with
            // the gun alone 25 cm ahead the left arm cannot reach the handguard and the hand trails behind.
            var tracks = new Dictionary<string, (Vector3, Quaternion)[]> { [Gun] = gun, [LeftUpperarm] = gun, [RightUpperarm] = gun };
            return new StabClip(ProceduralFps, tracks, frames, total * ThrustCurve.PeakAt * ProceduralFps)
            {
                ElbowGoalsFollowArms = false
            };
        }

        public bool HasTrack(string track) => _tracks.ContainsKey(track);

        private static bool IsFinite(float f) => !float.IsNaN(f) && !float.IsInfinity(f);

        /// <summary>The track's change at time t, interpolated between frames; false outside the clip or without the track.</summary>
        public bool TrySample(string track, float t, out Vector3 position, out Quaternion rotation)
        {
            position = Vector3.Zero;
            rotation = Quaternion.Identity;
            if (t < 0f || t > Duration || !_tracks.TryGetValue(track, out (Vector3 p, Quaternion q)[] frames))
            {
                return false;
            }
            float f = t * _fps;
            int i = Math.Min((int)f, _frames - 2);
            float u = Math.Min(f - i, 1f);
            position = Vector3.Lerp(frames[i].p, frames[i + 1].p, u);
            rotation = Quaternion.Slerp(frames[i].q, frames[i + 1].q, u);
            return true;
        }
    }
}
