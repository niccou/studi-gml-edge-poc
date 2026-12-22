using System.Globalization;
using GmlEdge.Core.Safety;

namespace GmlEdge.Cli;

/// <summary>
/// Options of a command, all written « --name value » except « --quiet » (EN-09, FR-010, FR-017). Each property
/// checks its value when it is read, so a command reads all its options before touching any file.
/// </summary>
public sealed class CommandLineOptions
{
    private const string OptionPrefix = "--";
    private const string QuietOption = "--quiet";
    private const int SecondsPerHour = 3600;
    private const int MinimumSecondsPerBraking = 10;

    // Beyond this duration, generated timestamps would leave the dates that .NET can represent.
    private const decimal MaximumHours = 69_000_000m;

    private readonly Dictionary<string, string> _values;

    private CommandLineOptions(Dictionary<string, string> values) => _values = values;

    /// <summary>Filtered acceleration under which a braking is harsh, in m/s² (EN-12, FR-010). O(1).</summary>
    public decimal Threshold =>
        ReadDecimal("--threshold", -2.5m, value => value < 0, "un nombre strictement négatif");

    /// <summary>Smoothing window, in milliseconds; 0 keeps the raw values (EN-04, FR-007). O(1).</summary>
    public int WindowMs => ReadInteger("--window-ms", 300, 0);

    /// <summary>Time during which a new braking is not counted, in milliseconds (EN-04, FR-009). O(1).</summary>
    public int RefractoryMs => ReadInteger("--refractory-ms", 2000, 0);

    /// <summary>The three settings of the braking detection (EN-04, FR-010). O(1).</summary>
    public SafetyParameters SafetyParameters => new(Threshold, WindowMs, RefractoryMs);

    /// <summary>Distance to the zone under which a warning is displayed, in metres (EN-07, FR-005). O(1).</summary>
    public double WarnDistanceMeters =>
        (double)ReadDecimal("--warn-distance-m", 500m, value => value >= 0, "un nombre positif ou nul");

    /// <summary>Seed of the generator (EN-08, FR-026). O(1).</summary>
    public int Seed => ReadInteger("--seed", 42, int.MinValue);

    /// <summary>Number of brakings to generate (EN-08, FR-027). O(1).</summary>
    public int Brakings => ReadInteger("--brakings", 12, 0);

    /// <summary>Measures per second to generate (EN-08, FR-026). O(1).</summary>
    public int Hz => ReadInteger("--hz", null, 20, 1000);

    /// <summary>Number of GPS points to generate (EN-08, FR-028). O(1).</summary>
    public int GpsPoints => ReadInteger("--gps-points", null, 10);

    /// <summary>Hides the measures and points, never the alerts nor the errors (EN-07, FR-022). O(1).</summary>
    public bool IsQuiet => _values.ContainsKey(QuietOption);

    /// <summary>Duration to generate, long enough for every braking (EN-08, FR-026). O(1).</summary>
    public decimal Hours
    {
        get
        {
            var minimumSeconds = Math.Max(1, (long)Brakings) * MinimumSecondsPerBraking;
            return ReadDecimal(
                "--hours",
                null,
                value => value <= MaximumHours && value * SecondsPerHour >= minimumSeconds,
                $"une durée d'au moins {minimumSeconds} s ({MinimumSecondsPerBraking} s par freinage), en heures");
        }
    }

    /// <summary>Reads the arguments that follow the command name (EN-09, FR-017). O(number of arguments).</summary>
    /// <param name="arguments">Arguments, without the command name.</param>
    /// <param name="allowedOptions">Options accepted by the command.</param>
    /// <exception cref="InvalidCommandLineException">An option is unknown, repeated or has no value.</exception>
    public static CommandLineOptions Parse(IReadOnlyList<string> arguments, IReadOnlyCollection<string> allowedOptions)
    {
        var values = new Dictionary<string, string>();
        for (var index = 0; index < arguments.Count; index++)
        {
            var name = arguments[index];
            if (!allowedOptions.Contains(name))
            {
                throw new InvalidCommandLineException($"option inconnue pour cette commande : « {name} »");
            }

            var value = name == QuietOption ? string.Empty : ReadValue(arguments, ++index, name);
            if (!values.TryAdd(name, value))
            {
                throw new InvalidCommandLineException($"option répétée : {name}");
            }
        }

        return new CommandLineOptions(values);
    }

    /// <summary>Returns an option that the command cannot do without (EN-09, FR-017). O(1).</summary>
    /// <exception cref="InvalidCommandLineException">The option is missing.</exception>
    public string Required(string name) =>
        Optional(name) ?? throw new InvalidCommandLineException($"option obligatoire absente : {name}");

    /// <summary>Returns an option, or null when it is not given (EN-09, FR-025). O(1).</summary>
    public string? Optional(string name) => _values.GetValueOrDefault(name);

    /// <summary>
    /// Returns the path of a file to write, and refuses the path of another given file: writing would destroy
    /// it (EN-09, FR-016). O(1).
    /// </summary>
    /// <param name="name">Option that holds the path to write.</param>
    /// <param name="otherFiles">Options that hold the other paths of the command.</param>
    /// <exception cref="InvalidCommandLineException">The option is missing or the path is already used.</exception>
    public string RequiredOutput(string name, params string[] otherFiles)
    {
        var path = Path.GetFullPath(Required(name));
        var conflict = otherFiles.FirstOrDefault(other => Optional(other) is { } otherPath
            && string.Equals(Path.GetFullPath(otherPath), path, StringComparison.OrdinalIgnoreCase));

        return conflict is null
            ? Required(name)
            : throw new InvalidCommandLineException($"{name} et {conflict} désignent le même fichier, qui serait écrasé");
    }

    /// <summary>Pause between two displayed points, in milliseconds (EN-07, FR-024). O(1).</summary>
    /// <param name="defaultValue">Pause when the option is not given; it depends on the command.</param>
    public int DelayMs(int defaultValue) => ReadInteger("--delay-ms", defaultValue, 0);

    private static string ReadValue(IReadOnlyList<string> arguments, int index, string name)
    {
        if (index >= arguments.Count
            || string.IsNullOrWhiteSpace(arguments[index])
            || arguments[index].StartsWith(OptionPrefix, StringComparison.Ordinal))
        {
            throw new InvalidCommandLineException($"valeur absente pour {name}");
        }

        return arguments[index];
    }

    private int ReadInteger(string name, int? defaultValue, int minimum, int maximum = int.MaxValue)
    {
        if (Optional(name) is null && defaultValue is { } value)
        {
            return value;
        }

        return int.TryParse(Required(name), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var number)
            && number >= minimum
            && number <= maximum
                ? number
                : throw InvalidValue(name, $"un entier entre {minimum} et {maximum}");
    }

    private decimal ReadDecimal(string name, decimal? defaultValue, Predicate<decimal> isAccepted, string expected)
    {
        if (Optional(name) is null && defaultValue is { } value)
        {
            return value;
        }

        const NumberStyles style = NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint;
        return decimal.TryParse(Required(name), style, CultureInfo.InvariantCulture, out var number) && isAccepted(number)
            ? number
            : throw InvalidValue(name, expected);
    }

    private InvalidCommandLineException InvalidValue(string name, string expected) =>
        new($"valeur invalide pour {name} : « {Required(name)} ». Attendu : {expected}");
}
