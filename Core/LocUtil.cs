using System;

namespace RelicArchive.Core
{
    /// <summary>
    /// 本地化安全访问器：统一通过 ModHelper.GetLocalized 读取模组 CSV，
    /// 找不到或异常时返回传入的兜底文本或键名。
    /// </summary>
    public static class LocUtil
    {
        public static string Get(string key, string fallback = null)
        {
            if (string.IsNullOrEmpty(key))
            {
                return fallback ?? string.Empty;
            }
            try
            {
                string val = ModHelper.GetLocalized(ModContext.ModId, key);
                if (!string.IsNullOrEmpty(val) && val != key)
                {
                    return val;
                }
            }
            catch
            {
            }
            return fallback ?? key;
        }

        public static string Format(string key, string fallback, params object[] args)
        {
            string template = Get(key, fallback);
            if (args == null || args.Length == 0)
            {
                return template;
            }
            try
            {
                return string.Format(template, args);
            }
            catch (FormatException)
            {
                return template;
            }
        }
    }
}
