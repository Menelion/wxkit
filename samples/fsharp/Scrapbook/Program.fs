open WxKit
open Scrapbook
open Scrapbook.Snippet

[<EntryPoint>]
let main args =
    let smoke = args = [| "--smoke" |]
    Application.Run(fun () ->
        let frame = new ScrapbookFrame()
        frame.Show() |> ignore
        if smoke then
            Application.Post(fun () ->
                frame.Add(Text "Copied by the smoke test")
                frame.Copy()
                frame.Paste()
                match frame.Snippets with
                | [ first; second ] when first = second -> ()
                | _ -> failwith "The snippet didn't come back from the clipboard."
                frame.Close(force = true) |> ignore))
