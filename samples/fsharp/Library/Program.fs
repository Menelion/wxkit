open WxKit
open Library

[<EntryPoint>]
let main args =
    let smoke = args = [| "--smoke" |]
    Application.Run(fun () ->
        let frame = new LibraryFrame()
        frame.Show() |> ignore
        if smoke then
            Application.Post(fun () ->
                frame.Exercise()
                frame.Close(force = true) |> ignore))
