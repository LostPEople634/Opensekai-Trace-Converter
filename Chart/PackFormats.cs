using System.IO.Compression;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace OpenSekaiTraceTool
{
    /// <summary>OpenSekai 谱面包（.zip）读写</summary>
    public static class OpenSekaiPack
    {
        /// <summary>直接从 OpenSekai 曲库文件夹（含 manifest.json/score.json/音频/曲绘）读取。</summary>
        public static void LoadDirectory(string dir, out ChartScore score, out ChartMeta meta)
        {
            string mp = Path.Combine(dir, "manifest.json");
            if (!File.Exists(mp)) throw new Exception(L.T("cv2_err_manifest"));
            var manifest = JsonNode.Parse(File.ReadAllText(mp, Encoding.UTF8)) as JsonObject
                           ?? throw new Exception(L.T("cv2_err_manifest"));
            int fv = ChartScore.GetInt(manifest, "formatVersion", 1);
            if (fv != 1) throw new Exception(L.T("cv2_err_version", fv));

            string scoreName = Str(manifest, "scoreFileName", "score.json");
            string scorePath = Path.Combine(dir, scoreName);
            if (!File.Exists(scorePath)) throw new Exception(L.T("cv2_err_noscore", scoreName));
            score = ChartScore.Load(scorePath);

            meta = MapMeta(manifest, Path.GetFileName(Path.TrimEndingDirectorySeparator(dir)));

            string audioName = Str(manifest, "audioFileName", "");
            if (audioName.Length > 0)
            {
                string ap = Path.Combine(dir, audioName);
                if (File.Exists(ap)) { meta.AudioName = Path.GetFileName(audioName); meta.Audio = File.ReadAllBytes(ap); }
            }
            // manifest 没写或文件缺失时，兜底找目录里常见音频
            if (meta.Audio == null)
            {
                var fallback = Directory.EnumerateFiles(dir)
                    .FirstOrDefault(f => IsSupportedAudio(Path.GetFileName(f)));
                if (fallback != null)
                {
                    meta.AudioName = Path.GetFileName(fallback);
                    meta.Audio = File.ReadAllBytes(fallback);
                }
            }

            string jacket = Str(manifest, "jacketFileName", "");
            if (jacket.Length > 0)
            {
                string jp = Path.Combine(dir, jacket);
                if (File.Exists(jp)) { meta.CoverName = Path.GetFileName(jacket); meta.Cover = File.ReadAllBytes(jp); }
            }
            if (meta.Cover == null)
            {
                var img = Directory.EnumerateFiles(dir)
                    .FirstOrDefault(f => { var e = Path.GetExtension(f).ToLowerInvariant(); return e is ".png" or ".jpg" or ".jpeg"; });
                if (img != null) { meta.CoverName = Path.GetFileName(img); meta.Cover = File.ReadAllBytes(img); }
            }
        }

        private static ChartMeta MapMeta(JsonObject manifest, string fallbackTitle) => new ChartMeta
        {
            Title = Str(manifest, "scoreTitle", Str(manifest, "title", fallbackTitle)),
            Artist = Str(manifest, "userName", ""),
            Composer = Str(manifest, "composer", ""),
            Lyricist = Str(manifest, "lyricist", ""),
            Arranger = Str(manifest, "arranger", ""),
            Singer = Str(manifest, "singer", ""),
            Collaboration = Str(manifest, "collaborationLabel", ""),
            Description = Str(manifest, "description", ""),
            Difficulty = Str(manifest, "musicDifficultyType", "master"),
            PlayLevel = ChartScore.GetInt(manifest, "playLevel"),
            FillerSec = ChartScore.GetDouble(manifest, "fillerSec"),
            OffsetMs = ChartScore.GetDouble(manifest, "fillerSec") * 1000,
            PreviewStartSec = ChartScore.GetDouble(manifest, "previewStartTimeSec"),
            Id = Str(manifest, "id", Guid.NewGuid().ToString())
        };

        public static void Load(string path, out ChartScore score, out ChartMeta meta)
        {
            using var zip = ZipFile.OpenRead(path);
            var entries = zip.Entries.Where(e => !string.IsNullOrEmpty(e.Name)).ToList();

            var manifests = entries.Where(e => e.FullName.EndsWith("manifest.json", StringComparison.OrdinalIgnoreCase)).ToList();
            if (manifests.Count != 1) throw new Exception(L.T("cv2_err_manifest"));
            var manifestEntry = manifests[0];
            string prefix = manifestEntry.FullName[..^"manifest.json".Length];

            var manifest = JsonNode.Parse(ReadText(manifestEntry)) as JsonObject ?? throw new Exception(L.T("cv2_err_manifest"));
            int fv = ChartScore.GetInt(manifest, "formatVersion", 1);
            if (fv != 1) throw new Exception(L.T("cv2_err_version", fv));

            string scoreName = Str(manifest, "scoreFileName", "score.json");
            var scoreEntry = entries.FirstOrDefault(e => e.FullName.Equals(prefix + scoreName, StringComparison.OrdinalIgnoreCase))
                             ?? throw new Exception(L.T("cv2_err_noscore", scoreName));
            score = ChartScore.Parse(ReadText(scoreEntry));

            meta = MapMeta(manifest, Path.GetFileNameWithoutExtension(path));

            string audioName = Str(manifest, "audioFileName", "");
            if (audioName.Length > 0)
            {
                var ae = entries.FirstOrDefault(e => e.FullName.Equals(prefix + audioName, StringComparison.OrdinalIgnoreCase));
                if (ae != null) { meta.AudioName = Path.GetFileName(audioName); meta.Audio = ReadBytes(ae); }
            }
            string jacket = Str(manifest, "jacketFileName", "");
            if (jacket.Length > 0)
            {
                var je = entries.FirstOrDefault(e => e.FullName.Equals(prefix + jacket, StringComparison.OrdinalIgnoreCase));
                if (je != null) { meta.CoverName = Path.GetFileName(jacket); meta.Cover = ReadBytes(je); }
            }
        }

        public static void Save(string path, ChartScore score, ChartMeta meta)
        {
            string audioName = SafeName(meta.AudioName, "audio.mp3");
            string coverName = meta.Cover != null && meta.Cover.Length > 0 ? SafeName(meta.CoverName, "jacket.png") : "";
            if (!IsSupportedAudio(audioName)) audioName = Path.GetFileNameWithoutExtension(audioName) + ".mp3";

            var manifest = new JsonObject
            {
                ["formatVersion"] = 1,
                ["id"] = string.IsNullOrWhiteSpace(meta.Id) ? Guid.NewGuid().ToString() : meta.Id,
                ["title"] = meta.Title,
                ["scoreTitle"] = meta.Title,
                ["composer"] = meta.Composer ?? "",
                ["lyricist"] = meta.Lyricist ?? "",
                ["arranger"] = meta.Arranger ?? "",
                ["singer"] = meta.Singer ?? "",
                ["collaborationLabel"] = meta.Collaboration ?? "",
                ["description"] = meta.Description ?? "",
                ["audioFileName"] = audioName,
                ["jacketFileName"] = coverName,
                ["scoreFileName"] = "score.json",
                ["videoFileName"] = "",
                ["fillerSec"] = Math.Round(meta.OffsetMs / 1000.0, 6),
                ["secForMusicScoreMaker"] = 120,
                ["previewStartTimeSec"] = Math.Round(meta.PreviewStartSec, 6),
                ["userName"] = meta.Artist ?? "",
                ["musicDifficultyType"] = string.IsNullOrWhiteSpace(meta.Difficulty) ? "master" : meta.Difficulty,
                ["playLevel"] = meta.PlayLevel
            };

            if (File.Exists(path)) File.Delete(path);
            using var zip = ZipFile.Open(path, ZipArchiveMode.Create);
            WriteText(zip, "manifest.json", manifest.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
            WriteText(zip, "score.json", score.ToJson().ToJsonString());
            if (meta.Audio != null && meta.Audio.Length > 0) WriteBytes(zip, audioName, meta.Audio);
            if (meta.Cover != null && meta.Cover.Length > 0 && coverName.Length > 0) WriteBytes(zip, coverName, meta.Cover);
        }

        public static bool IsSupportedAudio(string name)
        {
            string e = Path.GetExtension(name).ToLowerInvariant();
            return e == ".mp3" || e == ".ogg" || e == ".wav";
        }

        private static string SafeName(string name, string fallback)
        {
            if (string.IsNullOrWhiteSpace(name)) return fallback;
            foreach (char c in Path.GetInvalidFileNameChars()) name = name.Replace(c, '_');
            name = name.Replace('/', '_').Replace('\\', '_').Replace(':', '_');
            return name.TrimStart('.').Trim() is { Length: > 0 } s ? s : fallback;
        }

        private static string Str(JsonObject o, string key, string def)
        {
            var v = o?[key];
            if (v is JsonValue jv && jv.TryGetValue<string>(out var s)) return s ?? def;
            return def;
        }

        private static string ReadText(ZipArchiveEntry e)
        {
            using var s = e.Open();
            using var r = new StreamReader(s, Encoding.UTF8, true);
            return r.ReadToEnd();
        }

        private static byte[] ReadBytes(ZipArchiveEntry e)
        {
            using var s = e.Open();
            using var ms = new MemoryStream();
            s.CopyTo(ms);
            return ms.ToArray();
        }

        private static void WriteText(ZipArchive z, string name, string text)
        {
            var e = z.CreateEntry(name, CompressionLevel.Optimal);
            using var s = e.Open();
            var bytes = new UTF8Encoding(false).GetBytes(text);
            s.Write(bytes, 0, bytes.Length);
        }

        private static void WriteBytes(ZipArchive z, string name, byte[] data)
        {
            var e = z.CreateEntry(name, CompressionLevel.Optimal);
            using var s = e.Open();
            s.Write(data, 0, data.Length);
        }
    }

    /// <summary>WebSekai 工程（.sekai）读写：JSON，内含谱面 + 音频/曲绘 base64</summary>
    public static class SekaiProject
    {
        private const string FormatId = "sekai-chart-project";

        public static bool LooksLike(string path)
        {
            try
            {
                using var fs = File.OpenRead(path);
                using var sr = new StreamReader(fs, Encoding.UTF8, true);
                char[] buf = new char[4096];
                int n = sr.Read(buf, 0, buf.Length);
                return new string(buf, 0, n).Contains(FormatId);
            }
            catch { return false; }
        }

        public static void Load(string path, out ChartScore score, out ChartMeta meta)
        {
            var root = JsonNode.Parse(File.ReadAllText(path, Encoding.UTF8)) as JsonObject ?? throw new Exception(L.T("cv2_err_badjson"));
            string fmt = root["format"]?.GetValue<string>() ?? "";
            if (fmt != FormatId) throw new Exception(L.T("cv2_err_notsekai"));
            int ver = ChartScore.GetInt(root, "version", 1);
            if (ver != 1) throw new Exception(L.T("cv2_err_sekversion", ver));
            var p = root["project"] as JsonObject ?? throw new Exception(L.T("cv2_err_noproject"));
            var chart = p["chart"] as JsonObject ?? throw new Exception(L.T("cv2_err_noproject"));
            score = ChartScore.FromJson(chart);

            meta = new ChartMeta
            {
                Title = p["name"]?.GetValue<string>() ?? "chart",
                Artist = p["artist"]?.GetValue<string>() ?? "",
                OffsetMs = ChartScore.GetDouble(p, "offsetMs"),
                FillerSec = ChartScore.GetDouble(p, "offsetMs") / 1000.0
            };
            var au = p["audio"] as JsonObject;
            if (au != null)
            {
                meta.AudioName = au["name"]?.GetValue<string>() ?? "";
                string b64 = au["base64"]?.GetValue<string>();
                if (!string.IsNullOrEmpty(b64)) { try { meta.Audio = Convert.FromBase64String(b64); } catch { } }
            }
            var co = p["cover"] as JsonObject;
            if (co != null)
            {
                meta.CoverName = co["name"]?.GetValue<string>() ?? "";
                string b64 = co["base64"]?.GetValue<string>();
                if (!string.IsNullOrEmpty(b64)) { try { meta.Cover = Convert.FromBase64String(b64); } catch { } }
            }
            // 工程里可能还带 OpenSekai manifest 信息
            var mw = p["makerWrapper"] as JsonObject;
            if (mw != null)
            {
                var osm = mw["_openSekaiManifest"] as JsonObject;
                if (osm != null)
                {
                    meta.Difficulty = (osm["musicDifficultyType"]?.GetValue<string>() ?? meta.Difficulty);
                    meta.PlayLevel = ChartScore.GetInt(osm, "playLevel", meta.PlayLevel);
                }
            }
        }

        public static void Save(string path, ChartScore score, ChartMeta meta)
        {
            var project = new JsonObject
            {
                ["name"] = meta.Title,
                ["artist"] = meta.Artist ?? "",
                ["createdAt"] = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                ["updatedAt"] = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                ["offsetMs"] = Math.Round(meta.OffsetMs, 3),
                ["chart"] = score.ToJson()
            };
            if (meta.Audio != null && meta.Audio.Length > 0)
                project["audio"] = new JsonObject
                {
                    ["name"] = string.IsNullOrWhiteSpace(meta.AudioName) ? "audio.mp3" : meta.AudioName,
                    ["type"] = AudioMime(meta.AudioName),
                    ["base64"] = Convert.ToBase64String(meta.Audio)
                };
            if (meta.Cover != null && meta.Cover.Length > 0)
                project["cover"] = new JsonObject
                {
                    ["name"] = string.IsNullOrWhiteSpace(meta.CoverName) ? "jacket.png" : meta.CoverName,
                    ["type"] = ImageMime(meta.CoverName),
                    ["base64"] = Convert.ToBase64String(meta.Cover)
                };
            project["openSekaiFiles"] = new JsonObject();
            var root = new JsonObject
            {
                ["format"] = FormatId,
                ["version"] = 1,
                ["project"] = project
            };
            File.WriteAllText(path, root.ToJsonString(), new UTF8Encoding(false));
        }

        private static string AudioMime(string name) => Path.GetExtension(name ?? "").ToLowerInvariant() switch
        {
            ".mp3" => "audio/mpeg",
            ".ogg" => "audio/ogg",
            ".wav" => "audio/wav",
            _ => "application/octet-stream"
        };

        private static string ImageMime(string name) => Path.GetExtension(name ?? "").ToLowerInvariant() switch
        {
            ".png" => "image/png",
            ".jpg" or ".jpeg" => "image/jpeg",
            ".webp" => "image/webp",
            _ => "application/octet-stream"
        };
    }
}
