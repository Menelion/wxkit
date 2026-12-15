open WxKit
open Editor

[<EntryPoint>]
let main args =
    Application.Run(fun () ->
        let frame = new EditorFrame()
        frame.Show() |> ignore
        match args with
        | [| "--smoke" |] ->
            Application.Post(fun () ->
                task {
                    do! frame.PreviewAndCloseAsync()
                    frame.Close(force = true) |> ignore
                }
                |> ignore)
        | [| path |] -> frame.OpenAsync path |> ignore
        | _ -> ())
