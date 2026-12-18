using UnityEngine;

namespace Depot
{
    // One local book per player. Existing stamps and endings stay readable in
    // both directions. A later ticket must never change the three-stamp gate.
    internal sealed class ServiceBook
    {
        const string SaveKey = "Depot.Stamps.03";
        const string EndsKey = "Depot.Endings.06";
        const string FastKey = "Depot.Express.06";
        const string BranchKey = "Depot.Beyond.07";
        const int Complete = 0b111;
        const int Beyond = 1 << (int)Contract.Harbour | 1 << (int)Contract.Cinema;
        readonly bool persistent;
        readonly int[] times = new int[System.Enum.GetValues(typeof(Contract)).Length * 2];
        int stamps, endings, fast;

        public bool NewStamp { get; private set; }
        public bool NewEnding { get; private set; }
        public bool NewExpress { get; private set; }
        public bool NewRecord { get; private set; }
        public bool OpenedLetter { get; private set; }
        public bool HasLetter => (stamps & Complete) == Complete;
        public int Count => (stamps & 1) + ((stamps >> 1) & 1) + ((stamps >> 2) & 1);
        public int BranchCount => (Done(Contract.Harbour) ? 1 : 0) + (Done(Contract.Cinema) ? 1 : 0);
        public int EndingCount => (endings & 1) + (endings >> 1);
        public bool SeenEnding(bool home) => (endings & (home ? 2 : 1)) != 0;
        public bool ExpressDone(Contract job) => (fast & 1 << (int)job) != 0;
        public bool Available(Contract job) => job != Contract.Return || HasLetter;
        public bool Done(Contract job) => job == Contract.Return ? endings != 0 : (stamps & 1 << (int)job) != 0;

        public ServiceBook(bool persistent)
        {
            this.persistent = persistent;
            if (!persistent) return;
            stamps = (PlayerPrefs.GetInt(SaveKey, 0) & Complete) | (PlayerPrefs.GetInt(BranchKey, 0) & Beyond);
            endings = PlayerPrefs.GetInt(EndsKey, 0) & 3;
            fast = PlayerPrefs.GetInt(FastKey, 0) & (Complete | Beyond | 8);
            for (int i = 0; i < times.Length; ++i)
                times[i] = Mathf.Clamp(PlayerPrefs.GetInt(TimeKey(i), 0), 0, 180000);
        }

        // Stable index even when more tickets are added. Duration is recorded
        // in hundredths and excludes the film, pauses and reductions in remaining time.
        static int TimeIndex(Contract job, bool express) => (int)job * 2 + (express ? 1 : 0);
        static string TimeKey(int index) => "Depot.Best.07." + index;
        public int Best(Contract job, bool express) => times[TimeIndex(job, express)];

        public Contract Recommendation => Next(Contract.Living);

        public Contract Next(Contract job)
        {
            // A player starting with one of the riverside stories can finish its pair.
            if (job == Contract.Harbour && !Done(Contract.Cinema)) return Contract.Cinema;
            if (job == Contract.Cinema && !Done(Contract.Harbour)) return Contract.Harbour;
            if (!HasLetter)
            {
                int start = job > Contract.Living ? 0 : (int)job + 1;
                for (int step = 0; step < 3; step++)
                {
                    var next = (Contract)((start + step) % 3);
                    if (!Done(next)) return next;
                }
            }
            if (EndingCount == 0) return Contract.Return;
            if (!Done(Contract.Harbour)) return Contract.Harbour;
            if (!Done(Contract.Cinema)) return Contract.Cinema;
            return Contract.Return;
        }

        public void Close(ShiftState shift, int slot = 0)
        {
            NewStamp = NewEnding = NewExpress = OpenedLetter = NewRecord = false;
            if (!shift.Boarded(slot)) return;
            int bit = 1 << (int)shift.contract;
            if (shift.contract == Contract.Return)
            {
                NewEnding = !SeenEnding(shift.homebound);
                endings |= shift.homebound ? 2 : 1;
            }
            else
            {
                NewStamp = !Done(shift.contract);
                bool hadLetter = HasLetter;
                stamps |= bit;
                OpenedLetter = !hadLetter && HasLetter;
            }
            if (shift.express && !ExpressDone(shift.contract))
            {
                NewExpress = true;
                fast |= bit;
            }
            int index = TimeIndex(shift.contract, shift.express);
            int elapsed = Mathf.CeilToInt(shift.elapsed * 100);
            if (elapsed > 0 && (times[index] == 0 || elapsed < times[index]))
            {
                times[index] = elapsed;
                NewRecord = true;
            }
            if (!persistent || !(NewStamp || NewEnding || NewExpress || NewRecord)) return;
            if (NewStamp)
            {
                PlayerPrefs.SetInt(SaveKey, stamps & Complete);
                PlayerPrefs.SetInt(BranchKey, stamps & Beyond);
            }
            if (NewEnding) PlayerPrefs.SetInt(EndsKey, endings);
            if (NewExpress) PlayerPrefs.SetInt(FastKey, fast);
            if (NewRecord) PlayerPrefs.SetInt(TimeKey(index), elapsed);
            PlayerPrefs.Save();
        }
    }
}
