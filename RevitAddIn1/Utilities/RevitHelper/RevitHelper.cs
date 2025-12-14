using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Architecture;
using Autodesk.Revit.UI;
using Autodesk.Revit.UI.Selection;
using Nice3point.Revit.Extensions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TemPlugins.Utilities.RevitHelper
{
    public static class RevitHelper
    {
        private static UIDocument _uidoc;
        private static Document _doc;

        public static void Initialize(UIDocument uidoc)
        {
            _uidoc = uidoc;
            _doc = uidoc.Document;
        }

        #region Selection Helpers
        // These methods help you select elements in the Revit UI
        // Useful for picking single or multiple elements with filters
        public static Element PickElement(string prompt = "Select an element")
        {
            Reference reference = _uidoc.Selection.PickObject(ObjectType.Element, prompt);
            return _doc.GetElement(reference);
        }

        public static IList<Element> PickElements(string prompt = "Select multiple elements")
        {
            IList<Reference> references = _uidoc.Selection.PickObjects(ObjectType.Element, prompt);
            return references.Select(r => _doc.GetElement(r)).ToList();
        }
        #endregion

        #region Filtered Element Collector
        // These methods simplify creating element collectors
        // Useful to quickly get walls, floors, levels, etc.
        public static IList<Wall> GetAllWalls()
        {
            return new FilteredElementCollector(_doc)
                .OfClass(typeof(Wall))
                .Cast<Wall>()
                .ToList();
        }

        public static IList<Level> GetAllLevels()
        {
            return new FilteredElementCollector(_doc)
                .OfClass(typeof(Level))
                .Cast<Level>()
                .ToList();
        }

        public static IList<FamilyInstance> GetAllFamilyInstances(BuiltInCategory category)
        {
            return new FilteredElementCollector(_doc)
                .OfCategory(category)
                .OfClass(typeof(FamilyInstance))
                .Cast<FamilyInstance>()
                .ToList();
        }
        #endregion

        #region Geometry Helpers
        // These methods help extract and analyze geometry
        // Useful for getting solids, curves, and bounding boxes
        public static BoundingBoxXYZ GetElementBoundingBox(Element element)
        {
            return element.get_BoundingBox(null);
        }
   
        public static IList<Solid> GetElementSolids(Element element)
        {
            List<Solid> solids = new List<Solid>();
            Options opt = new Options() { ComputeReferences = true, DetailLevel = ViewDetailLevel.Fine };
            GeometryElement geo = element.get_Geometry(opt);

            foreach (GeometryObject obj in geo)
            {
                if (obj is Solid solid && solid.Volume > 0)
                    solids.Add(solid);
                else if (obj is GeometryInstance gi)
                {
                    foreach (GeometryObject instObj in gi.GetInstanceGeometry())
                    {
                        if (instObj is Solid instSolid && instSolid.Volume > 0)
                            solids.Add(instSolid);
                    }
                }
            }
            return solids;
       
        }

        public static List<Solid> GetSolids(Element element)
        {
            List<Solid> solids = new List<Solid>();
            Options options = new Options();
            GeometryElement geoElement = element.get_Geometry(options);

            foreach (GeometryObject obj in geoElement)
            {
                if (obj is Solid solid && solid.Volume > 0)
                    solids.Add(solid);

                if (obj is GeometryInstance instance)
                {
                    foreach (GeometryObject instObj in instance.GetInstanceGeometry())
                    {
                        if (instObj is Solid instSolid && instSolid.Volume > 0)
                            solids.Add(instSolid);
                    }
                }
            }
            return solids;
        }

    
        #endregion

        #region Element Creation Helpers
        // These methods simplify creating new elements
        // Example: walls, floors, lines, and reference planes
        public static Wall CreateWall(Line line, Level level, WallType wallType, double height)
        {
            return Wall.Create(_doc, line, wallType.Id, level.Id, height, 0, false, false);
        }
        //overloading
        public static Wall CreateWall(Document doc, XYZ start, XYZ end, Level level, WallType wallType)
        {
            Line line = Line.CreateBound(start, end);
            return Wall.Create(doc, line, wallType.Id, level.Id, 10, 0, false, false);
        }

        public static Level CreateLevel(Document doc, double elevation, string name)
        {
            Level level = Level.Create(doc, elevation);
            level.Name = name;
            return level;
        }

        public static Grid CreateGrid(Document doc, Line line, string name)
        {
            Grid grid = Grid.Create(doc, line);
            grid.Name = name;
            return grid;
        }
        public static ModelCurve CreateModelLine(XYZ p1, XYZ p2, SketchPlane plane)
        {
            Line line = Line.CreateBound(p1, p2);
            return _doc.Create.NewModelCurve(line, plane);
        }

        public static SketchPlane CreateSketchPlane(XYZ origin, XYZ normal)
        {
            Plane plane = Plane.CreateByNormalAndOrigin(normal, origin);
            return SketchPlane.Create(_doc, plane);
        }
        #endregion

        #region Parameter Helpers
        // These methods make parameter handling easier
        // Useful for getting and setting values safely
        public static string GetStringParameter(Element element, string paramName)
        {
            Parameter param = element.LookupParameter(paramName);
            return param != null ? param.AsString() : string.Empty;
        }

        public static double GetDoubleParameter(Element element, string paramName)
        {
            Parameter param = element.LookupParameter(paramName);
            return param != null ? param.AsDouble() : 0.0;
        }


        public static string? GetParameterValue(Element element, string paramName)
        {
            Parameter param = element.LookupParameter(paramName);
            return param != null ? param.AsValueString() ?? param.AsString() : null;
        }


        public static void SetParameter(Element element, string paramName, string value)
        {
            Parameter param = element.LookupParameter(paramName);
            if (param != null && !param.IsReadOnly)
                param.Set(value);
        }

        public static void SetParameter(Element element, string paramName, double value)
        {
            Parameter param = element.LookupParameter(paramName);
            if (param != null && !param.IsReadOnly)
                param.Set(value);
        }
        public static void SetParameterValue(Element element, string paramName, string value)
        {
            Parameter param = element.LookupParameter(paramName);
            if (param != null && !param.IsReadOnly)
            {
                param.Set(value);
            }
        }
     

        #endregion

        #region View Helpers
        // These methods help with creating and modifying views
        // Useful for getting active view or creating section boxes
        public static View GetActiveView() => _doc.ActiveView;

        public static void SetSectionBox(View3D view, BoundingBoxXYZ box)
        {
            if (!view.IsSectionBoxActive)
                view.IsSectionBoxActive = true;

            view.SetSectionBox(box);
        }
        #endregion

        #region ElementInfo Helpers
        // These are general utility methods for Revit API
        // Helpful for checking nulls, element info, and categories
       

        public static string GetElementInfo(Element element)
        {
            return $"Id: {element.Id}, Name: {element.Name}, Category: {element.Category?.Name}";
        }
        #endregion
     
        #region Families
        // ================================
        // This region helps manage families
        // Includes loading, placing, and retrieving family symbols
        // ================================
        public static FamilySymbol LoadFamilySymbol(Document doc, string familyPath, string symbolName)
        {
            Family family;
            if (!doc.LoadFamily(familyPath, out family))
                return null;

            foreach (ElementId id in family.GetFamilySymbolIds())
            {
                FamilySymbol symbol = doc.GetElement(id) as FamilySymbol;
                if (symbol.Name == symbolName)
                    return symbol;
            }
            return null;
        }

        public static FamilyInstance PlaceFamilyInstance(Document doc, FamilySymbol symbol, XYZ point, Level level)
        {
            if (!symbol.IsActive)
                symbol.Activate();

            return doc.Create.NewFamilyInstance(point, symbol, level, Autodesk.Revit.DB.Structure.StructuralType.NonStructural);
        }
        #endregion
  
        #region ViewsAndSheets

        // ================================
        // This region manages views and sheets
        // Includes creating 3D views, sections, and sheets
        // ================================
        public static View3D Create3DView(Document doc, string name)
        {
            ViewFamilyType viewFamilyType = new FilteredElementCollector(doc)
                .OfClass(typeof(ViewFamilyType))
                .Cast<ViewFamilyType>()
                .FirstOrDefault(vft => vft.ViewFamily == ViewFamily.ThreeDimensional);

            if (viewFamilyType == null) return null;

            View3D view3D = View3D.CreateIsometric(doc, viewFamilyType.Id);
            view3D.Name = name;
            return view3D;
        }

        public static ViewSection CreateSection(Document doc, BoundingBoxXYZ sectionBox, string name)
        {
            ViewFamilyType vft = new FilteredElementCollector(doc)
                .OfClass(typeof(ViewFamilyType))
                .Cast<ViewFamilyType>()
                .FirstOrDefault(x => x.ViewFamily == ViewFamily.Section);

            if (vft == null) return null;

            ViewSection section = ViewSection.CreateSection(doc, vft.Id, sectionBox);
            section.Name = name;
            return section;
        }

        public static ViewSheet CreateSheet(Document doc, string title, ElementId titleBlockId)
        {
            ViewSheet sheet = ViewSheet.Create(doc, titleBlockId);
            sheet.Name = title;
            return sheet;
        }
        #endregion

        #region Annotations
        // ================================
        // This region covers dimensions and annotations
        // Useful for creating text notes and dimensioning elements
        // ================================
        public static TextNote CreateText(Document doc, View view, XYZ position, string text, TextNoteType textType)
        {
            return TextNote.Create(doc, view.Id, position, text, textType.Id);
        }

        public static Dimension CreateDimension(Document doc, View view, Line line, ReferenceArray references, DimensionType dimType)
        {
            return doc.Create.NewDimension(view, line, references, dimType);
        }
        #endregion

        #region Materials 
        // ------------------- Materials -------------------
        public static List<Material> GetAllMaterials(Document doc)
            {
                return new FilteredElementCollector(doc)
                    .OfClass(typeof(Material))
                    .Cast<Material>()
                    .ToList();
            }

            public static Material CreateMaterial(Document doc, string name)
            {
                using (Transaction t = new Transaction(doc, "Create Material"))
                {
                    t.Start();
                    ElementId matId = Material.Create(doc, name);
                    Material mat = doc.GetElement(matId) as Material;
                    t.Commit();
                    return mat;
                }
            }

        #endregion

        #region Rooms

        // ------------------- Rooms -------------------
        public static List<SpatialElement> GetAllRooms(Document doc)
            {
                return new FilteredElementCollector(doc)
                    .OfClass(typeof(SpatialElement))
                    .WhereElementIsNotElementType()
                    .Cast<SpatialElement>()
                    .Where(r => r is Room)
                    .ToList();
            }

            public static Room CreateRoom(Document doc, Level level, UV location)
            {
                using (Transaction t = new Transaction(doc, "Create Room"))
                {
                    t.Start();
                    Room room = doc.Create.NewRoom(level, location);
                    t.Commit();
                    return room;
                }
            }
        #endregion

        #region Schedules
        // ------------------- Schedules -------------------
        public static List<ViewSchedule> GetAllSchedules(Document doc)
            {
                return new FilteredElementCollector(doc)
                    .OfClass(typeof(ViewSchedule))
                    .Cast<ViewSchedule>()
                    .ToList();
            }

            public static ViewSchedule CreateSchedule(Document doc, BuiltInCategory category, string name)
            {
                using (Transaction t = new Transaction(doc, "Create Schedule"))
                {
                    t.Start();
                    ViewSchedule schedule = ViewSchedule.CreateSchedule(doc, new ElementId(category));
                    schedule.Name = name;
                    t.Commit();
                    return schedule;
                }
            }
        #endregion

        #region Export

        // ------------------- Export -------------------
        public static void ExportToDWG(Document doc, string folderPath)
            {
                DWGExportOptions options = new DWGExportOptions();
                options.MergedViews = true;

                ICollection<ElementId> views = new FilteredElementCollector(doc)
                    .OfClass(typeof(View))
                    .Cast<View>()
                    .Where(v => !v.IsTemplate)
                    .Select(v => v.Id)
                    .ToList();

                using (Transaction t = new Transaction(doc, "Export DWG"))
                {
                    t.Start();
                    doc.Export(folderPath, "Exported", views, options);
                    t.Commit();
                }
            }

            public static void ExportToIFC(Document doc, string filePath)
            {
                IFCExportOptions options = new IFCExportOptions();
                doc.Export(System.IO.Path.GetDirectoryName(filePath), System.IO.Path.GetFileName(filePath), options);
            }
        #endregion
    }
}


