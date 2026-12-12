namespace Ailot.Application;

/// <summary>A page collected from an open source, already converted from HTML to plain text.</summary>
/// <param name="Url">Page address the text came from.</param>
/// <param name="Title">Page title.</param>
/// <param name="Text">Plain text, without scripts, styles and markup.</param>
public sealed record CollectedPage(string Url, string Title, string Text);
