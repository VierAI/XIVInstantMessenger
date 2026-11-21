using System;
using System.Text;

namespace Messenger.Services;

// AI generated code. Only a fixed conversation recipient may enter the queue.
internal sealed record FixedTellRequest(string Name, string WorldName, ushort WorldId, ulong ContentId, string Message)
{
    internal string Address => $"{Name}@{WorldName}";
    internal int RetainedBytes => Encoding.UTF8.GetByteCount(Name) + Encoding.UTF8.GetByteCount(WorldName)
        + Encoding.UTF8.GetByteCount(Message) + sizeof(ushort) + sizeof(ulong);

    internal static bool ShouldQueue(bool generic, string message) => !generic
        && !string.IsNullOrWhiteSpace(message) && !message.TrimStart().StartsWith('/');

    internal static void ValidateText(string message)
    {
        if(string.IsNullOrWhiteSpace(message) || Array.Exists(message.ToCharArray(), char.IsControl))
            throw new ArgumentException("Tell text cannot be empty or contain control characters. Input was kept.");
    }

    internal static void ValidateLiteral(string message)
    {
        ValidateText(message);
        if(message.TrimStart().StartsWith('/'))
            throw new ArgumentException("A contextual tell cannot interpret slash-prefixed literal text. Input was kept.");
    }

    internal static string ExplicitLine(string address, string message)
    {
        ValidateText(message);
        if(string.IsNullOrWhiteSpace(address) || !address.Contains('@') || address.IndexOfAny(['<', '>', '/', '\0', '\r', '\n']) >= 0)
            throw new ArgumentException("A literal tell requires an explicit fixed recipient.");
        return $"/tell {address} {message}";
    }
}

// An unavailable route is different from an attempted send that failed.
internal readonly record struct TellSendAttempt(bool Attempted, string Error)
{
    internal static TellSendAttempt Unavailable => new(false, null);

    internal static TellSendAttempt Literal(string message, Action send, Action cleanup)
    {
        try
        {
            FixedTellRequest.ValidateLiteral(message);
            send();
            return new(true, null);
        }
        catch(Exception)
        {
            return new(true, "Tell send failed. Pending text is retained; retry may duplicate an uncertain send.");
        }
        finally
        {
            cleanup();
        }
    }

    // Never try a second route after an uncertain native result.
    internal string OrFallback(Func<string> fallback) => Attempted ? Error : fallback();
}