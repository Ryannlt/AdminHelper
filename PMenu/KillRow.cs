using System;

namespace AdminHelper
{
    internal static class KillRow
    {
        private const string ColorOpen = "<color=#";
        private const string ColorClose = "</color>";

        public static string PaintKiller(string row, string name, string hex)
        {
            return string.IsNullOrEmpty(name) ? row : Paint(row, row.IndexOf(">" + name + ColorClose, StringComparison.Ordinal), hex);
        }

        public static string PaintVictim(string row, string name, string hex)
        {
            return string.IsNullOrEmpty(name) ? row : Paint(row, row.LastIndexOf(">" + name + ColorClose, StringComparison.Ordinal), hex);
        }

        public static string InsertBeforeMethod(string row, string method, string text)
        {
            int at = row.IndexOf("<sprite name=" + method + ">", StringComparison.Ordinal);
            return (at < 0) ? row : row.Insert(at, text);
        }

        private static string Paint(string row, int tagEnd, string hex)
        {
            if (tagEnd < 0 || string.IsNullOrEmpty(hex)) return row;

            int open = row.LastIndexOf(ColorOpen, tagEnd, StringComparison.Ordinal);
            if (open < 0) return row;

            return row.Substring(0, open + ColorOpen.Length) + hex + row.Substring(tagEnd);
        }
    }
}
