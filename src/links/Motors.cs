using Timberborn.BaseComponentSystem;
using Timberborn.Workshops;

namespace BeaverEngineering.Api
{
    /// <summary>For other mods. Call it on the main thread, in a running town.</summary>
    public static class Motors
    {
        internal static MotorCrew Crew { get; set; }

        /// <summary>True while a motor adds work at this workplace, or is ready to as soon as its beavers start.</summary>
        public static bool Drives(BaseComponent workplace)
        {
            if (Crew == null || !workplace || !workplace.TryGetComponent<Manufactory>(out var workshop)) return false;
            var state = Crew.Of(workshop)?.State;
            return state == MotorState.Working || state == MotorState.Waiting;
        }
    }
}
