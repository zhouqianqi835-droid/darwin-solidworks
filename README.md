# Darwin Focus for SOLIDWORKS 2025

[See the four-step visual guide](Darwin-guide.png). It uses the Darwin Sync interface with a simulated SOLIDWORKS part. The preview depends on your saved profile and visible tabs.

**Start with Darwin Sync.exe.** Close the older Darwin palette first, leaving your model open. Click **Connect**. The CommandManager preview shows what will change. The palette dims unavailable commands. When SOLIDWORKS is waiting for a plane, selection, or confirmation, finish or cancel that command in SOLIDWORKS before changing tabs.

1. **Re-rank** adjusts the list in Darwin. Choose **−** or **+** and star any tools to keep.
2. **Apply tabs to SOLIDWORKS and minimize** switches the native CommandManager to the named tabs. Without the optional add-in, this only changes whole tabs. An experimental button-level option is described below.
3. Reopen the minimized Darwin Sync window and click **Restore SOLIDWORKS tabs** before switching layouts, unloading add-ins or closing SOLIDWORKS. Disconnecting alone leaves native tab changes in place. Changes are per document type.

## Optional button matching

**Experimental.** The bridge requests a new native **Darwin Focus** tab containing the selected part, assembly or drawing commands in palette order. It checks the returned command IDs before hiding other tabs. Standard command acceptance by the SOLIDWORKS tab box and live restore are unverified. If SOLIDWORKS rejects the buttons, use **Tabs only**. Existing built-in command groups are never edited.

The add-in needs a one-time Windows administrator registration. It is not installed by opening Darwin Sync. Restore any compact layouts, save your work and close SOLIDWORKS first. From an elevated PowerShell in the repository folder, after building, run

```powershell
.\source\Native\Register.ps1
```

The script copies DarwinRibbon.dll to Program Files under Darwin Focus, registers the .NET COM class and adds **Darwin Focus** to the SOLIDWORKS add-in list. It does not enable automatic startup. Open SOLIDWORKS 2025, enable **Tools → Add-Ins → Darwin Focus**, and connect Darwin Sync. Use **Apply buttons to SOLIDWORKS and minimize**. Restore using the same running add-in before shutting down, since a custom tab can persist after unloading. If a previous hidden Darwin Focus tab remains, remove only that custom tab in SOLIDWORKS Customize after restoring your usual tabs. For unregistration close SOLIDWORKS and run `.\source\Native\Register.ps1 -Remove` as administrator. The inactive DLL remains on disk.

## Legacy tab-only shortcut

1. Open a part, assembly or drawing in the English Windows desktop version of SOLIDWORKS 2025. Finish any active sketch or in-progress command.
2. Run **Darwin Focus.exe** from a writable folder. It selects **Basic Modeling Tools**, **Basic Assembly Tools** or **Basic Drawing Tools**. Where unavailable it tries Features, Assembly or View Layout. If no known tab exists it stops.
3. To restore, run **Darwin Focus.exe** again in the same document type, with the same add-ins loaded. Keep the program and its `restore-tabs-*.json` files together until restored. Check for a pending restore before making unrelated customizations.

Each document type has a separate backup. SOLIDWORKS can share layout changes across documents of the same type and retain them after restart. Darwin resolves names again before writes, brings the destination tab up first, verifies changes and tries to roll back on failure. Keep the backup if restoration is incomplete. To recover manually, right-click the CommandManager tab strip and re-enable the tabs listed under `Visible` in the backup.

The tool hides tabs. It does not remove commands inside a built-in tab, rewrite models, disable add-ins or strip out the FeatureManager tree. The standard SOLIDWORKS **View → Workspace → Simplified Interface** is another option for reducing the surrounding workspace on [supported installations](https://help.solidworks.com/2025/english/WhatsNew/c_wn2025_ui_simplified_interface.htm).

## Learning

With no history, Focus selects the basic tab. If `usage.json` exists, Focus uses the saved live profile from [the optional Darwin palette](Start%20here.md). It keeps recognized groups for pinned commands plus at most one additional group based on the highest score of at least 0.32 among layout commands with at least three opens or twenty shared exposures. Part and assembly layouts also consider sketch commands. The score and command mappings are heuristics. Saving a compact layout does not count hidden tools as rejected.

The native switch runs once and exits. It does not keep a monitoring process running. To adjust the result, restore first, update the palette's live profile, then reapply. The sandbox never writes the live history.

## Build and test

Use Windows x64 with .NET Framework 4.8 and the standard SOLIDWORKS 2025 installation. The first build produces the legacy switcher. The second builds Darwin Sync and DarwinRibbon.dll.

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
