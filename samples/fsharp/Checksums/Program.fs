open System
open WxKit
open Checksums

[<EntryPoint>]
let main args =
    let smoke = args = [| "--smoke" |]
    Application.Run(fun () ->
        let frame = new ChecksumsFrame()
        frame.Show() |> ignore
        if smoke then
            Application.Post(fun () ->
                task {
                    do! frame.ComputeAsync AppContext.BaseDirectory
                    if frame.ResultCount = 0 then
                        failwith "No checksums were computed."
                    frame.Close(force = true) |> ignore
                }
                |> ignore))
