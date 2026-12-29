using System;
using System.Globalization;
using System.Linq;

namespace BeaverEngineering
{
    /// <summary>
    /// What the player set for a single good in the grid tower: when motors that make it rest, as a share of the stores or as an amount,
    /// and how much of it motors leave for builders. What is not set follows the marks for all goods.
    /// </summary>
    public readonly struct GoodMark : IEquatable<GoodMark>
    {
        public static readonly GoodMark None = default;
        private const char Percent = '%';
        private const char Between = '|';
        private static readonly GoodMark[] StopSteps =
        {
            None, new GoodMark(0, 0, null), Share(60), Share(70), Share(80), Share(90),
            Amount(25), Amount(50), Amount(100), Amount(200), Amount(400), Amount(800), Amount(1500), Amount(3000),
        };

        private static readonly int?[] KeepSteps = { null, 0, 10, 25, 50, 100, 200, 400, 800 };

        private GoodMark(int? stopPercent, int stopAmount, int? keep)
        {
            StopPercent = stopPercent;
            StopAmount = stopAmount;
            Keep = keep;
        }

        /// <summary>0: never. Null: as for all goods, or an amount.</summary>
        public int? StopPercent { get; }

        /// <summary>0: no amount.</summary>
        public int StopAmount { get; }

        /// <summary>Null: as for all goods.</summary>
        public int? Keep { get; }

        /// <summary>The next or the previous step, without going round at the ends.</summary>
        public GoodMark MoveStop(int by)
        {
            var (percent, amount) = (StopPercent, StopAmount);
            var now = Array.FindIndex(StopSteps, step => step.StopPercent == percent && step.StopAmount == amount);
            var next = StopSteps[Math.Clamp(now + by, 0, StopSteps.Length - 1)];
            return new GoodMark(next.StopPercent, next.StopAmount, Keep);
        }

        public GoodMark MoveKeep(int by) =>
            new GoodMark(StopPercent, StopAmount, KeepSteps[Math.Clamp(Array.IndexOf(KeepSteps, Keep) + by, 0, KeepSteps.Length - 1)]);

        /// <summary>For the save, such as "80%|50", "200|" or "|0".</summary>
        public override string ToString() =>
            (StopAmount > 0 ? StopAmount.ToString(CultureInfo.InvariantCulture) : StopPercent.HasValue ? StopPercent.Value.ToString(CultureInfo.InvariantCulture) + Percent : "")
            + Between + Keep?.ToString(CultureInfo.InvariantCulture);

        /// <summary>Anything unreadable, or a step that this version doesn't have, counts as not set.</summary>
        public static GoodMark Read(string text)
        {
            var parts = text.Split(Between);
            if (parts.Length != 2) return None;
            var stop = StopSteps.FirstOrDefault(step => step.ToString() == parts[0] + Between);
            var keep = KeepSteps.FirstOrDefault(step => step?.ToString(CultureInfo.InvariantCulture) == parts[1]);
            return new GoodMark(stop.StopPercent, stop.StopAmount, keep);
        }

        public bool Equals(GoodMark other) => StopPercent == other.StopPercent && StopAmount == other.StopAmount && Keep == other.Keep;

        public override bool Equals(object other) => other is GoodMark mark && Equals(mark);

        public override int GetHashCode() => HashCode.Combine(StopPercent, StopAmount, Keep);

        public static bool operator ==(GoodMark a, GoodMark b) => a.Equals(b);

        public static bool operator !=(GoodMark a, GoodMark b) => !a.Equals(b);

        private static GoodMark Share(int percent) => new GoodMark(percent, 0, null);

        private static GoodMark Amount(int amount) => new GoodMark(null, amount, null);
    }
}
