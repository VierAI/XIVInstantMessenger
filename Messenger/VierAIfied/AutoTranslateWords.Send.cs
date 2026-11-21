using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Messenger.Services;

namespace Messenger.VierAIfied;

// AI generated code. All literal-tell native sends pass this final transformed-payload boundary.
internal static partial class AutoTranslateWords
{
    internal static void Send(string message)
    {
        // Preserve the original checked immediate path for ordinary executable commands.
        if(message.IndexOf(Open) < 0)
        {
            ECommons.Automation.Chat.SendMessage(message);
            return;
        }
        SendCore(message, false, null);
    }

    internal static void SendLiteral(string message) => SendCore(message, true, null);

    internal static void SendExplicitTell(string address, string message)
        => SendCore(FixedTellRequest.ExplicitLine(address, message), false, $"/tell {address} ");

    internal static void ValidateLiteralForQueue(string message)
        => ValidateFinalPayload(Encode(message), true, null);

    private static void SendCore(string message, bool literal, string fixedPrefix)
    {
        var payload = Encode(message);
        // No unwrap, sanitize, macro expansion or other transform is allowed after this check.
        ValidateFinalPayload(payload, literal, fixedPrefix);
        ECommons.Automation.Chat.SendMessageUnsafe(payload);
    }

    private static byte[] Encode(string message)
    {
        var bytes = new List<byte>();
        var i = 0;
        while(i < message.Length)
        {
            var open = message.IndexOf(Open, i);
            var close = open < 0 ? -1 : message.IndexOf(Close, open + 1);
            if(open < 0 || close < 0)
            {
                AddText(bytes, message[i..]);
                break;
            }
            AddText(bytes, message[i..open]);
            var phrase = message[(open + 1)..close];
            if(Resolve(phrase, out var id)) bytes.AddRange(Fixed(id.Group, id.Row));
            else AddText(bytes, phrase);
            i = close + 1;
        }
        return bytes.ToArray();
    }

    private static string WithoutWrappers(string text) => text.Replace(Open.ToString(), "").Replace(Close.ToString(), "");

    private static void AddText(List<byte> bytes, string text)
    {
        var sanitized = ECommons.Automation.Chat.SanitiseText(WithoutWrappers(text));
        if(Array.Exists(sanitized.ToCharArray(), char.IsControl))
            throw new ArgumentException("Converted chat text contains a control character; input was kept.");
        bytes.AddRange(Encoding.UTF8.GetBytes(sanitized));
    }

    private static bool LeadingCommand(string text)
    {
        var visible = WithoutWrappers(text);
        var first = 0;
        while(first < visible.Length && (char.IsWhiteSpace(visible[first])
            || char.GetUnicodeCategory(visible[first]) == UnicodeCategory.Format)) first++;
        return first < visible.Length && visible[first] == '/';
    }

    private static void ValidateFinalPayload(byte[] payload, bool literal, string fixedPrefix)
    {
        if(payload.Length == 0 || payload.Length > 500)
            throw new ArgumentException("Converted chat must contain 1–500 UTF-8 bytes; input was kept.");
        if(!literal && fixedPrefix == null) return; // Deliberate executable-command mode only.

        // Raw bytes catch unknown/unwrapped text; evaluated text catches known command macros.
        var raw = Encoding.UTF8.GetString(payload);
        var expanded = ECommons.Automation.Chat.SanitiseText(WithoutWrappers(EvaluateFinalPayload(payload)));
        if(string.IsNullOrWhiteSpace(expanded) || Array.Exists(expanded.ToCharArray(), char.IsControl))
            throw new ArgumentException("Converted tell text is empty or unsafe; input was kept.");
        if(literal && (LeadingCommand(raw) || LeadingCommand(expanded)))
            throw new ArgumentException("Converted literal tell text would be a slash command; input was kept.");
        if(fixedPrefix != null && (!payload.AsSpan().StartsWith(Encoding.UTF8.GetBytes(fixedPrefix))
            || !expanded.StartsWith(fixedPrefix, StringComparison.Ordinal)))
            throw new ArgumentException("The converted tell lost its fixed recipient prefix; input was kept.");
    }
}