using System;
using System.Collections.Generic;
using System.Linq;
using C = SolidWorks.Interop.swcommands.swCommands_e;

public class Tool {
    public int Id;
    public string Name, Icon, Hint;
    public Tool(C command,string name,string icon,string hint) {
        Id=(int)command; Name=name; Icon=icon; Hint=hint;
    }
}
public static class Catalog {
    public static readonly string[] Modes={"Part","Sketch","Assembly","Drawing"};
    public static readonly string[] Help={
        "c_Patterns_and_Mirroring_top","t_Creating_Linear_Sketch_Patterns",
        "t_detecting_interferences","c_Auto_Balloons"
    };
    public static readonly string[] GuideNames={"Patterns and mirroring","Linear sketch patterns","Interference detection","Auto balloons"};
    public static readonly string[] Triggers={"Extruded Cut","Circle","Mate","Balloon"};
    public static readonly string[] Alternatives={"Linear Pattern","Linear Sketch Pattern","Interference Detection","Auto Balloon"};
    public static readonly string[] Reasons={
        "Repeated cuts detected. If the spacing is uniform, pattern one cut.",
        "Several circles opened. For an evenly spaced row, repeat one circle.",
        "After adding mates, check the assembly for overlapping components.",
        "Several balloons opened. Try labeling the view in one operation."
    };
    static Tool T(C c,string n,string g,string h){return new Tool(c,n,g,h);}
    static readonly Tool measure=T(C.swCommands_Measure,"Measure","dim","Inspect distances and angles between selections.");
    static readonly Tool normal=T(C.swCommands_NormalTo,"Normal To","plane","Look straight at a selected planar face.");
    static readonly Tool iso=T(C.swCommands_Isometric,"Isometric","cube","Return to a three-dimensional standard view.");
    static readonly Tool zoom=T(C.swCommands_ZoomToFit,"Zoom to Fit","fit","Fit the entire model or sheet in the viewport.");
    static readonly Tool dim=T(C.swCommands_SmartDimension,"Smart Dimension","dim","Select geometry to place a driving or reference dimension.");
    static readonly Tool mass=T(C.swCommands_MassProperties,"Mass Properties","cube","Inspect volume, mass and center of mass.");
    static readonly Tool section=T(C.swCommands_SectionView,"Section View","plane","Inspect the interior with a temporary section.");
    static readonly Tool sketch=T(C.swCommands_Sketch,"Sketch","pen","Choose a plane or planar face to start a sketch.");
    public static readonly Tool[][] Sets={
        new[]{
            sketch,T(C.swCommands_ExtrudedBossBase,"Extruded Boss/Base","extrude","Add material from a profile."),
            T(C.swCommands_ExtrudedCut,"Extruded Cut","cut","Remove material along a profile."),T(C.swCommands_Fillet,"Fillet","arc","Round selected edges."),
            T(C.swCommands_HoleWizard,"Hole Wizard","hole","Choose a standard hole type and place one or more positions."),measure,
            T(C.swCommands_LinearPattern,"Linear Pattern","grid","Repeat a seed feature along one or two directions."),
            T(C.swCommands_CircularPattern,"Circular Pattern","radial","Repeat a feature around an axis."),
            T(C.swCommands_Mirror,"Mirror","mirror","Reflect features or bodies about a plane."),
            T(C.swCommands_Chamfer,"Chamfer","bevel","Bevel the selected edges."),
            T(C.swCommands_RevolvedBossBase,"Revolved Boss/Base","radial","Spin a profile around an axis."),
            T(C.swCommands_Shell,"Shell","cube","Hollow a solid to a specified thickness."),
            T(C.swCommands_SweptBossBase,"Swept Boss/Base","arc","Carry a section along a path."),
            T(C.swCommands_LoftedBossBase,"Lofted Boss/Base","extrude","Connect profiles with a transition."),
            mass,section,normal,iso,zoom
        },
        new[]{
            T(C.swCommands_Line,"Line","line","Draw connected line segments."),
            T(C.swCommands_Rectangle,"Rectangle","box","Specify opposite corners."),
            T(C.swCommands_Circle,"Circle","circle","Choose a center and radius."),dim,
            T(C.swCommands_TrimEntities,"Trim Entities","cut","Trim geometry at intersections."),
            T(C.swCommands_ConvertEntities,"Convert Entities","plane","Project selected edges into the sketch."),
            T(C.swCommands_LinearSketchPattern,"Linear Sketch Pattern","grid","Repeat selected entities at regular intervals."),
            T(C.swCommands_MirrorEntities,"Mirror Entities","mirror","Reflect sketch geometry about a centerline."),
            T(C.swCommands_OffsetEntities,"Offset Entities","box","Offset a chain of edges or sketch entities."),
            T(C.swCommands_Centerline,"Centerline","line","Create a construction axis for a revolve or mirror."),
            T(C.swCommands_CentreRectangle,"Center Rectangle","box","Anchor a rectangle around its center."),
            T(C.swCommands_SketchFillet,"Sketch Fillet","arc","Round the corner between sketch segments."),
            T(C.swCommands_CircularSketchPattern,"Circular Sketch Pattern","radial","Repeat geometry around a center point."),
            T(C.swCommands_FullyDefineSketch,"Fully Define Sketch","dim","Review proposed relations and dimensions before accepting."),
            T(C.swCommands_Spline,"Spline","arc","Draw a curve through control points."),normal,measure,zoom
        },
        new[]{
            T(C.swCommands_InsertComponents,"Insert Components","cube","Bring a part or subassembly into the assembly."),
            T(C.swCommands_Mate,"Mate","mirror","Constrain the position of components."),
            T(C.swCommands_MoveComponent,"Move Component","line","Test permitted motion by dragging a component."),
            T(C.swCommands_RotateComponent,"Rotate Component","radial","Rotate a component within its remaining degrees of freedom."),measure,section,
            T(C.swCommands_InterferenceDetection,"Interference Detection","box","Check for overlapping components after mating."),
            T(C.swCommands_Component_Pattern_Linear,"Linear Component Pattern","grid","Repeat components at a fixed pitch."),
            T(C.swCommands_Component_Pattern_Circular,"Circular Component Pattern","radial","Repeat components around an axis."),
            T(C.swCommands_HoleAlignment,"Hole Alignment","hole","Check whether holes line up across components."),
            T(C.swCommands_ExplodedView,"Exploded View","extrude","Create an exploded arrangement to explain assembly order."),
            T(C.swCommands_HideShowComponents,"Hide/Show Components","plane","Temporarily change component visibility."),
            mass,iso,zoom,normal,sketch
        },
        new[]{
            T(C.swCommands_ModelView,"Model View","cube","Place a view from a part or assembly."),
            T(C.swCommands_ProjectedView,"Projected View","plane","Project another view from an existing one."),dim,
            T(C.swCommands_Note,"Note","pen","Place an annotation on the drawing."),
            T(C.swCommands_Balloon,"Balloon","circle","Attach an item label to a component."),
            T(C.swCommands_BillOfMaterials,"Bill of Materials","grid","Create a parts table from a view."),
            T(C.swCommands_AutoBalloon,"Auto Balloon","radial","Select a drawing view to place balloons together."),
            T(C.swCommands_InsertDrawingviewSection,"Section View","cut","Define a cutting line to create a section."),
            T(C.swCommands_DetailView,"Detail View","hole","Enlarge a small area in a separate view."),
            T(C.swCommands_CenterMark,"Center Mark","hole","Mark circular feature centers."),
            T(C.swCommands_HoleCallout,"Hole Callout","dim","Add a hole specification from model geometry."),
            T(C.swCommands_Standard3View,"Standard 3 View","box","Create three standard orthographic views."),zoom,measure
        }
    };
    public static int Index(int mode,string name){return Array.FindIndex(Sets[mode],t=>t.Name==name);}
}
