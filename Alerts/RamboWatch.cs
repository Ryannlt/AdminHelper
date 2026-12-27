using System.Collections.Generic;

namespace AdminHelper
{
    internal sealed class RamboWatch
    {
        private readonly Dictionary<int, float> _lastSeen = new Dictionary<int, float>();

        public void Reset()
        {
            _lastSeen.Clear();
        }

        public bool IsNew(int playerId, float againSeconds, float now)
        {
            float last;
            bool wasSeen = _lastSeen.TryGetValue(playerId, out last) && now - last < againSeconds;
            _lastSeen[playerId] = now;
            return !wasSeen;
        }
    }
}
