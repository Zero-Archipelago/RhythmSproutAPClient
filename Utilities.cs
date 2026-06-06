using UnityEngine;

namespace RhythmSproutAPClient;

public static class Utilities
{
    public static GameObject FindNestedChild(Transform parent, string name)
    {
        foreach (Transform child in parent)
        {
            if (child.name == name)
                return child.gameObject;
            
            var result = FindNestedChild(child, name);
            if (result != null)
                return result;
        }
        return null;
    }
}