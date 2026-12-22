namespace GmlEdge.Cli;

/// <summary>The command or one of its options is invalid (EN-09, FR-017).</summary>
/// <param name="message">Cause, in French, ready to be displayed.</param>
public sealed class InvalidCommandLineException(string message) : Exception(message);
