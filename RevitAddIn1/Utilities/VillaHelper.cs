using System;
using System.Collections.Generic;
using System.Linq;
using Autodesk.Revit.DB;

namespace RevitAddIn1.Utilities
{
    /// <summary>
    /// Helper class for villa-related operations
    /// </summary>
    public static class VillaHelper
    {
        /// <summary>
        /// Get the bounding box for an element with improved reliability
        /// </summary>
        public static BoundingBoxXYZ GetElementBoundingBox(Element element, View view)
        {
            // SPECIAL HANDLING FOR REVIT LINK INSTANCES
            if (element is RevitLinkInstance linkInstance)
            {
                return GetLinkInstanceBoundingBox(linkInstance, view);
            }

            // Try direct bounding box first
            BoundingBoxXYZ bbox = element.get_BoundingBox(view);

            if (bbox != null && IsValidBoundingBox(bbox))
                return bbox;

            // Try geometry bounding box
            Options geoOptions = new Options
            {
                View = view,
                ComputeReferences = true,
                IncludeNonVisibleObjects = false
            };

            GeometryElement geoElem = element.get_Geometry(geoOptions);
            if (geoElem != null)
            {
                bbox = geoElem.GetBoundingBox();
                if (bbox != null && IsValidBoundingBox(bbox))
                    return bbox;
            }

            // For groups or assemblies, try member elements
            if (element is Group group)
            {
                return GetGroupBoundingBox(group, view);
            }

            return null;
        }

        /// <summary>
        /// Get bounding box for a RevitLinkInstance - using instance geometry bounds
        /// </summary>
        public static BoundingBoxXYZ GetLinkInstanceBoundingBox(RevitLinkInstance linkInstance, View view)
        {
            try
            {
                // METHOD 1: Try to get the bounding box with the view parameter
                BoundingBoxXYZ bbox = linkInstance.get_BoundingBox(view);
                if (bbox != null && IsValidBoundingBox(bbox))
                {
                    System.Diagnostics.Debug.WriteLine($"     SUCCESS: Got bbox from get_BoundingBox(view)");
                    return bbox;
                }

                // METHOD 2: Try with null view parameter
                bbox = linkInstance.get_BoundingBox(null);
                if (bbox != null && IsValidBoundingBox(bbox))
                {
                    System.Diagnostics.Debug.WriteLine($"     SUCCESS: Got bbox from get_BoundingBox(null)");
                    return bbox;
                }

                // METHOD 3: Get geometry and compute bounds from that
                Options geoOptions = new Options
                {
                    ComputeReferences = false,
                    IncludeNonVisibleObjects = false,
                    DetailLevel = ViewDetailLevel.Coarse
                };

                GeometryElement geoElem = linkInstance.get_Geometry(geoOptions);
                if (geoElem != null)
                {
                    bbox = geoElem.GetBoundingBox();
                    if (bbox != null && IsValidBoundingBox(bbox))
                    {
                        System.Diagnostics.Debug.WriteLine($"     SUCCESS: Got bbox from geometry");
                        return bbox;
                    }
                }

                System.Diagnostics.Debug.WriteLine($"     WARNING: Could not get valid bounding box for link");
                return null;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"     ERROR getting link instance bounding box: {ex.Message}");
                return null;
            }
        }

        /// <summary>
        /// Get bounding box for a group by combining member bounds
        /// </summary>
        private static BoundingBoxXYZ GetGroupBoundingBox(Group group, View view)
        {
            var memberIds = group.GetMemberIds();
            if (memberIds.Count == 0)
                return null;

            Document doc = group.Document;
            XYZ min = null;
            XYZ max = null;

            foreach (ElementId id in memberIds)
            {
                Element member = doc.GetElement(id);
                BoundingBoxXYZ memberBox = member.get_BoundingBox(view);

                if (memberBox == null || !IsValidBoundingBox(memberBox))
                    continue;

                if (min == null)
                {
                    min = memberBox.Min;
                    max = memberBox.Max;
                }
                else
                {
                    min = new XYZ(
                        Math.Min(min.X, memberBox.Min.X),
                        Math.Min(min.Y, memberBox.Min.Y),
                        Math.Min(min.Z, memberBox.Min.Z));

                    max = new XYZ(
                        Math.Max(max.X, memberBox.Max.X),
                        Math.Max(max.Y, memberBox.Max.Y),
                        Math.Max(max.Z, memberBox.Max.Z));
                }
            }

            if (min != null && max != null)
            {
                BoundingBoxXYZ result = new BoundingBoxXYZ();
                result.Min = min;
                result.Max = max;
                return result;
            }

            return null;
        }

        /// <summary>
        /// Check if a bounding box is valid (has volume)
        /// </summary>
        private static bool IsValidBoundingBox(BoundingBoxXYZ bbox)
        {
            if (bbox == null || bbox.Min == null || bbox.Max == null)
                return false;

            double tolerance = 0.001; // About 0.3mm

            return (bbox.Max.X - bbox.Min.X) > tolerance &&
                   (bbox.Max.Y - bbox.Min.Y) > tolerance;
        }

        /// <summary>
        /// Create a crop loop from a bounding box with margin
        /// </summary>
        public static CurveLoop CreateCropLoop(BoundingBoxXYZ bbox, double margin)
        {
            XYZ min = new XYZ(bbox.Min.X - margin, bbox.Min.Y - margin, 0);
            XYZ max = new XYZ(bbox.Max.X + margin, bbox.Max.Y + margin, 0);

            CurveLoop cropLoop = new CurveLoop();

            // Create rectangle (counter-clockwise)
            cropLoop.Append(Line.CreateBound(
                new XYZ(min.X, min.Y, 0),
                new XYZ(max.X, min.Y, 0)));

            cropLoop.Append(Line.CreateBound(
                new XYZ(max.X, min.Y, 0),
                new XYZ(max.X, max.Y, 0)));

            cropLoop.Append(Line.CreateBound(
                new XYZ(max.X, max.Y, 0),
                new XYZ(min.X, max.Y, 0)));

            cropLoop.Append(Line.CreateBound(
                new XYZ(min.X, max.Y, 0),
                new XYZ(min.X, min.Y, 0)));

            return cropLoop;
        }

        /// <summary>
        /// Find all elements with a specific parameter value
        /// </summary>
        public static List<Element> FindElementsByParameter(Document doc, string paramName, string paramValue)
        {
            FilteredElementCollector collector = new FilteredElementCollector(doc)
                .WhereElementIsNotElementType();

            List<Element> results = new List<Element>();

            foreach (Element elem in collector)
            {
                Parameter param = elem.LookupParameter(paramName);
                if (param != null && param.HasValue && param.AsString() == paramValue)
                {
                    results.Add(elem);
                }
            }

            return results;
        }

        /// <summary>
        /// Check if a view already exists on a sheet
        /// </summary>
        public static bool IsViewOnSheet(Document doc, ElementId viewId, ElementId sheetId)
        {
            ViewSheet sheet = doc.GetElement(sheetId) as ViewSheet;
            if (sheet == null)
                return false;

            var viewsOnSheet = sheet.GetAllPlacedViews();
            return viewsOnSheet.Contains(viewId);
        }

        /// <summary>
        /// Remove existing view from sheet if present
        /// </summary>
        public static void RemoveViewFromSheet(Document doc, ElementId viewId, ElementId sheetId)
        {
            ViewSheet sheet = doc.GetElement(sheetId) as ViewSheet;
            if (sheet == null)
                return;

            var viewsOnSheet = sheet.GetAllPlacedViews();
            if (!viewsOnSheet.Contains(viewId))
                return;

            // Find and delete the viewport
            FilteredElementCollector collector = new FilteredElementCollector(doc)
                .OfClass(typeof(Viewport))
                .WhereElementIsNotElementType();

            foreach (Viewport viewport in collector)
            {
                if (viewport.SheetId == sheetId && viewport.ViewId == viewId)
                {
                    doc.Delete(viewport.Id);
                    break;
                }
            }
        }

        /// <summary>
        /// Generate a unique view name
        /// </summary>
        public static string GenerateUniqueViewName(Document doc, string baseName)
        {
            string proposedName = baseName;
            int counter = 1;

            while (ViewNameExists(doc, proposedName))
            {
                proposedName = $"{baseName} ({counter})";
                counter++;
            }

            return proposedName;
        }

        /// <summary>
        /// Check if a view name already exists
        /// </summary>
        private static bool ViewNameExists(Document doc, string viewName)
        {
            FilteredElementCollector collector = new FilteredElementCollector(doc)
                .OfClass(typeof(View))
                .WhereElementIsNotElementType();

            foreach (View view in collector)
            {
                if (view.Name.Equals(viewName, StringComparison.OrdinalIgnoreCase))
                    return true;
            }

            return false;
        }

        /// <summary>
        /// Get optimal viewport placement point on sheet
        /// </summary>
        public static XYZ GetOptimalViewportLocation(ViewSheet sheet, View view)
        {
            // Get sheet outline
            BoundingBoxUV sheetBox = sheet.Outline;

            // Calculate center
            XYZ center = new XYZ(
                (sheetBox.Min.U + sheetBox.Max.U) / 2,
                (sheetBox.Min.V + sheetBox.Max.V) / 2,
                0);

            // TODO: Could be enhanced to check for existing viewports and find open space

            return center;
        }

        /// <summary>
        /// Validate that a parameter exists and is accessible
        /// </summary>
        public static bool ValidateParameter(Document doc, string paramName, out string errorMessage)
        {
            errorMessage = string.Empty;

            if (string.IsNullOrWhiteSpace(paramName))
            {
                errorMessage = "Parameter name cannot be empty";
                return false;
            }

            // Try to find at least one element with this parameter
            FilteredElementCollector collector = new FilteredElementCollector(doc)
                .WhereElementIsNotElementType();

            int checkedCount = 0;
            foreach (Element elem in collector)
            {
                Parameter param = elem.LookupParameter(paramName);
                if (param != null)
                {
                    return true; // Parameter exists
                }

                checkedCount++;
                if (checkedCount > 1000) // Check first 1000 elements
                    break;
            }

            errorMessage = $"Parameter '{paramName}' not found on any elements in the project";
            return false;
        }
    }
}