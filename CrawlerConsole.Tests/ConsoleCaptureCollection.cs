using Xunit;

namespace CrawlerConsole.Tests;

//Console.Out, Inputer.AnswerYesToAll and StShared.SkipPause are process-wide: the test classes that use them must not
//run in parallel with each other
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class ConsoleCaptureCollection
{
    public const string Name = "ConsoleCapture";
}
