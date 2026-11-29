using System.Text.RegularExpressions;

namespace Ayikla.Core;

// Turns "WhatsApp Chat with Hiking Club.txt" or "WhatsApp Sohbeti - Yürüyüş.zip" into the group's name.
public static class ChatTitle
{
    static readonly Regex Prefix = new(
        @"^(?:WhatsApp\s+(?:Chat|Sohbeti|Sohbet)(?:\s+with|\s+ile)?\s*[-–:]?\s*)",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    public static string From(string chatFileName, string sourceName)
    {
        var fromChat = Clean(chatFileName);
        if (fromChat.Length > 0 && !fromChat.Equals("_chat", StringComparison.OrdinalIgnoreCase)) return fromChat;
        var fromSource = Clean(sourceName);
        return fromSource.Length > 0 ? fromSource : Path.GetFileNameWithoutExtension(chatFileName);
    }

    static string Clean(string name)
    {
        var stem = Path.GetFileNameWithoutExtension(name).Trim();
        var stripped = Prefix.Replace(stem, "").Trim();
        return stripped.Length > 0 ? stripped : stem;
    }
}
