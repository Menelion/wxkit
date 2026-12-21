namespace WxKit;

/// <summary>The measurements of text, which <see cref="GraphicsContext.GetTextMetrics"/> returns.</summary>
/// <param name="Size">How wide and high the text is.</param>
/// <param name="Descent">How far its descenders, as of a g, go below its baseline.</param>
/// <param name="ExternalLeading">The space the font puts above its lines.</param>
public readonly record struct TextMetrics(Size2D Size, double Descent, double ExternalLeading);
