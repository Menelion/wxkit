module WxKit.FSharp.Tests.TextTests

open System
open WxKit
open WxKit.FSharp
open Xunit

[<Fact>]
let ``selects and replaces a range`` () =
    Gui.withFrame (fun frame ->
        let text = new TextCtrl(frame, "hello world")
        text.Select(range 6 11)
        Assert.Equal("world", text.SelectedText)
        text.Replace(range 0 5, "goodbye")
        Assert.Equal("goodbye world", text.Value)
        text.Select(Range.All)
        Assert.Equal("goodbye world", text.SelectedText))
