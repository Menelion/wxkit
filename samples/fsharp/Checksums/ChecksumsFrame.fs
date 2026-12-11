namespace Checksums

open System
open System.IO
open System.Threading
open System.Threading.Tasks
open WxKit
open WxKit.FSharp

/// A folder picker, a button that hashes the folder's files, and the list of their checksums. The
/// hashing runs on a thread pool thread, so the window keeps responding, while a progress dialog,
/// which can cancel it, follows it.
type ChecksumsFrame() as this =
    inherit Frame(null, "Checksums", size = Size(640, 440))
    let panel = new Panel(this)
    // Each label is made just before the control it names, so a screen reader names the control
    // after it.
    let folderLabel = new StaticText(panel, "&Folder:")
    let folder =
        let style = DirPickerCtrlStyle.UseTextCtrl ||| DirPickerCtrlStyle.DirectoryMustExist
        new DirPickerCtrl(panel, Environment.GetFolderPath Environment.SpecialFolder.MyDocuments, "Choose a folder to hash", style = style)
    let compute = new Button(panel, "&Compute Checksums")
    let resultsLabel = new StaticText(panel, "&Checksums:")
    let results = new ListBox(panel)

    let listFiles path =
        try
            Ok(Directory.GetFiles path |> Array.sortWith (fun a b -> String.Compare(a, b, StringComparison.CurrentCulture)) |> List.ofArray)
        with
        | :? IOException
        | :? UnauthorizedAccessException
        | :? ArgumentException as error -> Error error.Message

    /// Hashes the files in the folder, showing their checksums when it's done, or that it was canceled.
    let computeIn path : Task =
        task {
            match listFiles path with
            | Error error ->
                let icon = MessageDialogStyle.Ok ||| MessageDialogStyle.IconError
                MessageBox.Show($"The folder could not be read. {error}", "Checksums", icon, this) |> ignore
            | Ok files ->
                compute.IsEnabled <- false
                results.Clear()
                let style =
                    ProgressDialogStyle.AppModal ||| ProgressDialogStyle.CanAbort ||| ProgressDialogStyle.ElapsedTime ||| ProgressDialogStyle.RemainingTime
                let mutable sums = []
                // The dialog shows the progress the hashing reports from the thread pool, and its
                // Cancel button, or closing this window, cancels the token the hashing stops for.
                let! finished =
                    ProgressDialog.RunAsync("Checksums", "Starting...", (fun progress cancellation ->
                        task {
                            let! computed = Task.Run((fun () -> Checksum.compute files progress cancellation), cancellation)
                            sums <- computed
                        } :> Task), this, max files.Length 1, style)
                // The dialog was canceled as this window closed, which leaves nothing to show the
                // result in.
                if not this.IsDisposed then
                    compute.IsEnabled <- true
                    if not finished then
                        this.SetStatusText "Canceled"
                    else
                        for sum in sums do
                            results.Append(Checksum.describe sum) |> ignore
                        match sums |> List.filter (fun sum -> Result.isError sum.Hash) |> List.length with
                        | 0 -> this.SetStatusText $"{sums.Length} files hashed"
                        | failed -> this.SetStatusText $"{sums.Length} files, {failed} of which could not be read"
        }

    do
        compute.Click.Add(fun _ -> computeIn folder.Path |> ignore)
        panel.Sizer <-
            column {
                folderLabel |> border (Direction.Left ||| Direction.Right ||| Direction.Top)
                folder |> fill
                compute
                resultsLabel |> border (Direction.Left ||| Direction.Right ||| Direction.Top)
                results |> grow
            }
        this.CreateStatusBar() |> ignore
        this.Center()

    member _.ResultCount = results.Count

    member _.ComputeAsync(path: string) = computeIn path
