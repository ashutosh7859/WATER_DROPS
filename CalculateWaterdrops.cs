using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

using Autodesk.AutoCAD.Colors;
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.Geometry;
using Autodesk.AutoCAD.Runtime;
using Autodesk.Civil.ApplicationServices;
using Autodesk.Civil.DatabaseServices;

[assembly: CommandClass(
    typeof(Autodesk.CivilizedDevelopment.CalculateWaterdrops))]

namespace Autodesk.CivilizedDevelopment
{
    /// <summary>
    /// Provides commands for calculating and analyzing waterdrop flow paths on TIN surfaces.
    /// </summary>
    public class CalculateWaterdrops
    {
        /// <summary>
        /// Calculates waterdrops for a selected TIN surface from triangle centroids.
        /// </summary>
        [CommandMethod("CDS_CalculateWaterdrops")]
        public void CDS_CalculateWaterdrops()
        {
            try
            {
                using (Transaction ts = startTransaction())
                {
                    ObjectId surfaceId = promptForTinSurface();
                    if (surfaceId != ObjectId.Null)
                    {
                        calculateWaterdropsForOneSurface(ts, surfaceId);
                        ts.Commit();
                    }
                }
            }
            catch (System.Exception ex)
            {
                write($"\nError in CDS_CalculateWaterdrops: {ex.Message}");
            }
        }

        /// <summary>
        /// Calculates waterdrops for all TIN surfaces in the drawing (Non-interactive/Forge friendly).
        /// </summary>
        [CommandMethod("CDS_CalculatedWaterdropsForAllSurfaces")]
        public void CDS_CalculatedWaterdropsForAllSurfaces()
        {
            try
            {
                using (Transaction ts = startTransaction())
                {
                    ObjectIdCollection surfaceIds = CivilApplication.ActiveDocument.GetSurfaceIds();
                    foreach (ObjectId surfaceId in surfaceIds)
                    {
                        calculateWaterdropsForOneSurface(ts, surfaceId);
                    }
                    ts.Commit();
                }
            }
            catch (System.Exception ex)
            {
                write($"\nError in CDS_CalculatedWaterdropsForAllSurfaces: {ex.Message}");
            }
        }

        /// <summary>
        /// Generates flow paths and keeps only the top 30 longest paths.
        /// </summary>
        [CommandMethod("CDS_GetTop10FlowPaths")]
        public void CDS_GetTop10FlowPaths()
        {
            try
            {
                using (Transaction ts = startTransaction())
                {
                    ObjectId surfaceId = promptForTinSurface();
                    if (surfaceId == ObjectId.Null) return;

                    TinSurface surface = surfaceId.GetObject(OpenMode.ForWrite) as TinSurface;
                    if (surface == null) return;

                    ObjectIdCollection allDrops = calculateWaterdropsFromVertices(surface);
                    List<WaterdropPathInfo> uniquePaths = collectUniquePathInfo(allDrops);
                    ObjectIdCollection topDrops = selectTopNPaths(uniquePaths, 30);

                    HashSet<ObjectId> keepIds = new HashSet<ObjectId>();
                    foreach (ObjectId id in topDrops)
                    {
                        keepIds.Add(id);
                    }

                    eraseUnselectedDrops(ts, allDrops, keepIds);
                    ts.Commit();
                }
            }
            catch (System.Exception ex)
            {
                write($"\nError in CDS_GetTop10FlowPaths: {ex.Message}");
            }
        }

        /// <summary>
        /// Generates flow paths from all vertices of a selected surface.
        /// </summary>
        [CommandMethod("CDS_GetAllFlowPaths")]
        public void CDS_GetAllFlowPaths()
        {
            try
            {
                using (Transaction ts = startTransaction())
                {
                    ObjectId surfaceId = promptForTinSurface();
                    if (surfaceId == ObjectId.Null) return;

                    TinSurface surface = surfaceId.GetObject(OpenMode.ForWrite) as TinSurface;
                    if (surface == null) return;

                    ObjectIdCollection allDrops = calculateWaterdropsFromVertices(surface);
                    write($"\nGenerated {allDrops.Count} flow paths.");
                    ts.Commit();
                }
            }
            catch (System.Exception ex)
            {
                write($"\nError in CDS_GetAllFlowPaths: {ex.Message}");
            }
        }

        /// <summary>
        /// Keeps flow paths that are at least 10% of the maximum length.
        /// </summary>
        [CommandMethod("CDS_GetMajorFlowPaths")]
        public void CDS_GetMajorFlowPaths()
        {
            try
            {
                using (Transaction ts = startTransaction())
                {
                    ObjectId surfaceId = promptForTinSurface();
                    if (surfaceId == ObjectId.Null) return;

                    TinSurface surface = surfaceId.GetObject(OpenMode.ForWrite) as TinSurface;
                    if (surface == null) return;

                    ObjectIdCollection allDrops = calculateWaterdropsFromVertices(surface);
                    List<WaterdropPathInfo> uniquePaths = collectUniquePathInfo(allDrops);
                    ObjectIdCollection majorDrops = selectMajorPaths(uniquePaths, 0.10);

                    HashSet<ObjectId> keepIds = new HashSet<ObjectId>();
                    foreach (ObjectId id in majorDrops)
                    {
                        keepIds.Add(id);
                    }

                    eraseUnselectedDrops(ts, allDrops, keepIds);
                    ts.Commit();
                }
            }
            catch (System.Exception ex)
            {
                write($"\nError in CDS_GetMajorFlowPaths: {ex.Message}");
            }
        }

        private void calculateWaterdropsForOneSurface(Transaction ts, ObjectId surfaceId)
        {
            TinSurface surface = surfaceId.GetObject(OpenMode.ForWrite) as TinSurface;
            if (surface == null) return;

            ObjectIdCollection drops = new ObjectIdCollection();
            foreach (TinSurfaceTriangle triangle in surface.Triangles)
            {
                Point2d centroid = getTriangleCentroid(triangle);
                ObjectIdCollection oid = surface.Analysis.CreateWaterdrop(centroid, Autodesk.Civil.WaterdropObjectType.Polyline3D);
                foreach (ObjectId id in oid)
                {
                    drops.Add(id);
                }
            }

            double longest = calculateLongestWaterDrop(drops);
            Point3dCollection sinks = filterSinks(drops, longest);
            markSinks(ts, sinks);
        }

        private ObjectIdCollection calculateWaterdropsFromVertices(TinSurface surface)
        {
            ObjectIdCollection drops = new ObjectIdCollection();
            foreach (TinSurfaceVertex vertex in surface.Vertices)
            {
                Point2d start = new Point2d(vertex.Location.X, vertex.Location.Y);
                ObjectIdCollection oid = surface.Analysis.CreateWaterdrop(start, Autodesk.Civil.WaterdropObjectType.Polyline3D);
                foreach (ObjectId id in oid)
                {
                    drops.Add(id);
                }
            }
            return drops;
        }

        private List<WaterdropPathInfo> collectUniquePathInfo(ObjectIdCollection drops, int precision = 3)
        {
            Dictionary<string, WaterdropPathInfo> unique = new Dictionary<string, WaterdropPathInfo>();
            foreach (ObjectId id in drops)
            {
                if (id == ObjectId.Null || !id.IsValid) continue;

                Polyline3d drop = id.GetObject(OpenMode.ForRead) as Polyline3d;
                if (drop == null) continue;

                Point3d start = drop.StartPoint;
                Point3d end = drop.EndPoint;
                double length = drop.Length;
                string dedupKey = buildDedupKey(start, end, precision);

                WaterdropPathInfo info = new WaterdropPathInfo
                {
                    Id = id,
                    Length = length,
                    Start = start,
                    End = end,
                    DedupKey = dedupKey
                };

                if (!unique.TryGetValue(dedupKey, out WaterdropPathInfo existing) || info.Length > existing.Length)
                {
                    unique[dedupKey] = info;
                }
            }
            return new List<WaterdropPathInfo>(unique.Values);
        }

        private ObjectIdCollection selectTopNPaths(List<WaterdropPathInfo> paths, int topN = 10)
        {
            ObjectIdCollection selected = new ObjectIdCollection();
            if (paths == null || paths.Count == 0 || topN <= 0) return selected;

            paths.Sort((a, b) => b.Length.CompareTo(a.Length));
            int count = Math.Min(topN, paths.Count);
            for (int i = 0; i < count; i++)
            {
                selected.Add(paths[i].Id);
            }
            return selected;
        }

        private ObjectIdCollection selectMajorPaths(List<WaterdropPathInfo> paths, double ratio = 0.10)
        {
            ObjectIdCollection selected = new ObjectIdCollection();
            if (paths == null || paths.Count == 0) return selected;

            double longest = 0.0;
            foreach (WaterdropPathInfo path in paths)
            {
                if (path.Length > longest) longest = path.Length;
            }

            if (longest <= 0.0) return selected;

            double threshold = longest * ratio;
            foreach (WaterdropPathInfo path in paths)
            {
                if (path.Length >= threshold) selected.Add(path.Id);
            }
            return selected;
        }

        private void eraseUnselectedDrops(Transaction ts, ObjectIdCollection allDrops, HashSet<ObjectId> keepIds)
        {
            foreach (ObjectId id in allDrops)
            {
                if (id == ObjectId.Null || !id.IsValid || keepIds.Contains(id)) continue;

                Autodesk.AutoCAD.DatabaseServices.DBObject obj = id.GetObject(OpenMode.ForWrite, false);
                if (obj != null && !obj.IsErased)
                {
                    obj.Erase();
                }
            }
        }

        private string buildDedupKey(Point3d start, Point3d end, int precision)
        {
            double sx = Math.Round(start.X, precision);
            double sy = Math.Round(start.Y, precision);
            double ex = Math.Round(end.X, precision);
            double ey = Math.Round(end.Y, precision);
            return $"{sx}|{sy}|{ex}|{ey}";
        }

        private Point2d getTriangleCentroid(TinSurfaceTriangle triangle)
        {
            double cx = (triangle.Vertex1.Location.X + triangle.Vertex2.Location.X + triangle.Vertex3.Location.X) / 3;
            double cy = (triangle.Vertex1.Location.Y + triangle.Vertex2.Location.Y + triangle.Vertex3.Location.Y) / 3;
            return new Point2d(cx, cy);
        }

        private double calculateLongestWaterDrop(ObjectIdCollection drops)
        {
            double longest = 0;
            foreach (ObjectId id in drops)
            {
                Polyline3d drop = id.GetObject(OpenMode.ForRead) as Polyline3d;
                if (drop != null && drop.Length > longest) longest = drop.Length;
            }
            return longest;
        }

        private Point3dCollection filterSinks(ObjectIdCollection drops, double longest)
        {
            Point3dCollection sinks = new Point3dCollection();
            foreach (ObjectId id in drops)
            {
                Polyline3d drop = id.GetObject(OpenMode.ForRead) as Polyline3d;
                if (drop != null && drop.Length > (longest * .25))
                {
                    sinks.Add(drop.EndPoint);
                    write($"\nSink located at: ({drop.EndPoint.X:F2}, {drop.EndPoint.Y:F2})");
                }
            }
            return sinks;
        }

        private void markSinks(Transaction ts, Point3dCollection sinks)
        {
            BlockTable acBlkTbl = _currentDb.BlockTableId.GetObject(OpenMode.ForRead) as BlockTable;
            BlockTableRecord acBlkTblRec = acBlkTbl[BlockTableRecord.ModelSpace].GetObject(OpenMode.ForWrite) as BlockTableRecord;

            _currentDb.Pdmode = 35;
            _currentDb.Pdsize = 10;

            foreach (Point3d sink in sinks)
            {
                DBPoint sinkPoint = new DBPoint(sink);
                sinkPoint.Color = Color.FromRgb(0, 255, 255);
                sinkPoint.SetDatabaseDefaults();
                acBlkTblRec.AppendEntity(sinkPoint);
                ts.AddNewlyCreatedDBObject(sinkPoint, true);
            }
        }

        private CivilDocument _civilDoc => CivilApplication.ActiveDocument;
        private Document _currentDoc => Application.DocumentManager.MdiActiveDocument;
        private Database _currentDb => _currentDoc.Database;
        private Editor _editor => _currentDoc.Editor;

        private Transaction startTransaction() => _currentDb.TransactionManager.StartTransaction();
        private void write(string message) => _editor.WriteMessage(message);

        private ObjectId promptForTinSurface()
        {
            PromptEntityOptions opts = new PromptEntityOptions("\nSelect TIN Surface: ");
            opts.SetRejectMessage("\nSelected entity is not a TIN Surface.");
            opts.AddAllowedClass(typeof(TinSurface), false);
            PromptEntityResult result = _editor.GetEntity(opts);
            return result.Status == PromptStatus.OK ? result.ObjectId : ObjectId.Null;
        }

        private class WaterdropPathInfo
        {
            public ObjectId Id { get; set; }
            public double Length { get; set; }
            public Point3d Start { get; set; }
            public Point3d End { get; set; }
            public string DedupKey { get; set; }
        }
    }
}
