using System;
using System.Collections.Generic;
using UnityEngine;

public class BaleErrors
{
    private const int MaxReports = 10;

    private readonly Action<BaleError> send;
    private readonly HashSet<string> sent = new HashSet<string>();

    public BaleErrors(Action<BaleError> send)
    {
        this.send = send;
    }

    public void Listen()
    {
        Application.logMessageReceived += OnLog;
    }

    public void Report(string message, string stack)
    {
        if (string.IsNullOrEmpty(message) || sent.Count >= MaxReports || !sent.Add(message))
            return;

        send(new BaleError
        {
            message = message,
            stack = stack ?? "",
            version = Application.version,
            device = $"{SystemInfo.operatingSystem} {SystemInfo.deviceModel}"
        });
    }

    public void OnLog(string message, string stack, LogType type)
    {
        if (type == LogType.Exception || type == LogType.Error || type == LogType.Assert)
            Report(message, stack);
    }
}
