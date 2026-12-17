# Darwin Layout for SOLIDWORKS 2025

**Open Darwin Layout.exe.** This is the main setup tool. It previews a simplification level, applies that level to SOLIDWORKS and exits. Your work stays in SOLIDWORKS. You can close any older Darwin palette.

## Set the level

1. Leave a part, drawing or assembly open. Finish the current command or sketch.
2. Open **Darwin Layout.exe**. It reads the open document type automatically. If you see a waiting message, return to the open document, finish the command and click **Refresh** in Darwin.
3. Choose **Minimal**, **Balanced** or **Detailed**, or click **Darwin pick**. Read the preview. **Native tabs** lists the tabs that will remain. **Native buttons** lists the commands in the custom Darwin Focus tab.
4. Click **Apply to SOLIDWORKS and exit**. Check the resulting tabs in SOLIDWORKS against the preview. No Darwin desktop process needs to stay open.
5. To change levels or undo, reopen **Darwin Layout.exe** with the same document type. Choose another level directly or select **Restore original layout** and **Restore original and exit**.

| Level | Standard installation | With the experimental add-in |
| --- | --- | --- |
| Minimal | 1 tab | 4 buttons |
| Balanced | 2 tabs | 8 buttons |
| Detailed | 4 tabs | 12 buttons |

Numbers are targets. Pins can increase the count, and available tabs can limit it. Without the add-in, Darwin changes which tabs are visible. SOLIDWORKS determines the individual buttons within its built-in tabs. With the add-in, Darwin requests a separate native tab with the ranked tools. The app checks the returned button IDs and order before hiding other tabs. To use whole tabs with the add-in loaded, click **Use tabs**.

[View a simulated button-level preview](Darwin-layout.png)

## How the recommendation works

**The preset sizes are design choices.** The part catalog has 19 supported commands. Darwin considers all 19 when ranking them. A 4-button layout takes the first four, an 8-button layout takes the first eight and a 12-button layout takes the first twelve. Pinned commands come first and can expand a preset. Detailed is a reduced layout. Restore brings back the original SOLIDWORKS tabs.

Darwin reads saved counts from the optional [Darwin Sync palette](Start%20here.md). An open can be a test or a command canceled later. Finishing an operation and creating a valid feature are not measured. The catalog and ranking code are in [Catalog.cs](source/Catalog.cs), [Learning.cs](source/Learning.cs) and [Levels.cs](source/Native/Levels.cs).

| Input | Effect on the ranking |
| --- | --- |
| Pins | Keep these tools first. |
| Palette choices and exposures | Reward choosing a tool when it was available and fully visible. A hidden tool accumulates no missed opportunities. |
| Other supported opens observed by Darwin Sync | Add evidence that the command is useful without assuming that other commands were visible. |
| Starting order | Favors earlier catalog entries when history is sparse. |
| Optional imported CSV | Adds a limited contribution from shared choices and exposures. There is no automatic community feed. The example CSV is synthetic. |

Darwin suggests Balanced below ten recorded opens in the current context. From ten onward it suggests the smallest ranked preset covering at least 80% of recorded opens. If none qualifies it suggests Detailed. These are heuristics. For example, if the top four account for 14 of 20 opens and the top eight account for 18, Balanced wins. This measures past use and cannot predict a new task.

Tab mode uses a separate rule. It starts with the Basic tab for the current document type and falls back to Features, Assembly or View Layout. Extra groups are ranked by local use and shared evidence, preserving pins where possible. A four-command recommendation does not imply that the Basic tab contains precisely those four commands. Layout mode does not log usage or monitor SOLIDWORKS after it exits. You can select any level without recording anything.

## Optional one-time button setup

The add-in is experimental. Choosing a level never installs it.

1. Restore any saved layouts first. Save your work and close SOLIDWORKS.
2. Open **Darwin Layout.exe** and click **Button setup**. Review the installation prompt. Installation needs Windows administrator approval and registers a machine-wide COM add-in in Program Files. Automatic startup stays off.
3. Open SOLIDWORKS and enable **Tools → Add-Ins → Darwin Focus**. Open a document and click **Refresh** in Darwin. Confirm that the preview reads **Native buttons**.
4. Apply a level. Darwin exits. The native tab is managed by SOLIDWORKS and the loaded add-in. Restore the original tabs before unloading the add-in or closing SOLIDWORKS. The add-in may require enabling again after a restart.

If the host rejects the requested button list, use **Use tabs** instead. For unregistration, restore each original layout, close SOLIDWORKS, then open **Button setup** from the same build and follow its removal prompts. The inactive DLL remains on disk.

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

Simulations cover changing levels between launches, rollback, stale previews, command counts, pinning and restoring the original layout. The host tab list and computed levels were checked read-only. Live button creation, live restoration and add-in registration were not tested.

The older **Darwin Sync** palette and **Darwin Focus** tab switcher are optional. Build them with `source\Build.ps1` and `source\Native\Build.ps1` respectively.

[Credits and references](CREDITS.md) · [Citation metadata](CITATION.cff) · [Private GitHub setup](GITHUB.md)
