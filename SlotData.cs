using System.Collections.Generic;
using Newtonsoft.Json.Linq;

namespace RhythmSproutAPClient;

public class SlotData
{
    public readonly Dictionary<string, string> LevelMapping;
    public readonly bool DeathLink;

    public SlotData(Dictionary<string, object> slotDict)
    {
        foreach (var x in slotDict) APConsole.Instance.DebugLog($"{x.Key} {x.Value}");
        if (slotDict.TryGetValue("LevelMapping", out var rawLevelMapping) &&
            rawLevelMapping is JObject levelMappObj)
            LevelMapping = levelMappObj.ToObject<Dictionary<string, string>>() ?? new Dictionary<string, string>();
        else
            LevelMapping = new Dictionary<string, string>();
    }
}