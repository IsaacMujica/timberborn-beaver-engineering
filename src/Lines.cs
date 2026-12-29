namespace BeaverEngineering
{
    /// <summary>Text for the game's windows, which read the usual rich text marks.</summary>
    internal static class Lines
    {
        internal const string Good = "#8FD46A";
        internal const string Attention = "#F0C75E";
        internal const string Bad = "#F08A72";

        internal static string Head(string text, string colour) => $"<b><color={colour}>{text}</color></b>";
    }
}
