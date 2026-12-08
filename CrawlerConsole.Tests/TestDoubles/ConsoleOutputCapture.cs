using System;
using System.Globalization;
using System.IO;

namespace CrawlerConsole.Tests.TestDoubles;

//Collects everything written to the console until disposed. Console.Out is process-wide, so the test classes that use
//it belong to ConsoleCaptureCollection
internal sealed class ConsoleOutputCapture : IDisposable
{
    private readonly TextWriter _originalOutput;
    private readonly StringWriter _output = new(CultureInfo.InvariantCulture);

    public ConsoleOutputCapture()
    {
        _originalOutput = Console.Out;
        Console.SetOut(_output);
    }

    public string Text => _output.ToString();

    public string[] Lines => Text.Split(Environment.NewLine);

    public void Dispose()
    {
        Console.SetOut(_originalOutput);
        _output.Dispose();
    }
}
