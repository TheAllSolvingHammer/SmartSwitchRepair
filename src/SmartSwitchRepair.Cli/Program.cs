using SmartSwitchRepair.Cli;

using var cancellation = new CancellationTokenSource();

Console.CancelKeyPress += (_, args) =>
{
    args.Cancel = true;
    cancellation.Cancel();
};

return (int)await new CommandLine(Console.In, Console.Out, Console.Error).RunAsync(args, cancellation.Token);
