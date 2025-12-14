using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using RevitAddIn1.Utilities;

namespace RevitAddIn1.ViewModels
{
    public class MainWindowViewModel : ObservableObject
    {
        private readonly UIDocument _uidoc;
        private readonly Document _doc;
        private Window _currentWindow;

        private ObservableCollection<VillaSheetMatch> _villaMatches;
        private string _statusMessage;
        private bool _isProcessing;
        private int _totalVillas;
        private int _processedVillas;
        private string _villaParameterName;
        private ViewPlan _selectedSourceView;
        private int _selectedScale = 100;
        private double _cropMargin = 0.0002;

        public ObservableCollection<VillaSheetMatch> VillaMatches
        {
            get => _villaMatches;
            set => SetProperty(ref _villaMatches, value);
        }

        public string StatusMessage
        {
            get => _statusMessage;
            set => SetProperty(ref _statusMessage, value);
        }

        public bool IsProcessing
        {
            get => _isProcessing;
            set
            {
                if (SetProperty(ref _isProcessing, value))
                {
                    CommandManager.InvalidateRequerySuggested();
                }
            }
        }

        public int TotalVillas
        {
            get => _totalVillas;
            set => SetProperty(ref _totalVillas, value);
        }

        public int ProcessedVillas
        {
            get => _processedVillas;
            set => SetProperty(ref _processedVillas, value);
        }

        public string VillaParameterName
        {
            get => _villaParameterName;
            set
            {
                if (SetProperty(ref _villaParameterName, value))
                {
                    CommandManager.InvalidateRequerySuggested();
                }
            }
        }

        public ViewPlan SelectedSourceView
        {
            get => _selectedSourceView;
            set
            {
                if (SetProperty(ref _selectedSourceView, value))
                {
                    CommandManager.InvalidateRequerySuggested();
                }
            }
        }

        public int SelectedScale
        {
            get => _selectedScale;
            set => SetProperty(ref _selectedScale, value);
        }

        public List<int> AvailableScales { get; } = new List<int>
        {
            50, 75, 100, 125, 150, 200, 250, 300, 400, 500
        };

        public double CropMargin
        {
            get => _cropMargin;
            set => SetProperty(ref _cropMargin, value);
        }

        public bool HasNoVillas => VillaMatches == null || VillaMatches.Count == 0;

        public ObservableCollection<ViewPlan> AvailableViews { get; set; }

        public ICommand ScanVillasCommand { get; }
        public ICommand ProcessAllCommand { get; }
        public ICommand ProcessSelectedCommand { get; }
        public ICommand RefreshCommand { get; }

        public MainWindowViewModel()
        {
            // This constructor is for design-time support
            VillaMatches = new ObservableCollection<VillaSheetMatch>();
            AvailableViews = new ObservableCollection<ViewPlan>();
            VillaParameterName = "Shared Site"; // Auto-search for Shared Site parameter
            StatusMessage = "Initializing...";
        }

        public MainWindowViewModel(UIDocument uidoc)
        {
            _uidoc = uidoc;
            _doc = uidoc.Document;

            VillaMatches = new ObservableCollection<VillaSheetMatch>();
            AvailableViews = new ObservableCollection<ViewPlan>();

            // Default parameter name - automatically searches for "Shared Site" parameter
            VillaParameterName = "Shared Site";

            ScanVillasCommand = new RelayCommand(ExecuteScanVillas, CanExecuteScan);
            ProcessAllCommand = new RelayCommand(ExecuteProcessAll, CanExecuteProcess);
            ProcessSelectedCommand = new RelayCommand(ExecuteProcessSelected, CanExecuteProcessSelected);
            RefreshCommand = new RelayCommand(ExecuteRefresh);

            LoadAvailableViews();
            StatusMessage = "Ready. Select a source view and click 'Scan Villas' to begin.";
        }

        public void SetWindow(Window window)
        {
            _currentWindow = window;
        }

        private void LoadAvailableViews()
        {
            AvailableViews.Clear();

            if (_doc == null) return;

            FilteredElementCollector collector = new FilteredElementCollector(_doc)
                .OfClass(typeof(ViewPlan))
                .WhereElementIsNotElementType();

            foreach (ViewPlan view in collector)
            {
                if (!view.IsTemplate && view.ViewType == ViewType.FloorPlan)
                {
                    AvailableViews.Add(view);
                }
            }

            if (AvailableViews.Count > 0)
            {
                SelectedSourceView = AvailableViews[0];
            }
        }

        private bool CanExecuteScan()
        {
            bool canExecute = !IsProcessing && SelectedSourceView != null && !string.IsNullOrWhiteSpace(VillaParameterName);
            System.Diagnostics.Debug.WriteLine($"CanExecuteScan: {canExecute} (IsProcessing={IsProcessing}, SelectedSourceView={SelectedSourceView?.Name ?? "NULL"}, VillaParameterName={VillaParameterName ?? "NULL"})");
            return canExecute;
        }

        private bool CanExecuteProcess()
        {
            return !IsProcessing && VillaMatches.Count > 0;
        }

        private bool CanExecuteProcessSelected()
        {
            return !IsProcessing && VillaMatches.Any(v => v.IsSelected);
        }

        private void ExecuteRefresh()
        {
            LoadAvailableViews();
            VillaMatches.Clear();
            OnPropertyChanged(nameof(HasNoVillas));
            StatusMessage = "Refreshed. Ready to scan.";
        }

        private void ExecuteScanVillas()
        {
            try
            {
                System.Diagnostics.Debug.WriteLine("=== ExecuteScanVillas STARTED ===");
                IsProcessing = true;
                StatusMessage = "Scanning for villas and matching sheets...";
                VillaMatches.Clear();

                System.Diagnostics.Debug.WriteLine($"Parameter Name: {VillaParameterName}");
                System.Diagnostics.Debug.WriteLine($"Selected View: {SelectedSourceView?.Name ?? "NULL"}");

                // Get all villa elements with the parameter
                Dictionary<string, Element> villas = GetVillaElements();

                System.Diagnostics.Debug.WriteLine($"Found {villas.Count} villas");

                if (villas.Count == 0)
                {
                    StatusMessage = $"No villas found with parameter '{VillaParameterName}'";
                    OnPropertyChanged(nameof(HasNoVillas));
                    return;
                }

                // Get all sheets
                Dictionary<string, ViewSheet> sheets = GetAllSheets();

                System.Diagnostics.Debug.WriteLine($"Found {sheets.Count} sheets");

                // Match villas to sheets
                foreach (var villaKvp in villas)
                {
                    string villaName = villaKvp.Key;
                    Element villaElement = villaKvp.Value;

                    // Find matching sheet
                    ViewSheet matchedSheet = FindMatchingSheet(villaName, sheets);

                    var match = new VillaSheetMatch
                    {
                        VillaName = villaName,
                        VillaElement = villaElement,
                        MatchedSheet = matchedSheet,
                        Status = matchedSheet != null ? "Sheet Found" : "No Matching Sheet"
                    };

                    VillaMatches.Add(match);
                }

                TotalVillas = VillaMatches.Count;
                OnPropertyChanged(nameof(HasNoVillas));
                StatusMessage = $"Found {TotalVillas} villas. {VillaMatches.Count(v => v.MatchedSheet != null)} matched with sheets.";
                System.Diagnostics.Debug.WriteLine("=== ExecuteScanVillas COMPLETED ===");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"ERROR in ExecuteScanVillas: {ex.Message}");
                System.Diagnostics.Debug.WriteLine($"Stack Trace: {ex.StackTrace}");
                StatusMessage = $"Error scanning: {ex.Message}";
                MessageBox.Show($"Error scanning villas:\n\n{ex.Message}\n\nStack Trace:\n{ex.StackTrace}",
                    "Villa Sheet Manager Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                IsProcessing = false;
                System.Diagnostics.Debug.WriteLine("=== ExecuteScanVillas FINISHED (finally) ===");
            }
        }

        private Dictionary<string, Element> GetVillaElements()
        {
            Dictionary<string, Element> villas = new Dictionary<string, Element>();

            System.Diagnostics.Debug.WriteLine("=== Scanning for villas ===");
            System.Diagnostics.Debug.WriteLine($"Looking for parameter: '{VillaParameterName}' (case-insensitive)");

            // CRITICAL: Villas exist in TWO forms:
            // 1. RevitLinkInstance elements (linked villas) with "Shared Site" parameter
            // 2. Copied local elements (Model Groups, Generic Models, etc.) also with "Shared Site" parameter

            int villaCount = 0;

            // ========== PART 1: Scan RevitLinkInstance elements ==========
            System.Diagnostics.Debug.WriteLine("=== Scanning RevitLinkInstance elements ===");

            FilteredElementCollector linkCollector = new FilteredElementCollector(_doc)
                .OfClass(typeof(RevitLinkInstance));

            int totalLinks = linkCollector.Count();
            System.Diagnostics.Debug.WriteLine($"Found {totalLinks} RevitLinkInstance elements");

            foreach (RevitLinkInstance linkInstance in linkCollector)
            {
                try
                {
                    string linkName = linkInstance.Name ?? "Unknown Link";
                    System.Diagnostics.Debug.WriteLine($"  Link Instance: '{linkName}' (ID: {linkInstance.Id})");

                    // EXTRACT VILLA ID FROM LINK NAME STRING
                    // Pattern: "filename : number : location THC-V5-XXX"
                    // We want to extract "THC-V5-XXX"

                    string villaId = null;

                    // Look for "location " in the name
                    int locationIndex = linkName.IndexOf("location ", StringComparison.OrdinalIgnoreCase);
                    if (locationIndex >= 0)
                    {
                        // Extract everything after "location "
                        villaId = linkName.Substring(locationIndex + "location ".Length).Trim();

                        // Remove any trailing parts (in case there's more after)
                        // Villa IDs typically look like: THC-V5-010, THC-V5-018, etc.
                        if (!string.IsNullOrEmpty(villaId))
                        {
                            villaCount++;
                            System.Diagnostics.Debug.WriteLine($"  ✓ Villa #{villaCount} (LINK): '{villaId}' from '{linkName}' (ID: {linkInstance.Id})");

                            if (!villas.ContainsKey(villaId))
                            {
                                villas[villaId] = linkInstance;
                            }
                            else
                            {
                                System.Diagnostics.Debug.WriteLine($"    WARNING: Duplicate villa ID '{villaId}' - skipping");
                            }
                        }
                    }
                    else
                    {
                        System.Diagnostics.Debug.WriteLine($"    No 'location' found in link name");
                    }
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"  Error processing link instance: {ex.Message}");
                }
            }

            // ========== PART 2: Scan local copied elements ==========
            System.Diagnostics.Debug.WriteLine("=== Scanning local copied elements ===");

            // Scan ALL categories for copied villas with "Shared Site" parameter
            List<BuiltInCategory> categoriesToSearch = new List<BuiltInCategory>
            {
                BuiltInCategory.OST_IOSModelGroups,      // Model Groups (most likely for copied villas)
                BuiltInCategory.OST_GenericModel,        // Generic Models
                BuiltInCategory.OST_Mass,                // Mass
                BuiltInCategory.OST_Walls,               // Walls
                BuiltInCategory.OST_Floors,              // Floors
                BuiltInCategory.OST_Roofs,               // Roofs
                BuiltInCategory.OST_Casework,            // Casework
                BuiltInCategory.OST_Furniture,           // Furniture
                BuiltInCategory.OST_FurnitureSystems,    // Furniture Systems
                BuiltInCategory.OST_SpecialityEquipment, // Specialty Equipment
                BuiltInCategory.OST_Columns,             // Columns
                BuiltInCategory.OST_StructuralFraming    // Structural Framing
            };

            foreach (BuiltInCategory category in categoriesToSearch)
            {
                try
                {
                    FilteredElementCollector collector = new FilteredElementCollector(_doc)
                        .OfCategory(category)
                        .WhereElementIsNotElementType();

                    int categoryCount = collector.Count();
                    if (categoryCount > 0)
                    {
                        System.Diagnostics.Debug.WriteLine($"  Category: {category} - {categoryCount} elements");

                        foreach (Element elem in collector)
                        {
                            // Check if this element has the villa parameter
                            string villaId = GetVillaNameFromElement(elem);

                            if (!string.IsNullOrWhiteSpace(villaId) && !villas.ContainsKey(villaId))
                            {
                                villaCount++;
                                System.Diagnostics.Debug.WriteLine($"  ✓ Villa #{villaCount} (LOCAL): '{villaId}' from {category} (ID: {elem.Id})");
                                villas[villaId] = elem;
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"  Error scanning category {category}: {ex.Message}");
                }
            }

            System.Diagnostics.Debug.WriteLine($"=== Total villas found: {villas.Count} ===");

            return villas;
        }

        private void ShowElementParameters(Element elem, int maxCount)
        {
            int paramCount = 0;
            System.Diagnostics.Debug.WriteLine($"      Element ID: {elem.Id}");

            foreach (Parameter p in elem.Parameters)
            {
                if (p.Definition != null && p.HasValue)
                {
                    string paramValue = "";
                    string storageType = p.StorageType.ToString();

                    try
                    {
                        switch (p.StorageType)
                        {
                            case StorageType.String:
                                paramValue = p.AsString();
                                if (string.IsNullOrWhiteSpace(paramValue)) continue;
                                break;
                            case StorageType.Integer:
                                paramValue = p.AsInteger().ToString();
                                break;
                            case StorageType.Double:
                                paramValue = p.AsDouble().ToString("F2");
                                break;
                            case StorageType.ElementId:
                                ElementId elemId = p.AsElementId();
                                if (elemId != null && elemId != ElementId.InvalidElementId)
                                {
                                    Element refElem = elem.Document.GetElement(elemId);
                                    paramValue = refElem != null ? refElem.Name : elemId.ToString();
                                }
                                break;
                        }

                        if (!string.IsNullOrWhiteSpace(paramValue) && paramValue.Length < 200)
                        {
                            System.Diagnostics.Debug.WriteLine($"      - '{p.Definition.Name}' [{storageType}] = '{paramValue}'");
                            paramCount++;
                            if (paramCount >= maxCount) break;
                        }
                    }
                    catch
                    {
                        // Skip parameters that throw errors
                    }
                }
            }

            if (paramCount == 0)
            {
                System.Diagnostics.Debug.WriteLine($"      (No parameters with values found)");
            }
        }

        private string GetVillaNameFromElement(Element elem)
        {
            // First try instance parameter (case-insensitive)
            foreach (Parameter param in elem.Parameters)
            {
                if (param.Definition != null &&
                    param.Definition.Name.Equals(VillaParameterName, StringComparison.OrdinalIgnoreCase) &&
                    param.HasValue &&
                    param.StorageType == StorageType.String)
                {
                    string value = param.AsString();
                    if (!string.IsNullOrWhiteSpace(value))
                    {
                        System.Diagnostics.Debug.WriteLine($"      Found parameter '{param.Definition.Name}' = '{value}' (Instance)");
                        return value;
                    }
                }
            }

            // If not found, try type parameter (case-insensitive)
            ElementId typeId = elem.GetTypeId();
            if (typeId != ElementId.InvalidElementId)
            {
                Element typeElem = elem.Document.GetElement(typeId);
                if (typeElem != null)
                {
                    foreach (Parameter param in typeElem.Parameters)
                    {
                        if (param.Definition != null &&
                            param.Definition.Name.Equals(VillaParameterName, StringComparison.OrdinalIgnoreCase) &&
                            param.HasValue &&
                            param.StorageType == StorageType.String)
                        {
                            string value = param.AsString();
                            if (!string.IsNullOrWhiteSpace(value))
                            {
                                System.Diagnostics.Debug.WriteLine($"      Found parameter '{param.Definition.Name}' = '{value}' (Type)");
                                return value;
                            }
                        }
                    }
                }
            }

            return null;
        }

        private Dictionary<string, ViewSheet> GetAllSheets()
        {
            Dictionary<string, ViewSheet> sheets = new Dictionary<string, ViewSheet>();

            FilteredElementCollector collector = new FilteredElementCollector(_doc)
                .OfClass(typeof(ViewSheet));

            foreach (ViewSheet sheet in collector)
            {
                if (!sheet.IsPlaceholder)
                {
                    sheets[sheet.SheetNumber + " - " + sheet.Name] = sheet;
                }
            }

            return sheets;
        }

        private ViewSheet FindMatchingSheet(string villaName, Dictionary<string, ViewSheet> sheets)
        {
            // Look for sheet name containing the villa name
            // Pattern: "1 - plot thc-v4-87 - setting out"
            foreach (var sheetKvp in sheets)
            {
                string sheetFullName = sheetKvp.Key.ToLower();
                if (sheetFullName.Contains(villaName.ToLower()))
                {
                    return sheetKvp.Value;
                }
            }

            return null;
        }

        private void ExecuteProcessAll()
        {
            ProcessVillas(VillaMatches.Where(v => v.MatchedSheet != null).ToList());
        }

        private void ExecuteProcessSelected()
        {
            ProcessVillas(VillaMatches.Where(v => v.IsSelected && v.MatchedSheet != null).ToList());
        }

        private void ProcessVillas(List<VillaSheetMatch> villasToProcess)
        {
            if (villasToProcess.Count == 0)
            {
                StatusMessage = "No villas to process";
                return;
            }

            try
            {
                IsProcessing = true;
                ProcessedVillas = 0;

                using (Transaction trans = new Transaction(_doc, "Place Cropped Villa Views on Sheets"))
                {
                    trans.Start();

                    foreach (var villaMatch in villasToProcess)
                    {
                        try
                        {
                            ProcessSingleVilla(villaMatch);
                            villaMatch.Status = "Processed Successfully";
                            ProcessedVillas++;
                            StatusMessage = $"Processing: {ProcessedVillas}/{villasToProcess.Count}";
                        }
                        catch (Exception ex)
                        {
                            villaMatch.Status = $"Error: {ex.Message}";
                        }
                    }

                    trans.Commit();
                }

                StatusMessage = $"Completed! Processed {ProcessedVillas} out of {villasToProcess.Count} villas.";
            }
            catch (Exception ex)
            {
                StatusMessage = $"Error processing villas: {ex.Message}";
            }
            finally
            {
                IsProcessing = false;
            }
        }

        private void ProcessSingleVilla(VillaSheetMatch villaMatch)
        {
            System.Diagnostics.Debug.WriteLine($"\n=== Processing Villa: {villaMatch.VillaName} ===");

            // 1. Duplicate the source view
            System.Diagnostics.Debug.WriteLine($"  1. Duplicating source view: {SelectedSourceView.Name}");
            ElementId duplicateViewId = SelectedSourceView.Duplicate(ViewDuplicateOption.Duplicate);
            ViewPlan duplicatedView = _doc.GetElement(duplicateViewId) as ViewPlan;

            if (duplicatedView == null)
                throw new Exception("Failed to duplicate view");

            System.Diagnostics.Debug.WriteLine($"     Created view with ID: {duplicatedView.Id}");

            // 2. Rename the view
            string proposedName = $"{villaMatch.VillaName} - Villa Plan";
            string finalName = VillaHelper.GenerateUniqueViewName(_doc, proposedName);
            duplicatedView.Name = finalName;
            System.Diagnostics.Debug.WriteLine($"  2. View renamed to: {finalName}");

            // 3. Get villa bounding box
            System.Diagnostics.Debug.WriteLine($"  3. Getting villa bounding box...");
            BoundingBoxXYZ villaBBox = GetLinkInstanceBoundingBox(villaMatch.VillaElement as RevitLinkInstance, duplicatedView);

            if (villaBBox == null)
            {
                throw new Exception("Could not get villa bounding box");
            }

            System.Diagnostics.Debug.WriteLine($"     BBox retrieved: Min({villaBBox.Min.X:F2}, {villaBBox.Min.Y:F2}), Max({villaBBox.Max.X:F2}, {villaBBox.Max.Y:F2})");

            // 4. Hide other link instances (other villas)
            System.Diagnostics.Debug.WriteLine($"  4. Hiding other villas...");
            HideOtherLinkInstances(duplicatedView, villaMatch.VillaElement as RevitLinkInstance);

            // 5. Hide master plan elements
            System.Diagnostics.Debug.WriteLine($"  5. Hiding master plan elements...");
            HideMasterPlanElements(duplicatedView, villaBBox, CropMargin);

            // 6. Crop the view to villa bounds
            System.Diagnostics.Debug.WriteLine($"  6. Cropping view to villa bounds with margin: {CropMargin}");
            CropViewToVilla(duplicatedView, villaBBox, CropMargin);

            // 7. Adjust view scale
            System.Diagnostics.Debug.WriteLine($"  7. Adjusting view scale...");
            AdjustViewScale(duplicatedView, villaBBox, CropMargin);

            // 8. Place the view on the sheet
            System.Diagnostics.Debug.WriteLine($"  8. Placing view on sheet: {villaMatch.MatchedSheet.SheetNumber}");
            PlaceViewOnSheet(duplicatedView, villaMatch.MatchedSheet, villaBBox, CropMargin);

            System.Diagnostics.Debug.WriteLine($"✓ Villa processing complete\n");
        }

        private BoundingBoxXYZ GetLinkInstanceBoundingBox(RevitLinkInstance linkInstance, View view)
        {
            if (linkInstance == null) return null;

            try
            {
                // Method 1: Try get_BoundingBox with view
                BoundingBoxXYZ bbox = linkInstance.get_BoundingBox(view);
                if (bbox != null)
                {
                    System.Diagnostics.Debug.WriteLine($"     SUCCESS: Got bbox from get_BoundingBox(view)");
                    return bbox;
                }

                // Method 2: Try get_BoundingBox with null
                bbox = linkInstance.get_BoundingBox(null);
                if (bbox != null)
                {
                    System.Diagnostics.Debug.WriteLine($"     SUCCESS: Got bbox from get_BoundingBox(null)");
                    return bbox;
                }

                // Method 3: Get from geometry
                System.Diagnostics.Debug.WriteLine($"     Trying geometry method...");
                Options options = new Options();
                options.ComputeReferences = true;
                options.DetailLevel = ViewDetailLevel.Fine;
                options.IncludeNonVisibleObjects = true;

                GeometryElement geomElement = linkInstance.get_Geometry(options);
                if (geomElement != null)
                {
                    bbox = geomElement.GetBoundingBox();
                    if (bbox != null)
                    {
                        System.Diagnostics.Debug.WriteLine($"     SUCCESS: Got bbox from geometry");
                        return bbox;
                    }
                }

                System.Diagnostics.Debug.WriteLine($"     ERROR: All methods failed to get bounding box");
                return null;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"     ERROR getting bounding box: {ex.Message}");
                return null;
            }
        }

        private void HideOtherLinkInstances(View view, RevitLinkInstance keepVisible)
        {
            try
            {
                FilteredElementCollector collector = new FilteredElementCollector(_doc, view.Id)
                    .OfClass(typeof(RevitLinkInstance));

                int hiddenCount = 0;
                foreach (RevitLinkInstance linkInstance in collector)
                {
                    if (linkInstance.Id != keepVisible.Id)
                    {
                        view.HideElements(new List<ElementId> { linkInstance.Id });
                        hiddenCount++;
                    }
                }

                System.Diagnostics.Debug.WriteLine($"     Hidden {hiddenCount} other link instances");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"     ERROR hiding link instances: {ex.Message}");
            }
        }

        private void HideMasterPlanElements(View view, BoundingBoxXYZ villaBBox, double margin)
        {
            try
            {
                // Part 1: Hide categories in the current document
                System.Diagnostics.Debug.WriteLine($"     Hiding master plan elements by category...");

                List<BuiltInCategory> categoriesToHide = new List<BuiltInCategory>
                {
                    BuiltInCategory.OST_Lines,
                    BuiltInCategory.OST_DetailComponents,
                    BuiltInCategory.OST_Areas,
                    BuiltInCategory.OST_AreaTags,
                    BuiltInCategory.OST_Rooms,
                    BuiltInCategory.OST_RoomTags,
                    BuiltInCategory.OST_MEPSpaces,
                    BuiltInCategory.OST_MEPSpaceTags,
                    BuiltInCategory.OST_SiteProperty,
                    BuiltInCategory.OST_SitePropertyLineSegment,
                    BuiltInCategory.OST_Grids,
                    BuiltInCategory.OST_Levels,
                    BuiltInCategory.OST_Dimensions,
                    BuiltInCategory.OST_TextNotes,
                    BuiltInCategory.OST_GenericAnnotation,
                    BuiltInCategory.OST_SectionBox,
                    BuiltInCategory.OST_RoomSeparationLines,
                    BuiltInCategory.OST_AreaSchemeLines,
                    BuiltInCategory.OST_CLines,
                    BuiltInCategory.OST_Site,
                    BuiltInCategory.OST_Topography,
                    BuiltInCategory.OST_Planting,
                    BuiltInCategory.OST_Parking,
                    BuiltInCategory.OST_VolumeOfInterest  // Scope Box
                };

                int categoriesHidden = 0;
                foreach (BuiltInCategory builtInCat in categoriesToHide)
                {
                    try
                    {
                        Category cat = Category.GetCategory(_doc, builtInCat);
                        if (cat != null && view.CanCategoryBeHidden(cat.Id))
                        {
                            view.SetCategoryHidden(cat.Id, true);
                            categoriesHidden++;
                        }
                    }
                    catch { }
                }

                System.Diagnostics.Debug.WriteLine($"     ✓ Hidden {categoriesHidden} categories in current document");

                // Part 2: Hide categories in ALL Revit links (for scope boxes and other elements in links)
                System.Diagnostics.Debug.WriteLine($"     Hiding categories in Revit links...");

                FilteredElementCollector linkCollector = new FilteredElementCollector(_doc)
                    .OfClass(typeof(RevitLinkInstance));

                int linksProcessed = 0;
                foreach (RevitLinkInstance linkInstance in linkCollector)
                {
                    try
                    {
                        Document linkDoc = linkInstance.GetLinkDocument();
                        if (linkDoc == null)
                            continue;

                        // Create override graphics settings (hide = halftone with 100% transparency)
                        OverrideGraphicSettings overrides = new OverrideGraphicSettings();
                        overrides.SetProjectionLineWeight(0);
                        overrides.SetSurfaceTransparency(100); // 100% transparent = invisible
                        overrides.SetHalftone(true);

                        // Apply overrides to each category in the link
                        foreach (BuiltInCategory builtInCat in categoriesToHide)
                        {
                            try
                            {
                                Category cat = Category.GetCategory(linkDoc, builtInCat);
                                if (cat != null)
                                {
                                    // Set category override for this link in this view
                                    view.SetCategoryOverrides(cat.Id, overrides);
                                }
                            }
                            catch { }
                        }

                        linksProcessed++;
                        System.Diagnostics.Debug.WriteLine($"       Processed link: {linkInstance.Name}");
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine($"       ERROR processing link: {ex.Message}");
                    }
                }

                System.Diagnostics.Debug.WriteLine($"     ✓ Processed {linksProcessed} Revit links");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"     ERROR hiding master plan elements: {ex.Message}");
            }
        }

        private void CropViewToVilla(ViewPlan view, BoundingBoxXYZ villaBBox, double margin)
        {
            try
            {
                // Enable crop box
                view.CropBoxActive = true;
                System.Diagnostics.Debug.WriteLine($"     Enabled CropBoxActive");

                // Get current crop box
                BoundingBoxXYZ cropBox = view.CropBox;

                // Expand villa bounds by margin
                XYZ newMin = new XYZ(
                    villaBBox.Min.X - margin,
                    villaBBox.Min.Y - margin,
                    cropBox.Min.Z  // Keep original Z
                );

                XYZ newMax = new XYZ(
                    villaBBox.Max.X + margin,
                    villaBBox.Max.Y + margin,
                    cropBox.Max.Z  // Keep original Z
                );

                System.Diagnostics.Debug.WriteLine($"     New Crop Min: ({newMin.X:F2}, {newMin.Y:F2}, {newMin.Z:F2})");
                System.Diagnostics.Debug.WriteLine($"     New Crop Max: ({newMax.X:F2}, {newMax.Y:F2}, {newMax.Z:F2})");

                // Set new crop box bounds
                cropBox.Min = newMin;
                cropBox.Max = newMax;
                view.CropBox = cropBox;

                System.Diagnostics.Debug.WriteLine($"  ✓ View cropped successfully");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"     ERROR cropping view: {ex.Message}");
                throw;
            }
        }

        private void AdjustViewScale(View view, BoundingBoxXYZ villaBBox, double margin)
        {
            try
            {
                // Calculate villa dimensions for info
                double villaWidth = villaBBox.Max.X - villaBBox.Min.X + (2 * margin);
                double villaHeight = villaBBox.Max.Y - villaBBox.Min.Y + (2 * margin);

                System.Diagnostics.Debug.WriteLine($"     Villa dimensions: Width={villaWidth:F2} ft, Height={villaHeight:F2} ft");

                // Use the scale selected by the user
                view.Scale = SelectedScale;
                System.Diagnostics.Debug.WriteLine($"     ✓ View scale set to 1:{SelectedScale} (user selected)");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"     ERROR adjusting scale: {ex.Message}");
                // Fallback to a reasonable default scale
                try
                {
                    view.Scale = 100;
                    System.Diagnostics.Debug.WriteLine($"     Fallback: View scale set to 1:100");
                }
                catch
                {
                    System.Diagnostics.Debug.WriteLine($"     Could not set scale at all");
                }
            }
        }

        private void PlaceViewOnSheet(ViewPlan view, ViewSheet sheet, BoundingBoxXYZ villaBBox, double margin)
        {
            System.Diagnostics.Debug.WriteLine($"\n     === PlaceViewOnSheet START ===");
            System.Diagnostics.Debug.WriteLine($"     View: {view?.Name ?? "NULL"}, ID: {view?.Id}");
            System.Diagnostics.Debug.WriteLine($"     Sheet: {sheet?.SheetNumber ?? "NULL"} - {sheet?.Name ?? "NULL"}, ID: {sheet?.Id}");

            try
            {
                if (view == null)
                {
                    System.Diagnostics.Debug.WriteLine($"     ✗ ERROR: View is NULL!");
                    return;
                }

                if (sheet == null)
                {
                    System.Diagnostics.Debug.WriteLine($"     ✗ ERROR: Sheet is NULL!");
                    return;
                }

                // Check if view can be added to sheet
                bool canAdd = Viewport.CanAddViewToSheet(_doc, sheet.Id, view.Id);
                System.Diagnostics.Debug.WriteLine($"     CanAddViewToSheet: {canAdd}");

                if (canAdd)
                {
                    // Get sheet bounds (returns BoundingBoxUV for sheets)
                    BoundingBoxUV sheetBox = sheet.Outline;
                    UV sheetMin = sheetBox.Min;
                    UV sheetMax = sheetBox.Max;

                    System.Diagnostics.Debug.WriteLine($"     Sheet outline: Min(U={sheetMin.U:F2}, V={sheetMin.V:F2}), Max(U={sheetMax.U:F2}, V={sheetMax.V:F2})");

                    // Get title block bounds to find actual available space for viewport
                    double availableWidth = sheetMax.U - sheetMin.U;
                    double availableHeight = sheetMax.V - sheetMin.V;

                    // Try to find title block to get more accurate available space
                    FilteredElementCollector titleBlockCollector = new FilteredElementCollector(_doc, sheet.Id)
                        .OfCategory(BuiltInCategory.OST_TitleBlocks);

                    foreach (Element titleBlock in titleBlockCollector)
                    {
                        try
                        {
                            // Get title block geometry bounds
                            Options geoOptions = new Options();
                            geoOptions.ComputeReferences = false;
                            geoOptions.DetailLevel = ViewDetailLevel.Coarse;
                            GeometryElement geoElem = titleBlock.get_Geometry(geoOptions);

                            if (geoElem != null)
                            {
                                BoundingBoxXYZ tbBox = geoElem.GetBoundingBox();
                                if (tbBox != null)
                                {
                                    // Estimate drawing area (typically title block has margins)
                                    // Use 90% of sheet size as safe drawing area
                                    double tbMargin = 0.05; // 5% margin on each side
                                    availableWidth = (sheetMax.U - sheetMin.U) * (1.0 - 2 * tbMargin);
                                    availableHeight = (sheetMax.V - sheetMin.V) * (1.0 - 2 * tbMargin);

                                    System.Diagnostics.Debug.WriteLine($"     Title block found - Available space: {availableWidth:F2} x {availableHeight:F2} ft");
                                    break;
                                }
                            }
                        }
                        catch { }
                    }

                    if (titleBlockCollector.Count() == 0)
                    {
                        // No title block found, use conservative estimate
                        double tbMargin = 0.1; // 10% margin
                        availableWidth = (sheetMax.U - sheetMin.U) * (1.0 - 2 * tbMargin);
                        availableHeight = (sheetMax.V - sheetMin.V) * (1.0 - 2 * tbMargin);
                        System.Diagnostics.Debug.WriteLine($"     No title block - Using conservative space: {availableWidth:F2} x {availableHeight:F2} ft");
                    }

                    // Calculate villa size in paper space based on scale
                    double villaWidth = villaBBox.Max.X - villaBBox.Min.X + (2 * margin);
                    double villaHeight = villaBBox.Max.Y - villaBBox.Min.Y + (2 * margin);
                    int viewScale = view.Scale;

                    double villaWidthPaper = villaWidth / viewScale;
                    double villaHeightPaper = villaHeight / viewScale;

                    System.Diagnostics.Debug.WriteLine($"     Villa size: {villaWidth:F2} x {villaHeight:F2} ft (model), Scale: 1:{viewScale}");
                    System.Diagnostics.Debug.WriteLine($"     Villa size: {villaWidthPaper:F4} x {villaHeightPaper:F4} ft (paper)");

                    // Check if villa fits at current scale
                    bool fitsWidth = villaWidthPaper <= availableWidth;
                    bool fitsHeight = villaHeightPaper <= availableHeight;

                    if (!fitsWidth || !fitsHeight)
                    {
                        System.Diagnostics.Debug.WriteLine($"     ⚠⚠⚠ WARNING: Villa TOO LARGE for sheet at scale 1:{viewScale}! ⚠⚠⚠");
                        System.Diagnostics.Debug.WriteLine($"       Villa needs: {villaWidthPaper:F4} x {villaHeightPaper:F4} ft");
                        System.Diagnostics.Debug.WriteLine($"       Available: {availableWidth:F4} x {availableHeight:F4} ft");

                        // Calculate recommended scale
                        double scaleForWidth = villaWidth / availableWidth;
                        double scaleForHeight = villaHeight / availableHeight;
                        double recommendedScale = Math.Max(scaleForWidth, scaleForHeight);
                        int suggestedScale = (int)Math.Ceiling(recommendedScale / 50.0) * 50; // Round up to nearest 50

                        System.Diagnostics.Debug.WriteLine($"       RECOMMENDED SCALE: 1:{suggestedScale} or larger");
                        System.Diagnostics.Debug.WriteLine($"       (Continuing anyway - viewport will extend beyond title block)");
                    }
                    else
                    {
                        System.Diagnostics.Debug.WriteLine($"     ✓ Villa fits within available sheet space");
                    }

                    // Calculate center of sheet (UV coordinates)
                    XYZ center = new XYZ(
                        (sheetMin.U + sheetMax.U) / 2.0,
                        (sheetMin.V + sheetMax.V) / 2.0,
                        0
                    );

                    System.Diagnostics.Debug.WriteLine($"     Placing viewport at center: ({center.X:F2}, {center.Y:F2})");

                    // Create viewport at center
                    Viewport viewport = Viewport.Create(_doc, sheet.Id, view.Id, center);

                    if (viewport != null)
                    {
                        System.Diagnostics.Debug.WriteLine($"     ✓ VIEWPORT CREATED! ID: {viewport.Id}");

                        // Get viewport info for debugging
                        try
                        {
                            Outline vpOutline = viewport.GetBoxOutline();
                            XYZ vpMin = vpOutline.MinimumPoint;
                            XYZ vpMax = vpOutline.MaximumPoint;

                            double vpWidth = vpMax.X - vpMin.X;
                            double vpHeight = vpMax.Y - vpMin.Y;
                            System.Diagnostics.Debug.WriteLine($"     Viewport size: {vpWidth:F4} x {vpHeight:F4} ft");

                            // Check if viewport fits within sheet
                            bool fitsHorizontally = vpMin.X >= sheetMin.U && vpMax.X <= sheetMax.U;
                            bool fitsVertically = vpMin.Y >= sheetMin.V && vpMax.Y <= sheetMax.V;

                            if (fitsHorizontally && fitsVertically)
                            {
                                System.Diagnostics.Debug.WriteLine($"     ✓ Viewport fits within sheet bounds");
                            }
                            else
                            {
                                System.Diagnostics.Debug.WriteLine($"     ⚠ WARNING: Viewport extends beyond sheet bounds");
                            }
                        }
                        catch (Exception ex)
                        {
                            System.Diagnostics.Debug.WriteLine($"     WARNING: Could not get viewport info: {ex.Message}");
                        }
                    }
                    else
                    {
                        System.Diagnostics.Debug.WriteLine($"     ✗✗✗ ERROR: Viewport.Create returned NULL! ✗✗✗");
                    }
                }
                else
                {
                    System.Diagnostics.Debug.WriteLine($"     ✗ Cannot add view to sheet!");
                    System.Diagnostics.Debug.WriteLine($"       Possible reasons:");
                    System.Diagnostics.Debug.WriteLine($"       - View might already be placed on another sheet");
                    System.Diagnostics.Debug.WriteLine($"       - View might be a template");
                    System.Diagnostics.Debug.WriteLine($"       - Sheet might not accept this view type");
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"     ✗✗✗ EXCEPTION in PlaceViewOnSheet: {ex.Message} ✗✗✗");
                System.Diagnostics.Debug.WriteLine($"     Stack trace: {ex.StackTrace}");
                throw;
            }
            finally
            {
                System.Diagnostics.Debug.WriteLine($"     === PlaceViewOnSheet END ===\n");
            }
        }
    }

    public class VillaSheetMatch : ObservableObject
    {
        private bool _isSelected;
        private string _status;

        public string VillaName { get; set; }
        public Element VillaElement { get; set; }
        public ViewSheet MatchedSheet { get; set; }

        public string SheetInfo
        {
            get
            {
                if (MatchedSheet != null)
                    return $"{MatchedSheet.SheetNumber} - {MatchedSheet.Name}";
                return "No Match";
            }
        }

        public bool IsSelected
        {
            get => _isSelected;
            set => SetProperty(ref _isSelected, value);
        }

        public string Status
        {
            get => _status;
            set => SetProperty(ref _status, value);
        }
    }
}