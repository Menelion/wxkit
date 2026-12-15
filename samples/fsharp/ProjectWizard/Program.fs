open WxKit
open WxKit.FSharp
open ProjectWizard

[<EntryPoint>]
let main args =
    let smoke = args = [| "--smoke" |]
    Application.Run(fun () ->
        let frame = new Frame(null, "Project Wizard", size = Size(480, 360))
        let panel = new Panel(frame)
        let start = new Button(panel, "&New Project...")
        let planLabel = new StaticText(panel, "&Last plan:")
        let plan = new TextCtrl(panel, "None yet", style = (TextCtrlStyle.MultiLine ||| TextCtrlStyle.ReadOnly))
        start.Click.Add(fun _ ->
            use wizard = new NewProjectWizard(frame)
            wizard.Run() |> Option.iter (ProjectPlan.describe >> plan.ChangeValue))
        panel.Sizer <-
            column {
                start
                planLabel |> border (Direction.Left ||| Direction.Right ||| Direction.Top)
                plan |> grow
            }
        frame.Center()
        frame.Show() |> ignore
        start.SetFocus()
        if smoke then
            Application.Post(fun () ->
                do
                    use wizard = new NewProjectWizard(frame)
                    wizard.Exercise()
                    Application.Post(fun () -> wizard.EndModal StandardId.Cancel)
                    if wizard.Run().IsSome then
                        failwith "The canceled wizard gave a plan."
                frame.Close(force = true) |> ignore))
