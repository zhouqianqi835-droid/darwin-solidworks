# Choosing a ranking in Darwin Layout

Click a source under **Rank by**. Darwin reorders the preview immediately. The slider keeps the same item count unless a pin raises the minimum. **Frequent** recalculates the smallest selection covering 80% of the selected score. **My usage** switches back to your own history. Only **Apply to SOLIDWORKS and exit** changes the native layout.

Darwin saves the source choice separately for parts, assemblies and drawings. The sample preview never saves preferences. The four options draw on two sets of recordings. Two options offer approximations, and their labels explain the difference. The app does not download or upload data.

| Option | What controls the order | Limitations |
| --- | --- | --- |
| Markov CAD-1K | Number of tasks with an action cue for a tool | 114 tasks, 41 phrases tested, 30 matched at least once. Narration may omit a tool or describe a cancellation. |
| CAD-CUA | Number of clips with a recognizable tool panel | A manual sample of five part-modeling recordings. Eight tools mapped. |
| GUI Grounding · Click proxy | Likely toolbar presses in three of the CAD-CUA clips | The actual benchmark requires access. This independent sample includes just seven candidates. |
| Elder Research · Method only | Equal contributions from task reach and repeated action mentions in Markov | Darwin adapts two concepts from the paper. No underlying Elder or SOLIDWORKS customer logs are included. |

For your first comparison, choose **Individual buttons** and keep three tools. On a part with no pins, Markov favors Trim Entities, Convert Entities and Smart Dimension. The Elder-inspired method favors Offset Entities in third place because it occurred repeatedly within fewer tasks. Native button application requires the optional add-in.

## Reading the results

External sources rank by their own score. Your opens break ties between equally scored tools, including tools with no evidence. A dash means there was no positive score. An unmentioned command may still be useful. **My usage** keeps the original local ranking. External counts never get added to it.

The application filters by the active document's eligible command IDs. The external samples are pooled across tasks and favor part modeling. An overlapping sketch tool can appear in assembly and drawing previews. The resulting ranks cannot estimate the behavior of a representative population of users. Whole tabs sum mapped tool scores. One recording can contribute to several tools on a tab. A percentage of score covered measures the selected evidence, not the percentage of users who kept those buttons.

## Bring your own verified counts

Open **Sources…**, choose the source slot and click **Import counts…**. A CSV header must be `id,count`. Each row contains a unique eligible 2025 command ID and a nonnegative integer up to 100,000,000. Include at least one positive count. Find the IDs in **Individual buttons → All 3,513 IDs**. Supply a file for the current document type using data you have permission to use. This format is separate from Darwin Sync's exposure CSV.

Darwin stores the normalized numeric pairs in `%LOCALAPPDATA%\Darwin Focus\ranking-<type>-<source>.csv` and the active source in `ranking-<type>.txt`. An import replaces only that slot for that document type. The tile will say **Imported**. **Restore included ranking** clears the override after confirmation. The app cannot verify the origin of imported numbers.

## Attribution and reproducibility

- [Markov AI, CAD-1K Open v2](https://huggingface.co/datasets/markov-ai/cad-1000-hours/tree/a8b90f4a75c7dc01ccd177aad177aca11573e137/solidworks), [CC BY-NC 4.0](https://creativecommons.org/licenses/by-nc/4.0/). The optional local build uses a derived table of counts. [Markov.cjs](source/Native/Markov.cjs) filters the 114 narration files to 31,091 action annotations labeled SOLIDWORKS, matches normalized tool phrases after action verbs, excludes several menu suffixes, and counts both distinct tasks and matching annotations. The tool IDs come from the installed 2025 library. No raw annotations, recordings or models ship with the app. Use this dataset and the two options based on it only for noncommercial purposes under its license.
- [SpacetimeML CAD-CUA](https://huggingface.co/datasets/spacetime-ml/cad-cua/tree/463ac84b84f76b27b2ad7b1f907b194536082ac4), [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). Darwin manually annotated selected panels and toolbar positions and translated these observations into candidate 2025 IDs. The sample used the five smallest SOLIDWORKS archives with action events. The original images and events are excluded.
- [SpacetimeML CAD-CUA Grounding](https://huggingface.co/datasets/spacetime-ml/cad-cua-grounding) inspired the click-based option. No gated records were used. A press location on a sampled toolbar and the surrounding frames only suggest which command was involved.
- [Elder Research, Using Product Log Analytics to Improve User Experience](https://www.elderresearch.com/wp-content/uploads/2020/11/Elder-Research-Case-Study-Using-Log-Analytics-to-Improve-User-Experience_SolidWorks_2020.pdf), figure 1. Darwin substitutes task coverage for popularity and cue count for intensity. It computes `round(500 × tasks / maxTasks + 500 × cues / maxCues)` across the matched vocabulary. The weights and scaling are Darwin's design choices.

### Manual annotation index

The recording IDs below omit the common `cad-000` prefix. Numbers are zero-based positions in each archive's frames.jsonl or events.jsonl. Panels are example frames, with each tool counted at most once per clip. A generic dimension panel alone was excluded from the panel list. Click estimates use left presses over likely controls with nearby visual evidence. Uncertain targets and generic tab switches were omitted.

| Clip | Panel observations and example frames | Click candidates and event positions |
| --- | --- | --- |
| 007 | Circle 4 | — |
| 009 | Circle 45, Boss-Extrude 18, Hole Wizard 52, Circular Sketch Pattern 66, Cut-Extrude 68 | — |
| 012 | Line 2, Revolve 28, Circle 46, Circular Sketch Pattern 59, Cut-Extrude 61, Center Rectangle 71, Boss-Extrude 80 | Smart Dimension 93 |
| 034 | Circle 3, Boss-Extrude 6 | Circle 173 and 301, Boss-Extrude 238 |
| 035 | Line 8, Revolve 30, Circle 33, Hole Wizard 43 | Line 166 and 220, Smart Dimension 812 |

### Optional build with Markov

Run `source\Native\BuildLayout.ps1 -MarkovFolder <path>` using Node.js and the normal Windows build requirements. Point the option to the pinned dataset's SOLIDWORKS folder with the original task-ID subdirectories containing narration.json. Only the narration files are required. The build checks the aggregate input fingerprint. A build without this option omits the Markov aggregate, even after a previous build. Those two slots then support local CSV imports.
