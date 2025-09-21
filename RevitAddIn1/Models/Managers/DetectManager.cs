using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using Autodesk.Revit.DB;
using RevitAddIn1.Models;
using System.Collections.Concurrent;
using System.Threading.Tasks;

namespace RevitAddIn1.Models.Managers
{
    public static class DetectManager
    {
        // Cache for element solids to avoid repeated extraction
        private static readonly Dictionary<ElementId, Solid> _solidCache = new Dictionary<ElementId, Solid>();

        public static ObservableCollection<Clash> DetectClashes(string categoryOne, string categoryTwo, List<string>? selectedLinkNames = null)
        {
            const double feetToMeter = 0.3048;
            ObservableCollection<Clash> clashes = new ObservableCollection<Clash>();

            // Get document from the current context through StartupCommand
            var handler = RevitAddIn1.Commands.StartupCommand.Handler;
            if (handler?.SaveStateEventHandler?.Document == null)
                return clashes;

            var document = handler.SaveStateEventHandler.Document;

            // Clear cache at the start of each detection
            _solidCache.Clear();

            // Get elements with improved filtering
            List<Element> elementsToOpen = GetActiveDocumentElementsOptimized(document, categoryOne);
            List<Element> elementsMakeAClash = GetElementsFromSelectedLinksOptimized(document, categoryTwo, selectedLinkNames);

            if (elementsMakeAClash.Count == 0 || elementsToOpen.Count == 0)
                return clashes;

            // Pre-extract and cache solids with parallel processing
            var categoryAElements = ExtractSolidsParallel(elementsToOpen);
            var categoryBElements = ExtractSolidsParallel(elementsMakeAClash);

            // Use spatial indexing for faster intersection detection
            var spatialIndex = BuildSpatialIndex(categoryBElements);

            // Process clashes with optimized detection
            var detectedClashes = new ConcurrentBag<Clash>();

            Parallel.ForEach(categoryAElements, elementPairA =>
            {
                if (elementPairA.Solid == null) return;

                // Get spatially nearby elements instead of checking all elements
                var nearbyElements = GetNearbyElements(spatialIndex, elementPairA.BoundingBox);

                foreach (var elementPairB in nearbyElements)
                {
                    if (elementPairB.Solid == null) continue;

                    try
                    {
                        // Quick bounding box check first (very fast)
                        if (!BoundingBoxesIntersect(elementPairA.BoundingBox, elementPairB.BoundingBox))
                            continue;

                        // More expensive solid intersection check
                        Solid? intersectSolid = BooleanOperationsUtils.ExecuteBooleanOperation(
                            elementPairA.Solid, elementPairB.Solid, BooleanOperationsType.Intersect);

                        if (intersectSolid != null && intersectSolid.Volume > 0.001) // Minimum volume threshold
                        {
                            var clash = CreateClashOptimized(
                                elementPairA.Element, elementPairB.Element,
                                elementPairA.Solid, elementPairB.Solid, intersectSolid,
                                categoryOne, categoryTwo, feetToMeter);

                            if (clash != null)
                                detectedClashes.Add(clash);
                        }
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine($"Error processing clash: {ex.Message}");
                        continue;
                    }
                }
            });

            // Convert to ObservableCollection
            foreach (var clash in detectedClashes)
            {
                clashes.Add(clash);
            }

            return clashes;
        }

        // Optimized solid extraction with caching
        private static List<ElementWithSolid> ExtractSolidsParallel(List<Element> elements)
        {
            var results = new ConcurrentBag<ElementWithSolid>();

            Parallel.ForEach(elements, element =>
            {
                try
                {
                    Solid? solid = GetCachedElementSolid(element);
                    if (solid != null && solid.Volume > 0)
                    {
                        var bbox = element.get_BoundingBox(null);
                        if (bbox != null)
                        {
                            results.Add(new ElementWithSolid
                            {
                                Element = element,
                                Solid = solid,
                                BoundingBox = bbox
                            });
                        }
                    }
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Error extracting solid for element {element.Id}: {ex.Message}");
                }
            });

            return results.ToList();
        }

        // Cache-enabled solid extraction
        private static Solid? GetCachedElementSolid(Element element)
        {
            if (_solidCache.TryGetValue(element.Id, out Solid? cachedSolid))
                return cachedSolid;

            Solid? solid = GetElementSolid(element);
            if (solid != null)
                _solidCache[element.Id] = solid;

            return solid;
        }

        // Build spatial index for faster proximity queries
        private static Dictionary<string, List<ElementWithSolid>> BuildSpatialIndex(List<ElementWithSolid> elements)
        {
            var spatialIndex = new Dictionary<string, List<ElementWithSolid>>();

            foreach (var element in elements)
            {
                var gridKeys = GetSpatialGridKeys(element.BoundingBox);
                foreach (var key in gridKeys)
                {
                    if (!spatialIndex.ContainsKey(key))
                        spatialIndex[key] = new List<ElementWithSolid>();

                    spatialIndex[key].Add(element);
                }
            }

            return spatialIndex;
        }

        // Get spatial grid keys for an element (simple grid-based spatial partitioning)
        private static List<string> GetSpatialGridKeys(BoundingBoxXYZ bbox)
        {
            const double gridSize = 50.0; // 50 feet grid size
            var keys = new List<string>();

            int minX = (int)(bbox.Min.X / gridSize);
            int maxX = (int)(bbox.Max.X / gridSize);
            int minY = (int)(bbox.Min.Y / gridSize);
            int maxY = (int)(bbox.Max.Y / gridSize);
            int minZ = (int)(bbox.Min.Z / gridSize);
            int maxZ = (int)(bbox.Max.Z / gridSize);

            for (int x = minX; x <= maxX; x++)
            {
                for (int y = minY; y <= maxY; y++)
                {
                    for (int z = minZ; z <= maxZ; z++)
                    {
                        keys.Add($"{x}_{y}_{z}");
                    }
                }
            }

            return keys;
        }

        // Get nearby elements using spatial index
        private static List<ElementWithSolid> GetNearbyElements(
            Dictionary<string, List<ElementWithSolid>> spatialIndex,
            BoundingBoxXYZ bbox)
        {
            var nearbyElements = new HashSet<ElementWithSolid>();
            var gridKeys = GetSpatialGridKeys(bbox);

            foreach (var key in gridKeys)
            {
                if (spatialIndex.TryGetValue(key, out List<ElementWithSolid>? elements))
                {
                    foreach (var element in elements)
                    {
                        nearbyElements.Add(element);
                    }
                }
            }

            return nearbyElements.ToList();
        }

        // Fast bounding box intersection check
        private static bool BoundingBoxesIntersect(BoundingBoxXYZ box1, BoundingBoxXYZ box2)
        {
            const double tolerance = 0.001; // Small tolerance for floating point comparison

            return box1.Min.X <= box2.Max.X + tolerance && box1.Max.X >= box2.Min.X - tolerance &&
                   box1.Min.Y <= box2.Max.Y + tolerance && box1.Max.Y >= box2.Min.Y - tolerance &&
                   box1.Min.Z <= box2.Max.Z + tolerance && box1.Max.Z >= box2.Min.Z - tolerance;
        }

        // Optimized clash creation with minimal face analysis
        private static Clash? CreateClashOptimized(Element elementToOpen, Element elementMakeAClash,
            Solid elementToOpenSolid, Solid elementMakeAClashSolid, Solid intersectSolid,
            string categoryOne, string categoryTwo, double feetToMeter)
        {
            try
            {
                // Simplified face analysis - only for the largest face
                PlanarFace? elementToOpenPlanerFace = GetLargestPlanarFace(elementToOpenSolid);

                double width = 100.0; // Default values
                double length = 100.0;

                // Only do detailed face analysis if we found a suitable face
                if (elementToOpenPlanerFace != null)
                {
                    var dimensions = CalculateOpeningDimensions(intersectSolid, elementToOpenPlanerFace);
                    width = dimensions.width;
                    length = dimensions.length;
                }

                string message = $"{categoryOne} with id {elementToOpen.Id} clash with {categoryTwo} with id {elementMakeAClash.Id}";

                if (categoryOne != "Beam")
                {
                    XYZ intersectCenter = intersectSolid.ComputeCentroid();
                    var (distance1, distance2, distance3) = CalculateNonBeamDistances(elementToOpen, intersectCenter, categoryOne);

                    return new Clash()
                    {
                        Message = message,
                        SolidToOpen = elementToOpenSolid,
                        IntersectSolid = intersectSolid,
                        SolidOfClash = elementMakeAClashSolid,
                        ElementToOpen = elementToOpen,
                        ElementOfClash = elementMakeAClash,
                        Distance1 = Math.Round(distance1, 0).ToString(),
                        Distance2 = Math.Round(distance2, 0).ToString(),
                        Distance3 = Math.Round(distance3, 0).ToString(),
                        Length1 = Math.Round(width, 2).ToString(),
                        Length2 = Math.Round(length, 2).ToString()
                    };
                }
                else
                {
                    // Simplified beam calculation
                    var distances = CalculateBeamDistances(elementToOpen, intersectSolid, feetToMeter);

                    return new Clash()
                    {
                        Message = message,
                        SolidToOpen = elementToOpenSolid,
                        IntersectSolid = intersectSolid,
                        SolidOfClash = elementMakeAClashSolid,
                        ElementToOpen = elementToOpen,
                        ElementOfClash = elementMakeAClash,
                        Distance1 = Math.Round(distances.distance1 * 1000, 0).ToString(),
                        Distance2 = Math.Round(distances.distance2 * 1000, 0).ToString(),
                        Distance3 = Math.Round(distances.distance3 * 1000, 0).ToString(),
                        Length1 = Math.Round(width, 2).ToString(),
                        Length2 = Math.Round(length, 2).ToString()
                    };
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error creating clash: {ex.Message}");
                return null;
            }
        }

        // Simplified method to get the largest planar face
        private static PlanarFace? GetLargestPlanarFace(Solid solid)
        {
            PlanarFace? largestFace = null;
            double maxArea = 0;

            try
            {
                foreach (Face face in solid.Faces)
                {
                    if (face is PlanarFace planarFace && face.Area > maxArea)
                    {
                        maxArea = face.Area;
                        largestFace = planarFace;
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error getting largest planar face: {ex.Message}");
            }

            return largestFace;
        }

        // Simplified opening dimension calculation
        private static (double width, double length) CalculateOpeningDimensions(Solid intersectSolid, PlanarFace face)
        {
            try
            {
                // Get bounding box of intersection solid
                var bbox = intersectSolid.GetBoundingBox();
                if (bbox != null)
                {
                    double dx = UnitUtils.Convert(Math.Abs(bbox.Max.X - bbox.Min.X), UnitTypeId.Feet, UnitTypeId.Millimeters);
                    double dy = UnitUtils.Convert(Math.Abs(bbox.Max.Y - bbox.Min.Y), UnitTypeId.Feet, UnitTypeId.Millimeters);
                    double dz = UnitUtils.Convert(Math.Abs(bbox.Max.Z - bbox.Min.Z), UnitTypeId.Feet, UnitTypeId.Millimeters);

                    // Return the two largest dimensions
                    var dimensions = new[] { dx, dy, dz }.OrderByDescending(d => d).ToArray();
                    return (dimensions[1], dimensions[0]); // width, length
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error calculating dimensions: {ex.Message}");
            }

            return (100.0, 100.0); // Default fallback
        }

        // Simplified beam distance calculation
        private static (double distance1, double distance2, double distance3) CalculateBeamDistances(
            Element element, Solid intersectSolid, double feetToMeter)
        {
            try
            {
                if (element.Location is LocationCurve locationCurve)
                {
                    XYZ startPoint = locationCurve.Curve.GetEndPoint(0);
                    XYZ endPoint = locationCurve.Curve.GetEndPoint(1);
                    XYZ intersectCenter = intersectSolid.ComputeCentroid();

                    double distanceStartToCenter = Math.Sqrt(
                        Math.Pow(startPoint.X - intersectCenter.X, 2) +
                        Math.Pow(startPoint.Y - intersectCenter.Y, 2)
                    ) * feetToMeter;

                    double distanceEndToCenter = Math.Sqrt(
                        Math.Pow(endPoint.X - intersectCenter.X, 2) +
                        Math.Pow(endPoint.Y - intersectCenter.Y, 2)
                    ) * feetToMeter;

                    double verticalDistance = Math.Abs(startPoint.Z - intersectCenter.Z) * feetToMeter;

                    return (distanceStartToCenter, distanceEndToCenter, verticalDistance);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error calculating beam distances: {ex.Message}");
            }

            return (50.0, 40.0, 30.0); // Default fallback
        }

        // Optimized element collection for active document
        private static List<Element> GetActiveDocumentElementsOptimized(Document document, string category)
        {
            BuiltInCategory builtInCategory = GetBuiltInCategory(category);

            var elements = new FilteredElementCollector(document)
                .OfCategory(builtInCategory)
                .WhereElementIsNotElementType()
                .ToList();

            // Handle Columns category special case
            if (category == "Columns")
            {
                var structuralColumns = new FilteredElementCollector(document)
                    .OfCategory(BuiltInCategory.OST_StructuralColumns)
                    .WhereElementIsNotElementType()
                    .ToList();
                elements.AddRange(structuralColumns);
            }

            // Filter out elements without valid geometry after collection
            return elements.Where(HasValidGeometry).ToList();
        }

        // Optimized element collection from links
        private static List<Element> GetElementsFromSelectedLinksOptimized(Document document, string category, List<string>? selectedLinkNames)
        {
            List<Element> elements = new List<Element>();
            BuiltInCategory builtInCategory = GetBuiltInCategory(category);

            if (selectedLinkNames == null || selectedLinkNames.Count == 0)
            {
                return GetAllElementsFromAllLinksOptimized(document, builtInCategory);
            }

            var linkedDocuments = new FilteredElementCollector(document)
                .OfClass(typeof(RevitLinkInstance))
                .Cast<RevitLinkInstance>()
                .Where(link => selectedLinkNames.Contains(link.Name))
                .ToList();

            Parallel.ForEach(linkedDocuments, linkInstance =>
            {
                Document? linkedDoc = linkInstance.GetLinkDocument();
                if (linkedDoc == null) return;

                var linkedElements = new FilteredElementCollector(linkedDoc)
                    .OfCategory(builtInCategory)
                    .WhereElementIsNotElementType()
                    .ToList()
                    .Where(HasValidGeometry)
                    .ToList();

                lock (elements)
                {
                    elements.AddRange(linkedElements);
                }
            });

            return elements;
        }

        private static List<Element> GetAllElementsFromAllLinksOptimized(Document document, BuiltInCategory category)
        {
            List<Element> elements = new List<Element>();

            var linkedDocuments = new FilteredElementCollector(document)
                .OfClass(typeof(RevitLinkInstance))
                .Cast<RevitLinkInstance>()
                .ToList();

            Parallel.ForEach(linkedDocuments, linkInstance =>
            {
                Document? linkedDoc = linkInstance.GetLinkDocument();
                if (linkedDoc == null) return;

                var linkedElements = new FilteredElementCollector(linkedDoc)
                    .OfCategory(category)
                    .WhereElementIsNotElementType()
                    .ToList()
                    .Where(HasValidGeometry)
                    .ToList();

                lock (elements)
                {
                    elements.AddRange(linkedElements);
                }
            });

            return elements;
        }

        // Helper method to check if element has valid 3D geometry
        private static bool HasValidGeometry(Element element)
        {
            try
            {
                Options geomOptions = new Options { ComputeReferences = false };
                GeometryElement geomElement = element.get_Geometry(geomOptions);

                if (geomElement == null) return false;

                foreach (GeometryObject geomObj in geomElement)
                {
                    if (geomObj is Solid solid && solid.Volume > 0.001)
                    {
                        return true;
                    }
                    if (geomObj is GeometryInstance instance)
                    {
                        GeometryElement instGeometry = instance.GetInstanceGeometry();
                        if (instGeometry != null)
                        {
                            foreach (GeometryObject instObj in instGeometry)
                            {
                                if (instObj is Solid instSolid && instSolid.Volume > 0.001)
                                {
                                    return true;
                                }
                            }
                        }
                    }
                }
                return false;
            }
            catch
            {
                return false;
            }
        }

        // Keep the existing helper methods unchanged
        private static BuiltInCategory GetBuiltInCategory(string category)
        {
            return category switch
            {
                "Beam" => BuiltInCategory.OST_StructuralFraming,
                "Floor" => BuiltInCategory.OST_Floors,
                "Wall" => BuiltInCategory.OST_Walls,
                "Columns" => BuiltInCategory.OST_Columns,
                "Pipe" => BuiltInCategory.OST_PipeCurves,
                "Duct" => BuiltInCategory.OST_DuctCurves,
                "Doors" => BuiltInCategory.OST_Doors,
                _ => BuiltInCategory.OST_GenericModel
            };
        }

        public static List<string> GetAvailableLinks(Document document)
        {
            return new FilteredElementCollector(document)
                .OfClass(typeof(RevitLinkInstance))
                .Cast<RevitLinkInstance>()
                .Where(link => link.GetLinkDocument() != null)
                .Select(link => link.Name)
                .ToList();
        }

        private static Solid? GetElementSolid(Element element)
        {
            Options geomOptions = new Options { ComputeReferences = true };
            GeometryElement geomElement = element.get_Geometry(geomOptions);

            foreach (GeometryObject geomObj in geomElement)
            {
                if (geomObj is Solid solid && solid.Volume > 0)
                {
                    return solid;
                }
            }
            return null;
        }

        // Helper method for non-beam distance calculations (keeping existing logic)
        private static (double distance1, double distance2, double distance3) CalculateNonBeamDistances(Element element, XYZ intersectCenter, string categoryOne)
        {
            double distance1 = 0, distance2 = 0, distance3 = 0;

            try
            {
                if (categoryOne == "Wall" && element is Wall wall)
                {
                    LocationCurve? wallLocation = wall.Location as LocationCurve;
                    if (wallLocation != null)
                    {
                        XYZ wallStart = wallLocation.Curve.GetEndPoint(0);
                        XYZ wallEnd = wallLocation.Curve.GetEndPoint(1);

                        distance1 = UnitUtils.Convert(Math.Sqrt(Math.Pow(wallStart.X - intersectCenter.X, 2) + Math.Pow(wallStart.Y - intersectCenter.Y, 2)), UnitTypeId.Feet, UnitTypeId.Millimeters);
                        distance2 = UnitUtils.Convert(Math.Sqrt(Math.Pow(wallEnd.X - intersectCenter.X, 2) + Math.Pow(wallEnd.Y - intersectCenter.Y, 2)), UnitTypeId.Feet, UnitTypeId.Millimeters);

                        if (wallLocation.Curve is Line wallLine)
                        {
                            XYZ closestPoint = wallLine.Project(intersectCenter).XYZPoint;
                            distance3 = UnitUtils.Convert(intersectCenter.DistanceTo(closestPoint), UnitTypeId.Feet, UnitTypeId.Millimeters);
                        }
                    }
                }
                else if (categoryOne == "Floor")
                {
                    BoundingBoxXYZ? bbox = element.get_BoundingBox(null);
                    if (bbox != null)
                    {
                        distance1 = UnitUtils.Convert(intersectCenter.DistanceTo(bbox.Min), UnitTypeId.Feet, UnitTypeId.Millimeters);
                        distance2 = UnitUtils.Convert(intersectCenter.DistanceTo(bbox.Max), UnitTypeId.Feet, UnitTypeId.Millimeters);
                        distance3 = UnitUtils.Convert(Math.Abs(bbox.Min.Z - intersectCenter.Z), UnitTypeId.Feet, UnitTypeId.Millimeters);
                    }
                }
                else if (categoryOne == "Columns")
                {
                    BoundingBoxXYZ? bbox = element.get_BoundingBox(null);
                    if (bbox != null)
                    {
                        XYZ columnCenter = (bbox.Min + bbox.Max) / 2;
                        distance1 = UnitUtils.Convert(intersectCenter.DistanceTo(columnCenter), UnitTypeId.Feet, UnitTypeId.Millimeters);
                        distance2 = UnitUtils.Convert(Math.Abs(intersectCenter.Z - bbox.Min.Z), UnitTypeId.Feet, UnitTypeId.Millimeters);
                        distance3 = UnitUtils.Convert(Math.Abs(intersectCenter.Z - bbox.Max.Z), UnitTypeId.Feet, UnitTypeId.Millimeters);
                    }
                }
                else
                {
                    BoundingBoxXYZ? bbox = element.get_BoundingBox(null);
                    if (bbox != null)
                    {
                        distance1 = UnitUtils.Convert(intersectCenter.DistanceTo(bbox.Min), UnitTypeId.Feet, UnitTypeId.Millimeters);
                        distance2 = UnitUtils.Convert(intersectCenter.DistanceTo(bbox.Max), UnitTypeId.Feet, UnitTypeId.Millimeters);
                        distance3 = UnitUtils.Convert(intersectCenter.DistanceTo((bbox.Min + bbox.Max) / 2), UnitTypeId.Feet, UnitTypeId.Millimeters);
                    }
                }

                distance1 = Math.Max(10, distance1);
                distance2 = Math.Max(10, distance2);
                distance3 = Math.Max(10, distance3);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error calculating distances: {ex.Message}");
                distance1 = 50;
                distance2 = 40;
                distance3 = 30;
            }

            return (distance1, distance2, distance3);
        }
    }

    // Helper class for elements with cached data
    public class ElementWithSolid
    {
        public Element Element { get; set; }
        public Solid Solid { get; set; }
        public BoundingBoxXYZ BoundingBox { get; set; }
    }
}
