using System.Diagnostics;

namespace AdminHelper
{
    internal sealed class AlertWarmup
    {
        private static readonly string[] Icons =
        {
            AlertSymbols.RamboIcon, RyLib.StockIcon.Skull, KillSymbol.FicIcon, KillSymbol.SpacingIcon, KillSymbol.MeleeIcon
        };

        private readonly Stopwatch _spent = new Stopwatch();

        private int _nextIcon;

        public void Step(AlertView view)
        {
            if (view.IsBuilt || GameAccess.Client.scoreLogUI == null) return;

            _spent.Start();
            if (_nextIcon < Icons.Length) RyLib.TextIcons.Tag(Icons[_nextIcon++]);
            else Finish(view);
            _spent.Stop();
        }

        private void Finish(AlertView view)
        {
            if (!view.Build()) return;

            AlertSounds.Load();
            Log.Info("alerts prepared in " + _spent.ElapsedMilliseconds + " ms");
            _spent.Reset();
        }
    }
}
