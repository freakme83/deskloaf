using System;
using System.Collections.Generic;
using System.IO;
using System.Web.Script.Serialization;

namespace DeskLoafWin
{
    public sealed class PetPreferences
    {
        public static readonly int[] Sizes = new int[] { 64, 96, 128, 160, 192, 256 };
        public const int DefaultGroundOffset = 0;
        public const int MinGroundOffset = -32;
        public const int MaxGroundOffset = 32;

        private readonly string filePath;
        private int height = 96;
        private ActivityLevel level = ActivityLevel.Normal;
        private bool autonomous = true;
        private bool hidden = false;
        private int groundOffset = DefaultGroundOffset;

        public PetPreferences(string characterId)
            : this(BuildDefaultPath(characterId), true)
        {
        }

        public PetPreferences(string filePath, bool loadExisting)
        {
            this.filePath = filePath;
            if (loadExisting)
            {
                Load();
            }
        }

        private static string BuildDefaultPath(string characterId)
        {
            string safeId = string.IsNullOrEmpty(characterId) ? "default" : SanitizeId(characterId);
            string appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            return Path.Combine(Path.Combine(Path.Combine(appData, "DeskLoaf"), safeId), "preferences.json");
        }

        private static string SanitizeId(string raw)
        {
            char[] invalid = Path.GetInvalidFileNameChars();
            char[] chars = raw.ToCharArray();
            for (int i = 0; i < chars.Length; i++)
            {
                if (Array.IndexOf(invalid, chars[i]) >= 0)
                {
                    chars[i] = '_';
                }
            }
            return new string(chars);
        }

        public int Height
        {
            get { return height; }
            set
            {
                if (Array.IndexOf(Sizes, value) >= 0 && height != value)
                {
                    height = value;
                    Save();
                }
            }
        }

        public ActivityLevel Level
        {
            get { return level; }
            set
            {
                if (level != value)
                {
                    level = value;
                    Save();
                }
            }
        }

        public bool Autonomous
        {
            get { return autonomous; }
            set
            {
                if (autonomous != value)
                {
                    autonomous = value;
                    Save();
                }
            }
        }

        public bool Hidden
        {
            get { return hidden; }
            set
            {
                if (hidden != value)
                {
                    hidden = value;
                    Save();
                }
            }
        }

        public int GroundOffset
        {
            get { return groundOffset; }
            set
            {
                int clamped = ClampOffset(value);
                if (groundOffset != clamped)
                {
                    groundOffset = clamped;
                    Save();
                }
            }
        }

        public static int ClampOffset(int value)
        {
            if (value < MinGroundOffset)
            {
                return MinGroundOffset;
            }
            if (value > MaxGroundOffset)
            {
                return MaxGroundOffset;
            }
            return value;
        }

        private void Load()
        {
            try
            {
                if (!File.Exists(filePath))
                {
                    return;
                }
                string json = File.ReadAllText(filePath);
                Dictionary<string, object> obj = JsonUtil.ParseObject(json, filePath);

                int? loadedHeight = JsonUtil.GetOptionalInt(obj, "characterHeight", filePath);
                if (loadedHeight.HasValue && Array.IndexOf(Sizes, loadedHeight.Value) >= 0)
                {
                    height = loadedHeight.Value;
                }

                object rawLevel;
                if (obj.TryGetValue("activityLevel", out rawLevel) && rawLevel is string)
                {
                    string ls = (string)rawLevel;
                    if (string.Equals(ls, "calm", StringComparison.OrdinalIgnoreCase))
                    {
                        level = ActivityLevel.Calm;
                    }
                    else if (string.Equals(ls, "active", StringComparison.OrdinalIgnoreCase))
                    {
                        level = ActivityLevel.Active;
                    }
                    else
                    {
                        level = ActivityLevel.Normal;
                    }
                }

                object rawAuto;
                if (obj.TryGetValue("autonomousMode", out rawAuto) && rawAuto is bool)
                {
                    autonomous = (bool)rawAuto;
                }

                object rawHidden;
                if (obj.TryGetValue("petHidden", out rawHidden) && rawHidden is bool)
                {
                    hidden = (bool)rawHidden;
                }

                int? loadedOffset = JsonUtil.GetOptionalInt(obj, "groundOffset", filePath);
                if (loadedOffset.HasValue)
                {
                    groundOffset = ClampOffset(loadedOffset.Value);
                }
            }
            catch
            {
                // Keep defaults if preferences file is unreadable or corrupt.
            }
        }

        private void Save()
        {
            try
            {
                string dir = Path.GetDirectoryName(filePath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }
                Dictionary<string, object> obj = new Dictionary<string, object>();
                obj["characterHeight"] = height;
                obj["activityLevel"] = level.ToString().ToLowerInvariant();
                obj["autonomousMode"] = autonomous;
                obj["petHidden"] = hidden;
                obj["groundOffset"] = groundOffset;

                JavaScriptSerializer serializer = new JavaScriptSerializer();
                File.WriteAllText(filePath, serializer.Serialize(obj));
            }
            catch
            {
                // Ignore disk errors when saving preferences.
            }
        }
    }
}
