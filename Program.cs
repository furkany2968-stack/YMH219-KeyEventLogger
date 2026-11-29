using System;
using System.IO;
using System.Threading;
using KeyEventLogger;

string logFilePath = Path.Combine(AppContext.BaseDirectory, "key_events.log");

using var cts = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) =>
{
    e.Cancel = true;
    cts.Cancel();
};

using var logger = new ConsoleKeyEventLogger(logFilePath);
logger.OnKeyEvent += data =>
{
    Console.WriteLine(ConsoleKeyEventLogger.FormatLine(data));
};

Console.WriteLine($"Konsol Key Event Logger başlatıldı. Log dosyası: {logFilePath}");
Console.WriteLine("Yalnızca bu pencere odaktayken basılan tuşlar kaydedilir. Çıkmak için ESC veya Ctrl+C kullanın.");

logger.Run(cts.Token);

Console.WriteLine("Kayıt durduruldu.");
