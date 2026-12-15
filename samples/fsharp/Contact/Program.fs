open System
open System.IO
open System.Reflection
open WxKit

/// The window named name in the frame, as the type it is.
let find<'T when 'T :> Window> (frame: Frame) name =
    match frame.FindWindow(name: string) with
    | :? 'T as window -> window
    | _ -> invalidOp $"Contact.xrc has no {typeof<'T>.Name} named {name}."

let loadForm () =
    match Assembly.GetExecutingAssembly().GetManifestResourceStream("Contact.xrc") with
    | null -> invalidOp "Contact.xrc is not embedded."
    | stream ->
        use stream = stream
        use bytes = new MemoryStream()
        stream.CopyTo bytes
        XmlResource.Load("Contact.xrc", ReadOnlySpan(bytes.ToArray()))

[<EntryPoint>]
let main args =
    let smoke = args = [| "--smoke" |]
    Application.Run(fun () ->
        loadForm ()
        let frame = XmlResource.Create<Frame>("contact_frame")
        let name = find<TextCtrl> frame "m_name"
        let topic = find<Choice> frame "m_topic"
        let message = find<TextCtrl> frame "m_message"
        let reply = find<CheckBox> frame "m_reply"
        let send = find<Button> frame "m_send"
        let summary () =
            let wanted = if reply.IsChecked then ", who would like a reply" else ""
            $"{topic.StringSelection} from {name.Value.Trim()}{wanted}:\n\n{message.Value.Trim()}"
        let update () = send.IsEnabled <- name.Value.Trim().Length > 0 && message.Value.Trim().Length > 0
        name.TextChanged.Add(fun _ -> update ())
        message.TextChanged.Add(fun _ -> update ())
        send.Click.Add(fun _ ->
            MessageBox.Show(summary (), "Sent", MessageDialogStyle.Ok ||| MessageDialogStyle.IconInformation, frame) |> ignore
            message.Clear())
        let item id =
            match frame.MenuBar with
            | null -> invalidOp "Contact.xrc has no menu bar."
            | menuBar ->
                match menuBar.FindItem(id: int) with
                | null -> invalidOp "Contact.xrc has no such menu item."
                | item -> item
        (item (XmlResource.Id "about_item")).Click.Add(fun _ ->
            MessageBox.Show("A WxKit sample, whose frame is described in XRC.", "About Contact", MessageDialogStyle.Ok ||| MessageDialogStyle.IconInformation, frame) |> ignore)
        (item StandardId.Exit).Click.Add(fun _ -> frame.Close() |> ignore)
        frame.Show() |> ignore
        name.SetFocus()
        if smoke then
            Application.Post(fun () ->
                name.Value <- "Ada"
                message.Value <- "Hello."
                if not send.IsEnabled || not (summary().StartsWith("A question from Ada", StringComparison.Ordinal)) then
                    invalidOp "The form did not fill in."
                frame.Close(force = true) |> ignore))
