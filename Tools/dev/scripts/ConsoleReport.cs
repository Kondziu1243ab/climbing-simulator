using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;

/// <summary>What the console of the editor shows: numbers of errors and warnings, and the most common messages.</summary>
public static class ConsoleReport
{
    public static string Run()
    {
        const BindingFlags Any = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        Type entries = typeof(EditorWindow).Assembly.GetType("UnityEditor.LogEntries"), entry = typeof(EditorWindow).Assembly.GetType("UnityEditor.LogEntry");
        var counts = new object[] { 0, 0, 0 };
        entries.GetMethod("GetCountsByType", Any).Invoke(null, counts);
        var messages = new Dictionary<string, int>();
        int total = (int)entries.GetMethod("StartGettingEntries", Any).Invoke(null, null);
        object row = Activator.CreateInstance(entry);
        for (int i = 0; i < total; i++)
        {
            entries.GetMethod("GetEntryInternal", Any).Invoke(null, new[] { i, row });
            string first = ((string)entry.GetField("message").GetValue(row)).Split('\n')[0];
            messages[first] = messages.TryGetValue(first, out int seen) ? seen + 1 : 1;
        }
        entries.GetMethod("EndGettingEntries", Any).Invoke(null, null);
        return $"konsola: błędy {counts[0]}, ostrzeżenia {counts[1]}, logi {counts[2]}\n" +
            string.Join("\n", messages.OrderByDescending(pair => pair.Value).Take(8).Select(pair => $"  {pair.Value}x {pair.Key}"));
    }
}
