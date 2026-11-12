namespace ImporterContract;

/// <summary>
/// A value an importer needs before it can read its source.
/// </summary>
/// <param name="Name">The key under which the value is received.</param>
/// <param name="Label">The text shown to the person filling the form.</param>
/// <param name="Type">The kind of value, which decides the form control.</param>
/// <param name="IsRequired">Whether the importer cannot run without the value.</param>
public record ImporterParameter(string Name, string Label, ParameterType Type, bool IsRequired);
