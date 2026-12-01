namespace KeyboardChanger.Core.Layouts;

/// <summary>
/// One single-character result of pressing a physical key in a layout.
/// </summary>
/// <param name="Character">The character the key produces.</param>
/// <param name="Key">The physical key and shift state that produce it.</param>
public readonly record struct KeyboardLayoutEntry(char Character, PhysicalKey Key);
