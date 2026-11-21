using System.Globalization;
using System.Text;

// AI generated code. Only external resolver/evaluator/sanitizer/native dependencies are faked.
// The complete production Encode/AddText/final-validation/Send pipeline is compiled unchanged.
namespace Messenger.VierAIfied
{
    internal static partial class AutoTranslateWords
    {
        internal const char Open = '\uE040';
        internal const char Close = '\uE041';
        private static readonly Dictionary<string, (uint Group, uint Row)> ProbeEntries = new();
        private static readonly Dictionary<uint, string> ProbeExpansions = new();
        internal static void RegisterProbe(string display, uint row, string expanded)
        {
            ProbeEntries[display] = (1, row);
            ProbeExpansions[row] = expanded;
        }
        private static bool Resolve(string phrase, out (uint Group, uint Row) id) => ProbeEntries.TryGetValue(phrase, out id);
        internal static byte[] Fixed(uint group, uint key) => [2, 0x2e, 3, checked((byte)group), checked((byte)(key + 1)), 3];
        private static string EvaluateFinalPayload(byte[] bytes)
        {
            var text = new StringBuilder();
            var from = 0;
            for(var at = 0; at < bytes.Length; at++)
            {
                if(bytes[at] != 2) continue;
                text.Append(Encoding.UTF8.GetString(bytes, from, at - from));
                if(at + 5 >= bytes.Length || bytes[at + 1] != 0x2e || bytes[at + 2] != 3 || bytes[at + 5] != 3
                    || !ProbeExpansions.TryGetValue((uint)(bytes[at + 4] - 1), out var expanded))
                    throw new ArgumentException("Unresolved probe macro");
                text.Append(Open).Append(expanded).Append(Close);
                at += 5;
                from = at + 1;
            }
            text.Append(Encoding.UTF8.GetString(bytes, from, bytes.Length - from));
            return text.ToString();
        }
    }
}
namespace ECommons.Automation
{
    public static class Chat
    {
        public static readonly List<byte[]> Emitted = new();
        public static bool RemoveFormats = true;
        public static string SanitiseText(string text) => RemoveFormats
            ? new string(text.Where(c => char.GetUnicodeCategory(c) != UnicodeCategory.Format).ToArray()) : text;
        public static void SendMessage(string text) => SendMessageUnsafe(Encoding.UTF8.GetBytes(text));
        public static void SendMessageUnsafe(byte[] payload) => Emitted.Add(payload.ToArray());
    }
}