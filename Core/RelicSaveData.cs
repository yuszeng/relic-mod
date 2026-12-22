using System;

namespace RelicArchive.Core
{
    /// <summary>
    /// 模组级存档数据读写封装：统一使用 "relic_" 前缀键存入 PlayerStore.Instance.ModData()，
    /// 不修改原版存档格式，且与其它模组完全隔离。
    /// </summary>
    public static class RelicSaveData
    {
        private const string Prefix = "relic_";

        public static string GetString(string key, string defaultValue = "")
        {
            var data = PlayerStore.Instance?.ModData();
            if (data != null && data.TryGetValue(Prefix + key, out string val))
            {
                return val;
            }
            return defaultValue;
        }

        public static void SetString(string key, string value)
        {
            var data = PlayerStore.Instance?.ModData();
            if (data == null)
            {
                return;
            }
            data[Prefix + key] = value ?? string.Empty;
        }

        public static int GetInt(string key, int defaultValue = 0)
        {
            string raw = GetString(key, null);
            return int.TryParse(raw, out int parsed) ? parsed : defaultValue;
        }

        public static void SetInt(string key, int value)
        {
            SetString(key, value.ToString());
        }

        public static bool GetBool(string key, bool defaultValue = false)
        {
            string raw = GetString(key, null);
            if (string.IsNullOrEmpty(raw))
            {
                return defaultValue;
            }
            return raw == "1" || string.Equals(raw, "true", StringComparison.OrdinalIgnoreCase);
        }

        public static void SetBool(string key, bool value)
        {
            SetString(key, value ? "1" : "0");
        }
    }
}
