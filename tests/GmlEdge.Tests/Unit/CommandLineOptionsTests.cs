using GmlEdge.Cli;

namespace GmlEdge.Tests.Unit;

public class CommandLineOptionsTests
{
    private static readonly string[] AllOptions =
    [
        "--polygon", "--gps", "--threshold", "--window-ms", "--refractory-ms", "--warn-distance-m", "--delay-ms",
        "--seed", "--brakings", "--hours", "--hz", "--gps-points", "--quiet",
    ];

    [Fact]
    public void UsesTheDocumentedDefaults()
    {
        var options = Parse();

        Assert.Equal(-2.5m, options.Threshold);
        Assert.Equal(300, options.WindowMs);
        Assert.Equal(2000, options.RefractoryMs);
        Assert.Equal(500, options.WarnDistanceMeters);
        Assert.Equal(1000, options.DelayMs(defaultValue: 1000));
        Assert.Equal(42, options.Seed);
        Assert.Equal(12, options.Brakings);
        Assert.False(options.IsQuiet);
        Assert.Null(options.Optional("--gps"));
    }

    [Fact]
    public void ReadsTheGivenValues()
    {
        var options = Parse(
            "--threshold", "-3.5", "--window-ms", "0", "--quiet", "--warn-distance-m", "250.5", "--gps", "trace.json",
            "--delay-ms", "0", "--hours", "0.1", "--brakings", "3", "--hz", "20", "--gps-points", "10", "--seed", "-7");

        Assert.Equal(-3.5m, options.Threshold);
        Assert.Equal(0, options.WindowMs);
        Assert.Equal(250.5, options.WarnDistanceMeters);
        Assert.Equal(0, options.DelayMs(defaultValue: 1000));
        Assert.Equal(0.1m, options.Hours);
        Assert.Equal(20, options.Hz);
        Assert.Equal(10, options.GpsPoints);
        Assert.Equal(-7, options.Seed);
        Assert.True(options.IsQuiet);
        Assert.Equal("trace.json", options.Required("--gps"));
    }

    [Theory]
    [InlineData("--unknown", "1")]
    [InlineData("stray")]
    [InlineData("--gps")]
    [InlineData("--gps", "--quiet")]
    [InlineData("--gps", "")]
    [InlineData("--gps", "a", "--gps", "b")]
    [InlineData("--quiet", "--quiet")]
    public void RejectsUnknownRepeatedOrIncompleteOptions(params string[] arguments)
    {
        Assert.Throws<InvalidCommandLineException>(() => Parse(arguments));
    }

    [Fact]
    public void RejectsAnOptionThatBelongsToAnotherCommand()
    {
        Assert.Throws<InvalidCommandLineException>(() => CommandLineOptions.Parse(["--hz", "100"], ["--gps"]));
    }

    [Fact]
    public void NamesTheMissingRequiredOption()
    {
        var exception = Assert.Throws<InvalidCommandLineException>(() => Parse().Required("--polygon"));

        Assert.Contains("--polygon", exception.Message);
    }

    [Theory]
    [InlineData("--threshold", "0")]
    [InlineData("--threshold", "1")]
    [InlineData("--threshold", "abc")]
    [InlineData("--threshold", "-2,5")]
    [InlineData("--window-ms", "-1")]
    [InlineData("--window-ms", "1.5")]
    [InlineData("--refractory-ms", "-1")]
    [InlineData("--warn-distance-m", "-0.1")]
    [InlineData("--warn-distance-m", "NaN")]
    [InlineData("--delay-ms", "-1")]
    [InlineData("--seed", "99999999999")]
    [InlineData("--brakings", "-1")]
    [InlineData("--hz", "19")]
    [InlineData("--hz", "1001")]
    [InlineData("--gps-points", "9")]
    public void RejectsValuesOutOfRange(string name, string value)
    {
        var exception = Assert.Throws<InvalidCommandLineException>(() => ReadEverything(Parse(name, value)));

        Assert.Contains(name, exception.Message);
    }

    [Theory]
    [InlineData("0.033", "12")]
    [InlineData("0.002", "0")]
    [InlineData("0", "1")]
    [InlineData("100000000", "1")]
    public void RejectsADurationThatIsTooShortOrNotRepresentable(string hours, string brakings)
    {
        Assert.Throws<InvalidCommandLineException>(() => Parse("--hours", hours, "--brakings", brakings).Hours);
    }

    [Fact]
    public void GivesTheMinimumValuesInTheMessages()
    {
        var hz = Assert.Throws<InvalidCommandLineException>(() => Parse("--hz", "19").Hz);
        var hours = Assert.Throws<InvalidCommandLineException>(() => Parse("--hours", "0.01").Hours);

        Assert.Contains("20", hz.Message);
        Assert.Contains("120 s", hours.Message);
    }

    private static CommandLineOptions Parse(params string[] arguments) =>
        CommandLineOptions.Parse(arguments, AllOptions);

    private static void ReadEverything(CommandLineOptions options)
    {
        _ = options.Threshold;
        _ = options.WindowMs;
        _ = options.RefractoryMs;
        _ = options.WarnDistanceMeters;
        _ = options.DelayMs(defaultValue: 0);
        _ = options.Seed;
        _ = options.Brakings;
        _ = options.Optional("--hz") is null ? 0 : options.Hz;
        _ = options.Optional("--gps-points") is null ? 0 : options.GpsPoints;
    }
}
