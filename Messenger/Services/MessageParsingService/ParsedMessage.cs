using Dalamud.Game.Text.SeStringHandling;
using Dalamud.Game.Text.SeStringHandling.Payloads;
using Messenger.Services.MessageParsingService.Segments;
using System.Text.RegularExpressions;

namespace Messenger.Services.MessageParsingService;
public partial class ParsedMessage
{
    public ISegment[] Segments;

    public ParsedMessage(SeString message)
    {
        List<ISegment> segments = [];
        object currentLink = null; // VierAIfied: clickable links
        foreach(var payload in message.Payloads)
        {
            if(global::Messenger.VierAIfied.ChatLinks.IsLinkPayload(payload)) { currentLink = payload; continue; }
            if(global::Messenger.VierAIfied.ChatLinks.IsLinkTerminator(payload)) { currentLink = null; continue; }
            if(currentLink != null && payload is TextPayload linkText)
            {
                if(!string.IsNullOrEmpty(linkText.Text)) segments.Add(new global::Messenger.VierAIfied.SegmentLink(linkText.Text, currentLink));
                continue;
            }
            if(payload is AutoTranslatePayload atPayload)
            {
                segments.Add(new SegmentAutoTranslate(atPayload.Text));
            }
            else if(payload is TextPayload textPayload)
            {
                if(textPayload.Text == null) continue;
                var splitMessage = EmojiRegex().Split(textPayload.Text).Where(x => x.Length > 0).ToArray();
                PluginLog.Verbose($"Message parts: \n- {splitMessage.Print("\n- ")}");
                foreach(var str in splitMessage)
                {
                    if(str.StartsWith(':') && str.EndsWith(':'))
                    {
                        var e = str[1..^1];
                        if(e.StartsWith("s-"))
                        {
                            if(splitMessage.Length == 1)
                            {
                                segments.Add(new SegmentSticker(e[2..]));
                            }
                            else
                            {
                                segments.Add(new SegmentEmoji(e[2..]));
                            }
                        }
                        else
                        {
                            if(splitMessage.Length == 1)
                            {
                                segments.Add(new SegmentDoubleEmoji(e));
                            }
                            else
                            {
                                segments.Add(new SegmentEmoji(e));
                            }
                        }
                    }
                    else
                    {
                        segments.AddRange(global::Messenger.VierAIfied.ChatLinks.SplitUrls(str)); // VierAIfied: clickable web links
                    }
                }
            }
        }
        Segments = [.. segments];
    }

    public void Draw(Action? postMessageFunction = null)
    {
        foreach(var x in Segments)
        {
            x.Draw(postMessageFunction);
        }
    }

    [GeneratedRegex(@"(:[a-z0-9_-]+:)", RegexOptions.IgnoreCase)]
    private static partial Regex EmojiRegex();
}
