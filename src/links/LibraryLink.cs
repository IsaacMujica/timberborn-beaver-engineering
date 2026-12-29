using System;
using System.Reflection;
using Timberborn.BaseComponentSystem;
using Timberborn.WorkSystem;
using UnityEngine;

namespace BeaverEngineering
{
    /// <summary>
    /// Beaver Library makes experts faster. A motor doesn't multiply that part: without this, both mods together would go far beyond 8 times.
    /// An expert electrician looks after more motors instead, still under the limit of the settlement.
    /// Does nothing without that mod, or with a version that doesn't tell.
    /// </summary>
    internal static class LibraryLink
    {
        private const string Library = "BeaverLibrary";
        private const string TypeName = "BeaverLibrary.Api.ExpertiseSpeed";
        private const string MethodName = "ShareOf";
        private const float MostWorth = 2f;
        private const float Tiny = .01f;
        private static readonly Lazy<Func<BaseComponent, float>> ShareOf = new Lazy<Func<BaseComponent, float>>(Find);
        private static bool _failed;

        /// <summary>The crew's work without its expertise, as a share of what it does now. 1: nothing to take out.</summary>
        internal static float WithoutExpertise(Workplace workplace)
        {
            float shares = 0;
            var workers = 0;
            foreach (var worker in workplace.AssignedWorkers)
            {
                shares += Share(worker);
                workers++;
            }

            return workers == 0 ? 1 : 1 - shares / workers;
        }

        /// <summary>How many beginners this crew is worth. Without that mod: as many as it has beavers.</summary>
        internal static float WorthOf(Workplace workplace)
        {
            var worth = 0f;
            foreach (var worker in workplace.AssignedWorkers) worth += Mathf.Min(MostWorth, 1 / Mathf.Max(1 - Share(worker), Tiny));
            return worth;
        }

        /// <summary>The part of a worker's speed that comes from expertise, 0 to 1.</summary>
        private static float Share(BaseComponent worker)
        {
            if (_failed || ShareOf.Value == null) return 0;
            try
            {
                return Mathf.Clamp01(ShareOf.Value(worker));
            }
            catch (Exception e)
            {
                _failed = true;
                Debug.LogWarning("Beaver Engineering: Beaver Library's expertise can't be read, so it doesn't count for motors and electricians. " + e);
                return 0;
            }
        }

        private static Func<BaseComponent, float> Find()
        {
            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                if (assembly.GetName().Name != Library) continue;
                var method = assembly.GetType(TypeName)?.GetMethod(MethodName, BindingFlags.Public | BindingFlags.Static, null, new[] { typeof(BaseComponent) }, null);
                return method?.ReturnType == typeof(float) ? (Func<BaseComponent, float>)method.CreateDelegate(typeof(Func<BaseComponent, float>)) : null;
            }

            return null;
        }
    }
}
