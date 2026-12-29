using System;

namespace BeaverEngineering
{
    /// <summary>The options of the mod. The Mod Settings page writes them; without Mod Settings the defaults stay.</summary>
    public static class EngineeringSettings
    {
        /// <summary>Motors run only while electricians support them.</summary>
        public static bool NeedElectricians { get; private set; } = true;

        /// <summary>A settlement can use 80 motor points at most, and fewer when it is large.</summary>
        public static bool SettlementLimit { get; private set; } = true;

        /// <summary>Fuel generators run only while a control hall's operators watch them.</summary>
        public static bool NeedOperators { get; private set; } = true;

        /// <summary>A beaver at a badwater engine can fall ill.</summary>
        public static bool BadwaterIllness { get; private set; } = true;

        public static event Action Changed;

        public static void Set(bool needElectricians, bool settlementLimit, bool needOperators, bool badwaterIllness)
        {
            if (needElectricians == NeedElectricians && settlementLimit == SettlementLimit
                && needOperators == NeedOperators && badwaterIllness == BadwaterIllness) return;
            NeedElectricians = needElectricians;
            SettlementLimit = settlementLimit;
            NeedOperators = needOperators;
            BadwaterIllness = badwaterIllness;
            Changed?.Invoke();
        }
    }
}
