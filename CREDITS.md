# Credits and provenance

Darwin is an independent Windows prototype for SOLIDWORKS 2025. The project owner proposed using SOLIDWORKS and identified the feedback loop caused by hiding low-use commands. OpenAI Codex assisted with the design, implementation, documentation and tests.

## What the code uses

The per-user Windows installer is built with [WiX Toolset 3.14.1](https://github.com/wixtoolset/wix3/releases/tag/wix3141rtm), including the standard WixUI support dialogs. Copyright .NET Foundation and contributors. See the [WiX license](https://github.com/wixtoolset/wix3/blob/wix3141rtm/LICENSE.TXT). The app icon adapts Darwin's own chevron.

The ranking options use manual annotations derived from SpacetimeML CAD-CUA (CC BY 4.0) and optional counts derived from Markov AI CAD-1K Open v2 (CC BY-NC 4.0). The GUI Grounding and Elder Research choices are adaptations. See [source details](Sources.md) for the exact inputs, changes, dataset links, method and license terms.

- **Dassault Systèmes SOLIDWORKS** supplies the host application and the locally installed .NET interop assemblies. [IModelDocExtension](https://help.solidworks.com/2025/english/api/sldworksapi/SolidWorks.Interop.sldworks~SolidWorks.Interop.sldworks.IModelDocExtension_members.html) and [CommandTabVisible](https://help.solidworks.com/2024/english/api/sldworksapi/SolidWorks.Interop.sldworks~SolidWorks.Interop.sldworks.IModelDocExtension~CommandTabVisible.html) inform tab enumeration, selection and visibility. [Simplified Interface](https://help.solidworks.com/2025/english/WhatsNew/c_wn2025_ui_simplified_interface.htm) documents the Basic tabs. Darwin uses individual tab visibility and does not switch the entire workspace.
- The slider and palette reference [SOLIDWORKS command identifiers](https://help.solidworks.com/2025/english/api/swcommands/SolidWorks.Interop.swcommands~SolidWorks.Interop.swcommands.swCommands_e.html) and [ISldWorks](https://help.solidworks.com/2025/english/api/sldworksapi/SolidWorks.Interop.sldworks~SolidWorks.Interop.sldworks.ISldWorks_members.html). The four learning hints have [individual documentation links](Start%20here.md#guide-sources).
- The toolbar index derives numeric mappings and document hints from the installed SOLIDWORKS 2025 SP5 swcommands.chm and swCommands_e enum. The project supplies the filtering rules. Native counts use DSldWorksEvents.CommandOpenPreNotify, ActiveDocChangeNotify and OnIdleNotify from the local SOLIDWORKS interop library.
- **Microsoft** supplies Windows, the .NET Framework C# compiler, COM interoperability, WPF and Windows Forms. Builds use installed components. This source repository excludes vendor binaries.
- The native bridge follows the SOLIDWORKS API for [command state](https://help.solidworks.com/2021/English/api/sldworksapi/SolidWorks.Interop.sldworks~SolidWorks.Interop.sldworks.ISldWorks~GetRunningCommandInfo.html), [add-in discovery](https://help.solidworks.com/2024/English/api/sldworksapi/SOLIDWORKS.Interop.sldworks~SOLIDWORKS.Interop.sldworks.ISldWorks~GetAddinObject.html), [CommandManager access](https://help.solidworks.com/2025/English/api/sldworksapi/SOLIDWORKS.Interop.sldworks~SOLIDWORKS.Interop.sldworks.ISldWorks~GetCommandManager.html) and [populating tab boxes](https://help.solidworks.com/2023/English/api/sldworksapi/SOLIDWORKS.Interop.sldworks~SOLIDWORKS.Interop.sldworks.ICommandTabBox~AddCommands.html). The experiment with built-in command IDs is specific to Darwin. Its acceptance by the host is unverified.
- The example CSV is synthetic. Scores, thresholds, tab grouping and simulated examples are project design choices, not usage statistics or recommendations supplied by SOLIDWORKS.

## Earlier design references

These repositories informed the initial brainstorming. The Windows implementation was written separately. It imports no code, assets or libraries from these four projects.

| Reference | Idea considered |
| --- | --- |
| [godhiraj-code/vandal](https://github.com/godhiraj-code/vandal) | Testing interfaces by changing visible elements |
| [puppeteer/replay](https://github.com/puppeteer/replay) | Replaying interactions in a browser |
| [plurid/uitive](https://github.com/plurid/uitive) | Adapting controls to usage |
| [viliusle/miniPaint](https://github.com/viliusle/miniPaint) | Possible browser test application before choosing SOLIDWORKS |

## Citing Darwin

Use the metadata in [CITATION.cff](CITATION.cff) and include the exact version or commit when reporting results. GitHub describes the format in [About CITATION files](https://docs.github.com/en/repositories/managing-your-repositorys-settings-and-features/customizing-your-repository/about-citation-files).

Suggested citation — Darwin contributors (2026). *Darwin Layout for SOLIDWORKS 2025* (version 0.6.1) [Computer software].

No project license has been selected. This is an independent project with no vendor endorsement.
