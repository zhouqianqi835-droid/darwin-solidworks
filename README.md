# Darwin Layout for SOLIDWORKS 2025

**Open Darwin Layout.exe** with a part, assembly or drawing open. Finish any current command or sketch and click **Refresh**. Set how much to keep, review the list, and select **Apply to SOLIDWORKS and exit**. You can work directly in SOLIDWORKS. To undo, reopen Darwin with the same document type and choose **Restore original layout**.

## Choose a ranking

Under **Rank by**, click Markov CAD-1K, CAD-CUA, GUI Grounding (click proxy), or Elder Research (method only). **My usage** returns to local history. Click **Frequent** to recalculate the number of tools for the selected source. The preview changes immediately. Apply only after checking the result.

See [source details and setup](Sources.md) for limitations, credits, the optional noncommercial Markov build, and importing real counts. The four options use two collections. The Grounding benchmark is restricted and the Elder report provides no underlying command table. Builds without Markov need imported counts for the Markov and Elder options.

## Set the percentage

- **Whole tabs** uses the actual CommandManager tab list, including hidden tabs. Each tab keeps its stock buttons. In the checked part session, 8 of 24 tabs were visible. At 50%, Darwin would keep 12. At 100%, it would reveal all 24. Use Restore to return to the original eight.
- **Individual buttons** previews actual command IDs in frequency order. Applying this mode requires the optional Darwin Focus add-in included in the program. It requests new native tabs of up to 20 buttons each. Darwin checks the returned IDs and order before hiding the stock tabs. SOLIDWORKS may decline individual commands or a whole layout.
- Drag left for the most-used item and right for everything in the current mode. Pins are always retained and can raise the minimum. The slider moves continuously. The list rounds to whole items. Arrow keys and **− / +** change the count by one. The percentage describes how much to keep.
- **Find** filters the preview without changing the selection. **All 3,513 IDs** includes reference entries. Items labeled **Index only** are outside the current button pool.

[Simulated example with 50% of part buttons](Darwin-layout.png)

## Where the options come from

The local SOLIDWORKS 2025 SP5 command enum contains 3,513 names, including internal actions and macro slots. Darwin matches names against the installed API help and uses toolbar references, document-type hints and the legacy command list. There are 768 distinct candidates overall. Commands can belong to multiple document types.

| Document | Button candidates | At 50% |
| --- | ---: | ---: |
| Part | 608 | 304 |
| Assembly | 541 | 271 |
| Drawing | 453 | 227 |

These are estimates of toolbar eligibility. Some commands require a specific selection, editing mode, license or add-in. Third-party commands outside the enum may be missing. The host decides which button lists it accepts. [Library.cs](source/Native/Library.cs) loads the names. The optional [index generator](source/Native/index.cjs) uses the installed enum for numeric IDs because the help text contains some stale numbers. To regenerate [Index.cs](source/Native/Index.cs), extract the swCommands_e HTML page from the installed English 2025 SP5 api/swcommands.chm and run `source\Native\Reindex.ps1 -HelpPage <path-to-html>` with Node.js installed.

## Teach Darwin your workflow

Select **My usage** for the local ranking described below. External rankings use their own scores, with personal opens breaking ties.

1. Leave the full layout visible initially. Select **Learn from SOLIDWORKS while Darwin is open**, minimize Darwin and work normally. Finish your active command, then click **Refresh**. This stops the temporary listener and loads the saved counts. No installation is required.
2. With the add-in loaded, **Save counts locally until SOLIDWORKS closes** instead starts a listener in SOLIDWORKS. It works after Darwin exits. Refresh to load the latest counts. Uncheck it to stop earlier. Both options start off. Close the optional Sync palette while learning to avoid counting the same opens twice.
3. Click **Frequent** for the smallest selection covering at least 80% of recorded opens, including required pins and the first-ranked item. Adjust it as desired. With no counts, Darwin uses a stable default order. Frequent then starts at one button or the original tab count, subject to pins.

[Levels.cs](source/Native/Levels.cs) ranks by recorded open count. The optional listener records eligible built-in command opens, including those from outside Darwin, in `%LOCALAPPDATA%\Darwin Focus\opens-2025-<type>.txt`. These files contain only IDs and aggregate counts. Stopping the listener retains existing counts. An open may be canceled later. It is evidence of use, not a completed feature.

Darwin also reads previous [Sync palette](Start%20here.md) opens and pins from `usage.json`. Part and assembly previews include legacy sketch history. Tab ranking uses the sum of opens mapped to each English tab, then the most-used command within that tab. Unmapped opens are excluded from tab coverage. Pins, optional imported shared evidence and stable ordering break ties. There is no global popularity feed. The example CSV and preview use synthetic data. Hidden commands receive no negative votes, though their reduced visibility can still affect frequency. Learn with the original tabs occasionally to sample a wider workflow.

## Optional one-time button setup

The add-in is experimental. Choosing a level never installs it.

1. Restore any saved layouts first. Save your work and close SOLIDWORKS.
2. Open **Darwin Layout.exe** and click **Button setup**. Review the installation prompt. Installation needs Windows administrator approval and registers a machine-wide COM add-in in Program Files. Automatic startup stays off.
3. Open SOLIDWORKS and enable **Tools → Add-Ins → Darwin Focus**. Open a document and click **Refresh** in Darwin. Choose **Individual buttons** and confirm that **Apply to SOLIDWORKS and exit** appears.
4. Apply a level. Darwin exits. The native layout is managed by SOLIDWORKS and the loaded add-in. Restore the original tabs before unloading the add-in or closing SOLIDWORKS. The add-in may require enabling again after a restart.

If the host rejects the requested button list, try a smaller selection or use **Whole tabs**. For unregistration, restore each original layout, close SOLIDWORKS, then open **Button setup** from the same build and follow its removal prompts. The inactive DLL remains on disk.

## Restore and recovery

Layouts can be shared across files of the same SOLIDWORKS document type. Keep the program and its `restore-tabs-*.json` files together. Each file records the initial selection and visible tabs for one document type. Switching levels first restores that baseline. A replacement failure attempts to return to the baseline, and an interrupted restore retains its recovery file.

If applying or restoring fails, check that the same add-ins are loaded and the document type matches. Click **Refresh** and restore again. For manual recovery, right-click the CommandManager tab strip and re-enable the names under `Visible` in the appropriate recovery file. If a hidden custom Darwin Focus tab survives an add-in reload, remove only that custom tab through SOLIDWORKS Customize after restoring your original tabs.

## Build and verification

Use Windows x64, .NET Framework 4.8 and SOLIDWORKS 2025 in its standard installation folder. Run in PowerShell from this directory.

```powershell
.\source\Native\BuildLayout.ps1
& '.\Darwin Layout.exe' --test "$env:TEMP" | Out-Null
Get-Content "$env:TEMP\setup-tests.txt"
```

The build embeds the optional add-in. Git excludes compiled programs, vendor assemblies and personal history. The test runs against simulated document types and writes preview images. The following optional check reads the active SOLIDWORKS layout without applying it.

```powershell
& '.\Darwin Layout.exe' --preview "$env:TEMP\darwin-preview.txt" | Out-Null
Get-Content "$env:TEMP\darwin-preview.txt"
```

Simulations cover every button count, persisted counts, search, pins, switching layouts, rollback, stale previews and restore. The host tab list and preview were checked read-only. Live changes, event collection and add-in registration remain untested.

The older **Darwin Sync** palette and **Darwin Focus** tab switcher are optional. Build them with `source\Build.ps1` and `source\Native\Build.ps1` respectively.

[Credits and references](CREDITS.md) · [Citation metadata](CITATION.cff) · [Private GitHub setup](GITHUB.md)
