open WxKit
open Settings

[<EntryPoint>]
let main args =
    let smoke = args = [| "--smoke" |]
    Application.Run(fun () ->
        let settings = AppSettings.load AppSettings.defaultPath
        // Set the locale and language before making any window.
        UILocale.UseDefault() |> ignore
        Languages.select settings.Language
        let frame = MainFrame.show settings None
        if smoke then
            Application.Post(fun () ->
                do
                    use dialog = new SettingsDialog(frame, settings)
                    Application.Post(fun () -> dialog.EndModal StandardId.Cancel)
                    dialog.ShowModal() |> ignore
                frame.Close(force = true) |> ignore))
