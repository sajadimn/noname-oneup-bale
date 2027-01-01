using System;
using System.Collections.Generic;

public static class BaleSetupSteps
{
    public static Func<string, string> CreateStartScene;

    public static string GetGameId(string name)
    {
        List<char> id = new List<char>();
        foreach (char letter in (name ?? "").ToLowerInvariant())
        {
            bool isUsed = (letter >= 'a' && letter <= 'z') || (letter >= '0' && letter <= '9');
            if (isUsed)
                id.Add(letter);
            else if (id.Count > 0 && id[id.Count - 1] != '-')
                id.Add('-');
        }

        return new string(id.ToArray()).Trim('-');
    }
}
