using System.Text.Json;
using System.Text.Json.Nodes;

namespace OpenSekaiTraceTool
{
    /// <summary>一个谱面音符（对应 score.json NoteList 的一项）</summary>
    public class ChartNote
    {
        public int Id;
        public int Ticks;
        public int LaneStart;
        public int LaneEnd;
        public int Category;
        public int NoteBaseType;
        public int Type;          // 0 普通 1 关键(黄)
        public int Direction;     // 0 上 1 左 2 右
        public int NoteLineType;  // 0 直线 1 缓出 2 缓入
        public int PreviousConnectionId = -1;
        public int NextConnectionId = -1;
        public double SpeedRatio = 1;
        public bool IsSkip;

        public int LaneWidth => LaneEnd - LaneStart + 1;

        public ChartNote Clone() => (ChartNote)MemberwiseClone();
    }

    /// <summary>一个谱面事件（BPM / 变速 / 音量 / 拍号）</summary>
    public class ChartEvent
    {
        public int Id;
        public int Ticks;
        public int EventType;     // 0 BPM 1 变速 2 音量 3 拍号
        public string ChangeValue = "1";
    }

    /// <summary>谱面（score.json 的内存模型，保留原始 JSON 里我们不改的字段）</summary>
    public class ChartScore
    {
        public const int TicksPerBeat = 480;
        public const int LaneCount = 12;

        public List<ChartNote> Notes = new();
        public List<ChartEvent> Events = new();
        public JsonObject Root;   // 原 JSON，保留其它字段
        public int TicksMax;

        public static ChartScore Load(string path) => Parse(File.ReadAllText(path));

        public static ChartScore Parse(string json)
        {
            var root = JsonNode.Parse(json) as JsonObject ?? throw new Exception("score.json 根节点不是对象");
            return FromJson(root);
        }

        public static ChartScore FromJson(JsonObject root)
        {
            var s = new ChartScore { Root = (JsonObject)root.DeepClone() };
            var notes = root["NoteList"] as JsonArray ?? new JsonArray();
            foreach (var n in notes)
            {
                if (n is not JsonObject o) continue;
                var note = new ChartNote
                {
                    Id = GetInt(o, "id"),
                    Ticks = GetInt(o, "ticks"),
                    LaneStart = GetInt(o, "laneStart"),
                    LaneEnd = GetInt(o, "laneEnd"),
                    Category = GetInt(o, "category"),
                    NoteBaseType = GetInt(o, "noteBaseType"),
                    Type = GetInt(o, "type"),
                    Direction = GetInt(o, "direction"),
                    NoteLineType = GetInt(o, "noteLineType"),
                    PreviousConnectionId = GetInt(o, "previousConnectionId", -1),
                    NextConnectionId = GetInt(o, "nextConnectionId", -1),
                    SpeedRatio = GetDouble(o, "speedRatio", 1),
                    IsSkip = GetBool(o, "isSkip")
                };
                s.Notes.Add(note);
            }
            var evs = root["MusicScoreEventDataList"] as JsonArray ?? new JsonArray();
            foreach (var e in evs)
            {
                if (e is not JsonObject o) continue;
                var v = o["changeValue"];
                s.Events.Add(new ChartEvent
                {
                    Id = GetInt(o, "id"),
                    Ticks = GetInt(o, "ticks"),
                    EventType = GetInt(o, "eventType"),
                    ChangeValue = v is null ? "1" : (v is JsonValue jv && jv.TryGetValue<double>(out var dv) ? dv.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture) : v.ToJsonString().Trim('"'))
                });
            }
            s.TicksMax = Math.Max(GetInt(root, "MusicScoreTicksMax"),
                s.Notes.Count == 0 ? 0 : s.Notes.Max(n => n.Ticks));
            return s;
        }

        /// <summary>把模型写回 score.json</summary>
        public JsonObject ToJson()
        {
            var root = Root != null ? (JsonObject)Root.DeepClone() : new JsonObject();
            var notes = new JsonArray();
            foreach (var n in Notes.OrderBy(n => n.Id))
            {
                var o = new JsonObject
                {
                    ["$id"] = (n.Id + 1000).ToString(),
                    ["id"] = n.Id,
                    ["ticks"] = n.Ticks,
                    ["laneStart"] = n.LaneStart,
                    ["laneEnd"] = n.LaneEnd,
                    ["category"] = n.Category,
                    ["type"] = n.Type,
                    ["speedRatio"] = n.SpeedRatio == 1 ? 1 : Math.Round(n.SpeedRatio, 6),
                    ["noteLineType"] = n.NoteLineType,
                    ["noteBaseType"] = n.NoteBaseType,
                    ["previousConnectionId"] = n.PreviousConnectionId,
                    ["nextConnectionId"] = n.NextConnectionId,
                    ["direction"] = n.Direction,
                    ["isSkip"] = n.IsSkip,
                    ["IsSingle"] = n.PreviousConnectionId == -1 && n.NextConnectionId == -1,
                    ["IsConnectedFirst"] = n.PreviousConnectionId == -1 && n.NextConnectionId != -1,
                    ["IsConnectedLast"] = n.PreviousConnectionId != -1 && n.NextConnectionId == -1
                };
                notes.Add(o);
            }
            var evs = new JsonArray();
            foreach (var e in Events.OrderBy(e => e.Ticks).ThenBy(e => e.Id))
            {
                JsonNode val;
                if (double.TryParse(e.ChangeValue, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var d))
                    val = d == Math.Floor(d) && Math.Abs(d) < 1e9 ? JsonValue.Create((int)d) : JsonValue.Create(d);
                else val = JsonValue.Create(e.ChangeValue);
                evs.Add(new JsonObject
                {
                    ["$id"] = (e.Id + 1000).ToString(),
                    ["id"] = e.Id,
                    ["eventType"] = e.EventType,
                    ["ticks"] = e.Ticks,
                    ["changeValue"] = val
                });
            }
            root["$id"] = root["$id"] ?? "1";
            root["VersionCode"] = root["VersionCode"] ?? 1;
            root["MusicScoreEventDataList"] = evs;
            root["NoteList"] = notes;
            root["MusicScoreTicksMax"] = Notes.Count == 0 ? 0 : Notes.Max(n => n.Ticks);
            root["EventArray"] ??= new JsonArray();
            root["FullComboDataHash"] ??= null;
            return root;
        }

        /// <summary>音符类型的可读名字（用于日志/统计）</summary>
        public static string TypeName(ChartNote n)
        {
            return n.NoteBaseType switch
            {
                0 => "tap?",
                1 => "tap",
                2 => "slideStart",
                3 => "flick",
                4 => "traceFlick",
                5 => "slideStep",
                6 => "hiddenStep",
                7 => "hiddenStart?",
                8 => "traceStart",
                9 => "hiddenStart",
                10 => "guideStart",
                11 => "trace",
                12 => "hiddenEnd",
                13 => "guideEnd",
                14 => "guideStep",
                _ => "type" + n.NoteBaseType
            };
        }

        internal static int GetInt(JsonObject o, string key, int def = 0)
        {
            var v = o?[key];
            if (v is null) return def;
            try
            {
                if (v is JsonValue jv)
                {
                    if (jv.TryGetValue<int>(out var i)) return i;
                    if (jv.TryGetValue<double>(out var d)) return (int)Math.Round(d);
                }
                return int.TryParse(v.ToJsonString().Trim('"'), out var p) ? p : def;
            }
            catch { return def; }
        }

        internal static double GetDouble(JsonObject o, string key, double def = 0)
        {
            var v = o?[key];
            if (v is null) return def;
            try
            {
                if (v is JsonValue jv && jv.TryGetValue<double>(out var d)) return d;
                return double.TryParse(v.ToJsonString().Trim('"'), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var p) ? p : def;
            }
            catch { return def; }
        }

        internal static bool GetBool(JsonObject o, string key)
        {
            var v = o?[key];
            if (v is JsonValue jv && jv.TryGetValue<bool>(out var b)) return b;
            return false;
        }
    }

    /// <summary>谱面包（OpenSekai 谱面包 / .sekai 工程）里谱面之外的资料</summary>
    public class ChartMeta
    {
        public string Title = "";
        public string Artist = "";
        public string Composer = "";
        public string Lyricist = "";
        public string Arranger = "";
        public string Singer = "";
        public string Collaboration = "";
        public string Description = "";
        public string Difficulty = "master";
        public int PlayLevel;
        public double OffsetMs;         // 谱面相对音频的偏移（毫秒）
        public double FillerSec;        // 音频开头补白
        public double PreviewStartSec;
        public string AudioName = "";
        public byte[] Audio;
        public string CoverName = "";
        public byte[] Cover;
        public string Id = Guid.NewGuid().ToString();
    }
}
