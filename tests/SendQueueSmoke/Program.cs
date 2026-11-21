using Messenger.Services;
using ECommons.DalamudServices;
using ECommons.ImGuiMethods;

// AI generated code. Production request/result/admission/dispatch wrappers, without native game calls.
static void Check(bool ok, string label) { if(!ok) throw new Exception(label); }
static FixedTellRequest Tell(string name = "First Sender", string text = "hello", ulong cid = 11) => new(name, "Example", 1, cid, text);
long now = 0;
var sent = new List<FixedTellRequest>();
var q = new OutboundChatQueue(r => { sent.Add(r); return null; }, () => now);
Messenger.Messenger.C.OutgoingChatGapMs = 2500;
Check(FixedTellRequest.ShouldQueue(false, "hello"), "ordinary tell eligible");
foreach(var command in new[]{"/r secret", "/reply secret", "/tell <t> secret", "/say text", "/xim", " /echo text"})
    Check(!FixedTellRequest.ShouldQueue(false, command), "slash command excluded: " + command);
Check(!FixedTellRequest.ShouldQueue(true, "channel message"), "ordinary channel windows are excluded");
var activeRecipient = "First Sender";
var original = Tell(activeRecipient);
Check(q.Add(original) == null && q.Add(Tell("Second Sender", "later", 22)) == null, "admit fixed tells");
activeRecipient = "Other Sender"; // Simulates a changed window, target and reply history during backlog.
Check(sent.Count == 0 && q.Count == 2, "no dispatch during enqueue");
q.Tick(); Check(sent.Count == 1 && sent[0].Name == "First Sender" && sent[0].ContentId == 11 && sent[0].WorldId == 1, "immutable recipient/id captured before context changes");
now = 2499; q.Tick(); Check(sent.Count == 1, "minimum gap");
var commandsSentImmediately = 0;
if(!FixedTellRequest.ShouldQueue(false, "/r not-queued")) commandsSentImmediately++;
Check(commandsSentImmediately == 1 && q.Count == 1, "slash command is immediate and not counted");
now = 2500; q.Tick(); Check(sent.Count == 2 && sent[1].Name == "Second Sender", "slash command never resets tell gap");
Check(q.Add(Tell(text: "/bad")) != null && q.Count == 0, "scheduler itself refuses executable requests");

foreach(var path in new[]{"foray", "acquaintance"})
{
    var ran = false; var cleaned = false;
    var result = TellSendAttempt.Literal("/danger", () => ran = true, () => cleaned = true);
    Check(result.Attempted && result.Error != null && !ran && cleaned, path + " wrapper rejects slash literal before interpreter");
}
Check(FixedTellRequest.ExplicitLine("First Sender@Example", "/danger") == "/tell First Sender@Example /danger", "passthrough-disabled slash literal has a fixed tell prefix, never a bare command");
var controlRan = false;
Check(TellSendAttempt.Literal("hello\n/danger", () => controlRan = true, () => {}).Error != null && !controlRan, "no command injection through controls");
var fallback = false; var cleanupCount = 0; var fail = true;
var failureQueue = new OutboundChatQueue(r => TellSendAttempt.Literal(r.Message,
    () => { if(fail) throw new InvalidOperationException(); }, () => cleanupCount++)
    .OrFallback(() => { fallback = true; return null; }), () => now);
Check(failureQueue.Add(Tell()) == null, "admit wrapper failure case");
failureQueue.Tick();
Check(failureQueue.Paused && failureQueue.Count == 1 && !fallback && cleanupCount == 1, "real acquaintance result wrapper retains failure and prohibits uncertain fallback");
now += 5000; failureQueue.Tick(); Check(cleanupCount == 1, "no automatic retry");
fail = false; failureQueue.Retry(); failureQueue.Tick(); Check(failureQueue.Count == 0 && cleanupCount == 2, "explicit retry succeeds");
TellSendAttempt.Unavailable.OrFallback(() => { fallback = true; return null; }); Check(fallback, "fallback only when no native attempt occurred");

var bounded = new OutboundChatQueue(_ => null, () => now);
for(var n = 0; n < OutboundChatQueue.MaximumCount; n++) Check(bounded.Add(Tell()) == null, "fill count bound");
var fullBytes = bounded.RetainedBytes;
Check(bounded.Add(Tell())?.Contains("full") == true && bounded.Count == 32 && bounded.RetainedBytes == fullBytes, "count rejection is explicit, no silent eviction");
bounded.Clear(false); Check(bounded.RetainedBytes == 0 && bounded.Count == 0, "clear releases byte accounting");
Check(bounded.Add(Tell(text: new string('x', 9000))) == null, "first retained-byte allocation");
Check(bounded.Add(Tell(text: new string('x', 9000)))?.Contains("full") == true && bounded.Count == 1, "byte capacity enforced independently of count");
bounded.Clear(false); Check(bounded.Add(Tell()) == null, "admit stale case");
var errors = Notify.Errors;
now += OutboundChatQueue.ConfirmationAgeMs; bounded.Tick();
Check(bounded.Paused && bounded.Count == 1 && Notify.Errors == errors + 1, "stale backlog retained with visible confirmation requirement");
bounded.Retry(); bounded.Tick(); Check(bounded.Count == 0 && !bounded.Paused, "explicit stale confirmation");
Check(bounded.Add(Tell()) == null, "admit after dispatch"); bounded.Clear(false); Check(bounded.Add(Tell()) == null, "replace after clear"); bounded.Tick(); Check(bounded.Count == 1, "clear preserves cooldown");
Svc.ClientState.IsLoggedIn = false; now += 3000; bounded.Tick(); Check(bounded.Count == 1 && bounded.Add(Tell()) != null, "offline guard and admission rejection");
Svc.ClientState.IsLoggedIn = true; bounded.Tick(); Check(bounded.Count == 0, "eligible dispatch after login guard");
OutboundChatQueue reentrant = null;
reentrant = new(_ => { reentrant.Clear(false); return null; }, () => now);
Check(reentrant.Add(Tell()) == null, "reentrant setup"); reentrant.Tick(); Check(!reentrant.Paused && reentrant.Count == 0 && reentrant.RetainedBytes == 0, "safe reentrant clear");
// D1 integration probes: invoke the exact production converter and real tell-result wrapper.
var open = Messenger.VierAIfied.AutoTranslateWords.Open;
var close = Messenger.VierAIfied.AutoTranslateWords.Close;
Messenger.VierAIfied.AutoTranslateWords.RegisterProbe("/r audit-probe-known", 11, "/r audit-probe-known");
Messenger.VierAIfied.AutoTranslateWords.RegisterProbe("Friendly label", 12, "/echo audit-probe-known");
Messenger.VierAIfied.AutoTranslateWords.RegisterProbe("Hello!", 13, "Hello!");
Messenger.VierAIfied.AutoTranslateWords.RegisterProbe("Control label", 14, "\n/echo unsafe-expansion");
var blocked = new[] {
    $"{open}/r audit-probe-unresolved{close}",
    $"{open}/echo audit-probe-unresolved{close}",
    $"   {open}   /r whitespace{close}",
    $"\u200B\uFEFF\u2060 {open}/echo invisible-prefix{close}",
    $"{open}/r unmatched-wrapper",
    $"{close}/echo unmatched-close",
    $"{open}{open}/r nested{close}{close}",
    $"{open}/r audit-probe-known{close}",
    $" {open}Friendly label{close}",
    $"{open}Control label{close}"
};
var cases = 0;
foreach(var removeFormats in new[]{true, false})
{
    ECommons.Automation.Chat.RemoveFormats = removeFormats;
    foreach(var input in blocked)
    {
        ECommons.Automation.Chat.Emitted.Clear();
        var admissionRejected = false;
        try { Messenger.VierAIfied.AutoTranslateWords.ValidateLiteralForQueue(input); }
        catch(ArgumentException) { admissionRejected = true; }
        Check(admissionRejected && ECommons.Automation.Chat.Emitted.Count == 0, "transformed command rejected before production admission");
        foreach(var route in new[]{"foray", "acquaintance"})
        {
            var cleaned = false; var fallbackUsed = false;
            var outcome = TellSendAttempt.Literal(input,
                () => Messenger.VierAIfied.AutoTranslateWords.SendLiteral(input), () => cleaned = true);
            outcome.OrFallback(() => { fallbackUsed = true; return null; });
            Check(outcome.Error != null && cleaned && !fallbackUsed && ECommons.Automation.Chat.Emitted.Count == 0,
                route + " final converter blocks command, cleans up, and never falls back");
        }
        var probeQueue = new OutboundChatQueue(r => TellSendAttempt.Literal(r.Message,
            () => Messenger.VierAIfied.AutoTranslateWords.SendLiteral(r.Message), () => {}).Error, () => now);
        Check(probeQueue.Add(Tell(text: input)) == null, "defensive dispatch probe admission setup");
        probeQueue.Tick();
        Check(probeQueue.Paused && probeQueue.Count == 1 && ECommons.Automation.Chat.Emitted.Count == 0,
            "already-pending transformed command is retained as a failed tell, never executed");
        cases++;
    }
}
ECommons.Automation.Chat.RemoveFormats = true;
ECommons.Automation.Chat.Emitted.Clear();
var normalPhrase = $"{open}Hello!{close}";
Messenger.VierAIfied.AutoTranslateWords.ValidateLiteralForQueue(normalPhrase);
Messenger.VierAIfied.AutoTranslateWords.SendLiteral(normalPhrase);
Check(ECommons.Automation.Chat.Emitted.Count == 1 && ECommons.Automation.Chat.Emitted[0].SequenceEqual(Messenger.VierAIfied.AutoTranslateWords.Fixed(1, 13)), "valid structured auto-translate payload is preserved byte-for-byte");
ECommons.Automation.Chat.Emitted.Clear();
Messenger.VierAIfied.AutoTranslateWords.SendExplicitTell("First Sender@Example", $"{open}/r literal-body{close}");
Check(System.Text.Encoding.UTF8.GetString(ECommons.Automation.Chat.Emitted.Single()) == "/tell First Sender@Example /r literal-body", "explicit fixed prefix neutralizes transformed slash body");
ECommons.Automation.Chat.Emitted.Clear();
Messenger.VierAIfied.AutoTranslateWords.SendLiteral($"Hello {open}/echo interior-slash{close}");
Check(System.Text.Encoding.UTF8.GetString(ECommons.Automation.Chat.Emitted.Single()) == "Hello /echo interior-slash", "interior slash remains literal text");
ECommons.Automation.Chat.Emitted.Clear();
var overlongRejected = false;
try { Messenger.VierAIfied.AutoTranslateWords.SendLiteral(new string('\u3042', 167)); } catch(ArgumentException) { overlongRejected = true; }
Check(overlongRejected && ECommons.Automation.Chat.Emitted.Count == 0, "post-transform UTF-8 limit is enforced before native send");
var changedPrefixRejected = false;
try { Messenger.VierAIfied.AutoTranslateWords.SendExplicitTell($"Fi{open}rst{close} Sender@Example", "hello"); }
catch(ArgumentException) { changedPrefixRejected = true; }
Check(changedPrefixRejected && ECommons.Automation.Chat.Emitted.Count == 0, "a transformed recipient prefix cannot reach native send");
var expandedControlRejected = false;
try { Messenger.VierAIfied.AutoTranslateWords.SendExplicitTell("First Sender@Example", $"{open}Control label{close}"); }
catch(ArgumentException) { expandedControlRejected = true; }
Check(expandedControlRejected && ECommons.Automation.Chat.Emitted.Count == 0, "explicit tell validates final expanded body too");
Messenger.VierAIfied.AutoTranslateWords.SendExplicitTell("First Sender@Example", normalPhrase);
Check(ECommons.Automation.Chat.Emitted.Single().SequenceEqual(System.Text.Encoding.UTF8.GetBytes("/tell First Sender@Example ").Concat(Messenger.VierAIfied.AutoTranslateWords.Fixed(1, 13))), "explicit tell keeps a valid macro payload intact");
ECommons.Automation.Chat.Emitted.Clear();
Messenger.VierAIfied.AutoTranslateWords.Send("/echo deliberate-command");
Check(System.Text.Encoding.UTF8.GetString(ECommons.Automation.Chat.Emitted.Single()) == "/echo deliberate-command", "intentional immediate command behavior unchanged");
Console.WriteLine($"PASS: D1 {cases} transformed-command cases; real converter/wrapper integration; admission rejection; retained dispatch failure; no fallback; valid macro bytes; fixed-prefix neutralization; UTF-8 final bound.");
Console.WriteLine("PASS: fixed recipient/id capture; tell-only admission; immediate slash/channel exclusion without cooldown reset; literal slash/control protection; actual tell-result failure/cleanup/no-fallback; FIFO/gap; count+byte bounds; stale confirmation; retry; logout; cancellation.");

namespace Messenger { public static class Messenger { public static Config C = new(); } public sealed class Config { public int OutgoingChatGapMs = 2500; } }
namespace ECommons.DalamudServices { public static class Svc { public static StateService ClientState = new(); } public sealed class StateService { public bool IsLoggedIn = true; } }
namespace ECommons.ImGuiMethods { public static class Notify { public static int Errors; public static void Error(string _) { Errors++; } public static void Info(string _) {} } }