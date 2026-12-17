# Darwin Focus for SOLIDWORKS 2025

Reduce the number of native CommandManager tabs in the current document type. Run the same tool again to restore the previous visibility and active tab. The optional learning palette can influence which extra tabs stay visible.

## Switch layouts

1. Open a part, assembly or drawing in the English Windows desktop version of SOLIDWORKS 2025. Finish any active sketch or in-progress command.
2. Run **Darwin Focus.exe** from a writable folder. It selects **Basic Modeling Tools**, **Basic Assembly Tools** or **Basic Drawing Tools**. Where unavailable it tries Features, Assembly or View Layout. If no known tab exists it stops.
3. To restore, run **Darwin Focus.exe** again in the same document type, with the same add-ins loaded. Keep the program and its `restore-tabs-*.json` files together until restored. Check for a pending restore before making unrelated customizations.

Each document type has a separate backup. SOLIDWORKS can share layout changes across documents of the same type and retain them after restart. Darwin resolves names again before writes, brings the destination tab up first, verifies changes and tries to roll back on failure. Keep the backup if restoration is incomplete. To recover manually, right-click the CommandManager tab strip and re-enable the tabs listed under `Visible` in the backup.

The tool hides tabs. It does not remove commands inside a built-in tab, rewrite models, disable add-ins or strip out the FeatureManager tree. The standard SOLIDWORKS **View → Workspace → Simplified Interface** is another option for reducing the surrounding workspace on [supported installations](https://help.solidworks.com/2025/english/WhatsNew/c_wn2025_ui_simplified_interface.htm).

## Learning

With no history, Focus selects the basic tab. If `usage.json` exists, Focus uses the saved live profile from [the optional Darwin palette](Start%20here.md). It keeps recognized groups for pinned commands plus at most one additional group based on the highest score of at least 0.32 among layout commands with at least three opens or twenty shared exposures. Part and assembly layouts also consider sketch commands. The score and command mappings are heuristics. Saving a compact layout does not count hidden tools as rejected.

The native switch runs once and exits. It does not keep a monitoring process running. To adjust the result, restore first, update the palette's live profile, then reapply. The sandbox never writes the live history.

## Build and test

Use Windows x64 with .NET Framework 4.8 and the standard SOLIDWORKS 2025 installation. In PowerShell at the repository root, run the following for native focus and the optional palette respectively.

```powershell
.\source\Native\Build.ps1
.\source\Build.ps1
```

The native build uses the locally installed interop references. No binaries or personal history are distributed through Git. The following checks write reports in the temporary directory. The second check requires an open, idle document and only reads its tab configuration.

```powershell
& '.\Darwin Focus.exe' --test "$env:TEMP\darwin-tests.txt" | Out-Null
& '.\Darwin Focus.exe' --check "$env:TEMP\darwin-plan.txt" | Out-Null
```

Background tests include reordered tabs, restoration, pinning, usage-based selection, and simulated write failure. Live visibility writes and restoration have not been verified against an open SOLIDWORKS window. Test first in a spare workspace where you can restore the layout.

## Repository

[Credits and references](CREDITS.md) · [Citation metadata](CITATION.cff) · [Private GitHub setup](GITHUB.md)
