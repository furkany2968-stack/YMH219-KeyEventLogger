using System;
using System.IO;
using System.Text;
using System.Threading;

namespace KeyEventLogger;

public sealed record KeyEventArgsData(
    DateTime Timestamp,
    ConsoleKey Key,
    char KeyChar,
    ConsoleModifiers Modifiers);

public sealed class ConsoleKeyEventLogger : IDisposable
{
    private readonly StreamWriter _writer;
    private bool _disposed;

    public event Action<KeyEventArgsData>? OnKeyEvent;

    public ConsoleKeyEventLogger(string logFilePath)
    {
        var directory = Path.GetDirectoryName(logFilePath);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        _writer = new StreamWriter(logFilePath, append: true, encoding: Encoding.UTF8)
        {
            AutoFlush = true
        };
    }

    public void Run(CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        while (!cancellationToken.IsCancellationRequested)
        {
            if (!Console.KeyAvailable)
            {
                Thread.Sleep(15);
                continue;
            }

            ConsoleKeyInfo keyInfo = Console.ReadKey(intercept: true);

            if (keyInfo.Key == ConsoleKey.Escape)
            {
                break;
            }

            var data = new KeyEventArgsData(
                Timestamp: DateTime.Now,
                Key: keyInfo.Key,
                KeyChar: keyInfo.KeyChar,
                Modifiers: keyInfo.Modifiers);

            string formattedLine = FormatLine(data);
            _writer.WriteLine(formattedLine);
            OnKeyEvent?.Invoke(data);
        }
    }

    public static string FormatLine(KeyEventArgsData data)
    {
        string printableChar = char.IsControl(data.KeyChar)
            ? "-"
            : data.KeyChar.ToString();

        string modifiers = data.Modifiers == 0
            ? "None"
            : data.Modifiers.ToString();

        return $"[{data.Timestamp:yyyy-MM-dd HH:mm:ss.fff}] Key: {data.Key,-12} | Char: {printableChar,-3} | Modifiers: {modifiers}";
    }

    public void Dispose()
    {
        if (_disposed) return;
        _writer.Dispose();
        _disposed = true;
    }
}
