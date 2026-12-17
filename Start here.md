# Darwin for SOLIDWORKS 2025

**For a simpler interface inside SOLIDWORKS**, open the desired document and run **Darwin Focus.exe**. Run it again in the same document type to restore the previous tabs. Read [the native layout guide](README.md) before using it. Leave the restore JSON files beside the executable.

## Optional learning palette

Darwin is a portable Windows x64 companion. Run **Darwin.exe** from a writable folder. It starts in a separate, temporary sandbox. No installer, API key or SOLIDWORKS license is needed for the sandbox. Live mode uses your installed SOLIDWORKS 2025 session.

## Try it in two minutes

1. Go to **Lab**. Change the number of holes, then choose **Shift last by 5 mm**. The proposed linear pattern fails because its final center is wrong. The calculation only compares one row of coordinates.
2. Select **Load repeated cuts**. This resets the temporary sandbox and simulates six cut opens. Check the suggestion for a repeating feature. **Next** rotates suggestions without recording a rejection.
3. Open **Evidence**. Extruded Cut has six choices. Tools outside the six simulated buttons have no exposure. Try **Optimize** and see which tool moves first. The minus and plus buttons also rerank the layout.
4. Choose **All tools**, search for a tool outside Focus and try it. Check Evidence again. Only fully visible options in that choice are eligible for exposure. Star a command to keep it in Focus. **Ctrl+K** opens search and **Esc** returns to Focus.
5. In **Evidence**, import **Example-synthetic.csv** and optimize. Compare Mirror’s score before and after **Clear shared**. These numbers are invented for testing. There is no live community feed.

## Use your SOLIDWORKS session

Open a part, assembly or drawing in SOLIDWORKS 2025. In Darwin, select **Connect**. Turn on **On top** to keep the palette in reach. Darwin checks the document type and detects sketch editing in parts and assemblies. It keeps separate profiles for each context.

Clicking a tool in live mode requests the actual SOLIDWORKS command. Use the normal selection, acceptance and cancellation controls in SOLIDWORKS. Some commands act immediately, including view changes. A disabled command or failed launch receives no credit. A successful launch counts as an open, even if you later cancel. Native events are best effort and cover only recognized commands. The status line indicates if only palette actions can be tracked.

**Optimize** updates the Darwin palette. It does not rewrite CommandManager tabs. **Undo layout** restores one previous ordering and preserves current pins. **All tools** lists the supported commands for this context. The full SOLIDWORKS interface remains accessible.

**Hide bars** optionally hides visible classic Features, Sketch, Sketch Tools, Assembly, Drawing and Annotation toolbars after showing a confirmation. Many setups have none of these classic bars visible. The snapshot records visibility only. Restore before switching documents or closing SOLIDWORKS. Darwin also tries to restore when disconnected or closed. If interrupted, keep `restore-toolbars.txt` beside the executable, reconnect in the same context and select **Restore bars**. You can also restore individual bars through the SOLIDWORKS toolbar menu.

## What affects ranking

- **Shown** is an opportunity to choose a fully visible button in the current Darwin list, including a visible Discover button. In live mode Darwin checks availability before the launch. Time spent on screen, scrolling, hovering and skipping are not votes. This is a visibility estimate, not eye tracking.
- **Chosen** counts eligible palette choices. Observed native opens and opens without a confirmed exposure add positive evidence only. Darwin makes no assumptions about which native buttons were visible.
- Each command starts with a small preference based on catalog order. For zero-based position `i`, the ranking score is `(chosen + 4 × (0.22 − 0.008 × i)) / (shown + 4) + 0.26 × opens / (opens + 6) + 0.18 × sharedChosen / (sharedShown + 12)`. It is a ranking value, not a probability. Pins come first. The target is 4 to 12 commands, expanding if more are pinned.
- **Discover** prioritizes the least-rotated tools outside Focus. Ties consider the guide for the current context, repeated command opens and shared counts. Next, trying the suggestion, and optimizing with the suggestion in view advance the rotation. The written hints are curated. Repeated opens cannot establish intent, geometry or successful feature creation.

## Data and privacy

Live counts, pins, rotations and layouts are stored in `usage.json` beside the program. Sandbox data stays in memory unless exported. Darwin does not upload data, inspect model geometry, save document names or record keystrokes. Guide links open SOLIDWORKS Help in your browser. Inspect exported files before sharing because counts can reveal work habits.

CSV files have four columns in this order, `context,command,shown,chosen`. Use the exact context and command names from the app. Supply a single row per combination, with positive integer exposures and choices between zero and exposures. Import replaces the entire shared dataset in sandbox or live mode. For team use, sum counts by combination from matching workflows before importing. Export contains local exposure and choice counts only. Imported counts are excluded from export to prevent recirculation. **Clear shared** removes all imported counts from the current mode. Optimize each affected layout again.

## Verification and scope

The test suite checks four contexts, 68 context-specific command entries, hidden-tool scores, rotation, pins, undo, CSV validation, persistence, the coordinate example, and WPF rendering and clicks. A SOLIDWORKS 2025 SP5 smoke test verified connection, event delivery, a blank part and the Isometric command. The other commands, document types and classic toolbar restoration have not all been exercised in a live session. Darwin does not replay CAD workflows or compare actual solids.

To rebuild, close Darwin and run `source\Build.ps1` from PowerShell on Windows with .NET Framework 4.8 and SOLIDWORKS 2025 in the standard installation directory. Run `Darwin.exe --test "C:\path\to\empty-test-folder"` with an existing scratch directory for offline checks. This writes test images, sample history and a text report.

### Guide sources

- [Patterns and mirroring](https://help.solidworks.com/2025/english/SolidWorks/sldworks/c_Patterns_and_Mirroring_top.htm)
- [Linear sketch patterns](https://help.solidworks.com/2025/English/SolidWorks/sldworks/t_Creating_Linear_Sketch_Patterns.htm)
- [Interference detection](https://help.solidworks.com/2025/English/SolidWorks/sldworks/t_detecting_interferences.htm)
- [Auto balloons](https://help.solidworks.com/2025/English/SolidWorks/sldworks/c_Auto_Balloons.htm)
- [Command IDs](https://help.solidworks.com/2025/english/api/swcommands/SolidWorks.Interop.swcommands~SolidWorks.Interop.swcommands.swCommands_e.html)
