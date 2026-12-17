using System.Collections.Generic;
using Newtonsoft.Json;

namespace FixBayonets
{
    /// <summary>Where the bayonet sits on one host: local position in metres, local rotation in degrees.</summary>
    public readonly struct Offset : System.IEquatable<Offset>
    {
        public readonly float Px, Py, Pz, Rx, Ry, Rz;

        public Offset(float px, float py, float pz, float rx, float ry, float rz)
        {
            Px = px; Py = py; Pz = pz; Rx = rx; Ry = ry; Rz = rz;
        }

        public bool Equals(Offset o) => Px == o.Px && Py == o.Py && Pz == o.Pz && Rx == o.Rx && Ry == o.Ry && Rz == o.Rz;
        public override bool Equals(object obj) => obj is Offset o && Equals(o);
        public override int GetHashCode() => (Px, Py, Pz, Rx, Ry, Rz).GetHashCode();
        public static bool operator ==(Offset a, Offset b) => a.Equals(b);
        public static bool operator !=(Offset a, Offset b) => !a.Equals(b);
        public override string ToString() => $"({Px}, {Py}, {Pz}) ({Rx}, {Ry}, {Rz})";
    }

    /// <summary>offsets.json: the bayonet's placement per host template id. No Unity types: tested alone.</summary>
    public class BayonetOffsets
    {
        private class Entry
        {
            [JsonProperty("px")] public float Px;
            [JsonProperty("py")] public float Py;
            [JsonProperty("pz")] public float Pz;
            [JsonProperty("rx")] public float Rx;
            [JsonProperty("ry")] public float Ry;
            [JsonProperty("rz")] public float Rz;
            [JsonProperty("comment", NullValueHandling = NullValueHandling.Ignore)] public string Comment;
        }

        private readonly Dictionary<string, Entry> _entries;

        private BayonetOffsets(Dictionary<string, Entry> entries)
        {
            _entries = entries;
        }

        /// <summary>An empty or unreadable file gives no entries.</summary>
        public static BayonetOffsets Parse(string json)
        {
            Dictionary<string, Entry> entries = null;
            try
            {
                entries = JsonConvert.DeserializeObject<Dictionary<string, Entry>>(json ?? "");
            }
            catch (JsonException)
            {
            }
            return new BayonetOffsets(entries ?? new Dictionary<string, Entry>());
        }

        public Offset Get(string hostTemplateId, out bool found)
        {
            found = _entries.TryGetValue(hostTemplateId, out Entry e) && e != null;
            return found ? new Offset(e.Px, e.Py, e.Pz, e.Rx, e.Ry, e.Rz) : default;
        }

        public void Set(string hostTemplateId, Offset value)
        {
            _entries.TryGetValue(hostTemplateId, out Entry old);
            _entries[hostTemplateId] = new Entry
            {
                Px = value.Px, Py = value.Py, Pz = value.Pz, Rx = value.Rx, Ry = value.Ry, Rz = value.Rz,
                Comment = old?.Comment
            };
        }

        public string ToJson() => JsonConvert.SerializeObject(_entries, Formatting.Indented);
    }
}
