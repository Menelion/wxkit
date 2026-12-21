namespace WxKit.FSharp

open System

/// <summary>The function that says which text a control's members work on, opened with <c>open WxKit.FSharp</c>.</summary>
[<AutoOpen>]
module Text =
    /// <summary>
    /// The text from position <paramref name="first"/> up to <paramref name="last"/>, which isn't
    /// included, as in <c>text.Select(range 5 10)</c>: what C# writes as <c>5..10</c>.
    /// <c>Range.All</c> is all of the text.
    /// </summary>
    let range (first: int) (last: int) = Range(Index first, Index last)
