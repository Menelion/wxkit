open System
open WxKit
open WxKit.FSharp

[<EntryPoint>]
let main _ =
    Translations.Use "WxKitApp" |> ignore
    Application.Run(fun () ->
        let frame = new Frame(null, tr "WxKitApp", size = Size(480, 320))
        let panel = new Panel(frame)
        // A label must come just before the control it names, for screen readers.
        let nameLabel = new StaticText(panel, tr "&Name:")
        let name = new TextCtrl(panel, style = TextCtrlStyle.ProcessEnter)
        let greet = new Button(panel, tr "&Greet")
        let greeting = new StaticText(panel, "")
        let announcer = new LiveRegion(panel)
        let sayHello () =
            let text = name.Value.Trim()
            let message = if text.Length = 0 then tr "Type your name first." else String.Format(tr "Hello, {0}!", text)
            greeting.Label <- message
            announcer.Announce message |> ignore
        greet.Click.Add(fun _ -> sayHello ())
        name.TextEnter.Add(fun _ -> sayHello ())
        panel.Sizer <-
            column {
                nameLabel |> border (Direction.Left ||| Direction.Right ||| Direction.Top)
                name |> fill
                greet
                greeting |> fill
            }
        frame.Center()
        frame.Show() |> ignore
        name.SetFocus())
