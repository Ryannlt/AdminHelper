using System.Collections.Generic;
using System.Text;
using HarmonyLib;
using HoldfastGame;
using TMPro;

namespace AdminHelper
{
    [HarmonyPatch(typeof(ScoreLogUI), nameof(ScoreLogUI.DisplayScore))]
    internal static class KillScroll
    {
        private const string Gap = "  ";

        private static readonly StringBuilder Text = new StringBuilder();

        private static bool IsOn
        {
            get { return Settings.Enabled.Value && AdminHelperMod.OverlayVisible && GameAccess.IsLoggedInAdmin; }
        }

        private static void Postfix(Queue<ScoreLogUIEntry> ___scoreLogEntryPool)
        {
            KillLogInfo info = KillLogMarks.Latest;
            KillMark mark = KillLogMarks.For(info);
            if (mark == null || !IsOn) return;

            ScoreLogUIEntry entry = Newest(___scoreLogEntryPool);
            if (entry == null || entry.scoreLogString == null) return;

            if (Settings.KillScrollColors.Value) Paint(entry.scoreLogString, info, mark);
            if (Settings.KillScrollSymbols.Value) AddSymbols(entry.scoreLogString, info.KillMethod, KillLogMarks.SymbolsFor(mark));
        }

        private static void Paint(TMP_Text row, KillLogInfo info, KillMark mark)
        {
            string text = row.text;
            if (!info.KillerIsVictim) text = KillRow.PaintKiller(text, info.KillerName, mark.KillerColor);
            row.text = KillRow.PaintVictim(text, info.VictimName, mark.VictimColor);
        }

        private static void AddSymbols(TMP_Text row, string method, List<KillSymbol> symbols)
        {
            if (symbols.Count == 0) return;

            string plain = row.text;
            row.text = KillRow.InsertBeforeMethod(plain, method, Join(symbols, new SymbolFit()));
            row.text = KillRow.InsertBeforeMethod(plain, method, Join(symbols, SymbolFit.Measure(row)));
        }

        private static string Join(List<KillSymbol> symbols, SymbolFit fit)
        {
            Text.Length = 0;
            for (int i = 0; i < symbols.Count; i++) Text.Append(fit.Apply(symbols[i])).Append(Gap);
            return Text.ToString();
        }

        private static ScoreLogUIEntry Newest(Queue<ScoreLogUIEntry> entries)
        {
            ScoreLogUIEntry newest = null;
            foreach (ScoreLogUIEntry entry in entries) newest = entry;
            return newest;
        }
    }
}
