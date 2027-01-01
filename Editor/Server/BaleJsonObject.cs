using System.Collections;
using System.Collections.Generic;

public class BaleJsonObject : IEnumerable<KeyValuePair<string, object>>
{
    private readonly List<KeyValuePair<string, object>> values = new List<KeyValuePair<string, object>>();

    public void Add(string key, object value)
    {
        values.Add(new KeyValuePair<string, object>(key, value));
    }

    public IEnumerator<KeyValuePair<string, object>> GetEnumerator()
    {
        return values.GetEnumerator();
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }
}
