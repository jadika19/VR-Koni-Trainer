using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using OfficeOpenXml;
using OfficeOpenXml.Drawing;
using OfficeOpenXml.Drawing.Chart;
using OfficeOpenXml.Style;
using UnityEngine;
using VR_Koni.Core.Repositories;
using VR_Koni.Domain;
using Color = System.Drawing.Color;

namespace VR_Koni.Features.DataTransfer.Data.Export
{
    /// <summary>
    /// Generates an Excel workbook containing surgery statistics, charts, and images.
    /// 
    /// Excel export service with repository-backed surgery data.
    /// - Reports progress via IProgress&lt;ExportProgress&gt;
    /// - Supports cancellation via CancellationToken
    /// - Returns ExportResult with exact file path (no filesystem search)
    /// - No file dialog (caller's responsibility)
    /// 
    /// When vContainer is introduced, register as Transient (each export is a fresh operation).
    /// </summary>
    public class ExcelExportService : IExcelExportService
    {
        private const int TIME_COLUMN = 42;
        private const int DEPTH_COLUMN = 43;
        private const int MAIN_DIRECTION_COLUMN = 44;
        private const int VELOCITY_COLUMN = 45;
        private const int CHART_COLUMN_SIZE = 10;
        private const int CHART_ROW_SIZE = 21;
        private const int OVERVIEW_CHART_ROW_SIZE = 22;
        private const int IMAGE_ROW_SIZE = 19;

        private readonly ISurgeryRepository surgeryRepository;

        private ExcelPackage excel;

        /// <summary>
        /// Helper class to store surgery data with pre-resolved paths (for thread safety).
        /// Unity-specific data (image paths, chart data) must be resolved on the main thread
        /// before moving to the background thread for Excel generation.
        /// </summary>
        private class SurgeryExportData
        {
            public Surgery Surgery { get; set; }
            public string ImagePath { get; set; }
            public List<Tuple<float, float>> DepthData { get; set; }
            public List<Tuple<float, float>> VelocityData { get; set; }
            public List<Tuple<float, float>> MainDirectionData { get; set; }
            public string FailureReasons { get; set; }
        }

        protected ExcelExportService(ISurgeryRepository surgeryRepository)
        {
            this.surgeryRepository = surgeryRepository;
        }

        /// <summary>
        /// Exports all non-admin surgery data into an Excel workbook.
        /// Unity-dependent image/chart data is resolved before the EPPlus workbook is generated on a background thread.
        /// </summary>
        public async Task<ExportResult> ExportAsync(
            string targetDirectory,
            string fileName = null,
            IProgress<ExportProgress> progress = null,
            CancellationToken ct = default)
        {
            if (string.IsNullOrEmpty(targetDirectory))
                return ExportResult.Fail("No target directory specified.");

            if (string.IsNullOrEmpty(fileName))
            {
                string timestamp = DateTime.Now.ToString("dd_MM_yyyy__HH_mm_ss");
                fileName = $"KoniExport__{timestamp}.xlsx";
            }
            else if (!fileName.EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase))
            {
                fileName += ".xlsx";
            }

            string filePath = Path.Combine(targetDirectory, fileName);

            try
            {
                // --- Main thread: collect Unity-specific data ---
                progress?.Report(new ExportProgress(
                    ExportPhase.Exporting, 0f, "PhaseExporting"));

                ct.ThrowIfCancellationRequested();

                List<Surgery> surgeries = new(surgeryRepository.GetAllExcludingAdmin());
                List<SurgeryExportData> exportData = PreResolveSurgeryData(surgeries);

                progress?.Report(new ExportProgress(
                    ExportPhase.Exporting, 5f, "PhaseExporting"));

                ct.ThrowIfCancellationRequested();

                // --- Background thread: Excel generation ---
                await Task.Run(() =>
                {
                    ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
                    excel = new ExcelPackage();

                    try
                    {
                        progress?.Report(new ExportProgress(
                            ExportPhase.Exporting, 10f, "PhaseExporting"));

                        Dictionary<string, List<SurgeryExportData>> userMapping =
                            CreateUserMapping(exportData);

                        ct.ThrowIfCancellationRequested();

                        // Overview + information sheets
                        GenerateStatsSheet(
                            userMapping.SelectMany(e => e.Value).ToList(), "Overview");
                        GenerateInformationSheet();

                        progress?.Report(new ExportProgress(
                            ExportPhase.Exporting, 20f, "PhaseExporting"));

                        // Per-user sheets with progress
                        int userIndex = 0;
                        int userCount = userMapping.Count;

                        foreach (KeyValuePair<string, List<SurgeryExportData>> entry in userMapping)
                        {
                            ct.ThrowIfCancellationRequested();

                            GenerateStatsSheet(entry.Value, $"{entry.Key}_Data");
                            GenerateGraphWorksheet(entry.Value, $"{entry.Key}_Graphs");

                            userIndex++;
                            float userPercent = 20f + userIndex / (float)userCount * 60f;
                            progress?.Report(new ExportProgress(
                                ExportPhase.Exporting, userPercent, "PhaseExporting"));
                        }

                        // Save
                        progress?.Report(new ExportProgress(
                            ExportPhase.Exporting, 90f, "PhaseExporting"));

                        ct.ThrowIfCancellationRequested();

                        excel.SaveAs(new FileInfo(filePath));

                        progress?.Report(new ExportProgress(
                            ExportPhase.Exporting, 100f, "PhaseExporting"));
                    }
                    finally
                    {
                        excel?.Dispose();
                        excel = null;
                    }
                }, ct);

                Debug.Log($"Excel file created successfully at: {filePath}");
                return ExportResult.Ok(filePath);
            }
            catch (OperationCanceledException)
            {
                Debug.Log("Excel export cancelled.");
                CleanupPartialFile(filePath);
                return ExportResult.Cancel();
            }
            catch (Exception ex)
            {
                Debug.LogError($"Error creating Excel file: {ex.Message}\n{ex.StackTrace}");
                CleanupPartialFile(filePath);
                return ExportResult.Fail(ex.Message);
            }
        }

        // =====================================================================
        //  Main-thread data collection
        // =====================================================================

        private static List<SurgeryExportData> PreResolveSurgeryData(List<Surgery> surgeries)
        {
            List<SurgeryExportData> result = new List<SurgeryExportData>(surgeries.Count);

            foreach (Surgery surgery in surgeries)
            {
                result.Add(new SurgeryExportData
                {
                    Surgery = surgery,
                    ImagePath = surgery.GetImagePath(),
                    DepthData = surgery.GetDepthData(),
                    VelocityData = surgery.GetVelocityData(),
                    MainDirectionData = surgery.GetMainDirectionData(),
                    FailureReasons = surgery.GetFailureReasons()
                });
            }

            return result;
        }

        // =====================================================================
        //  User mapping
        // =====================================================================

        private static Dictionary<string, List<SurgeryExportData>> CreateUserMapping(
            List<SurgeryExportData> surgeryDataList)
        {
            Dictionary<string, List<SurgeryExportData>> userMapping = new();

            foreach (SurgeryExportData surgeryData in surgeryDataList)
            {
                Surgery surgery = surgeryData.Surgery;
                string username = surgery.Username;

                // Anonymize SHA-256 hashed usernames
                if (!string.IsNullOrEmpty(username) &&
                    username.Length == 64 &&
                    username.All(Uri.IsHexDigit))
                {
                    username = "User_" + username[..10];
                    surgery.Username = username;
                }

                if (!userMapping.TryGetValue(username, out List<SurgeryExportData> list))
                {
                    list = new List<SurgeryExportData>();
                    userMapping[username] = list;
                }

                list.Add(surgeryData);
            }

            return userMapping;
        }

        // =====================================================================
        //  Sheet generators
        // =====================================================================

        private void GenerateStatsSheet(List<SurgeryExportData> surgeryDataList, string worksheetName)
        {
            ExcelWorksheet statsSheet = excel.Workbook.Worksheets.Add(worksheetName);

            statsSheet.Cells["A1"].Value = "Username";
            statsSheet.Cells["A1"].Style.Font.Bold = true;
            statsSheet.Cells["B1"].Value = "SurgeryID";
            statsSheet.Cells["B1"].Style.Font.Bold = true;
            statsSheet.Cells["C1"].Value = "Surgery Date";
            statsSheet.Cells["C1"].Style.Font.Bold = true;
            statsSheet.Cells["D1"].Value = "Depth [mm]";
            statsSheet.Cells["D1"].Style.Font.Bold = true;
            statsSheet.Cells["E1"].Value = "LLETZ SCORE";
            statsSheet.Cells["E1"].Style.Font.Bold = true;
            statsSheet.Cells["F1"].Value = "Contact Time Loop-Cervix [hh:mm:ss.ms]";
            statsSheet.Cells["F1"].Style.Font.Bold = true;
            statsSheet.Cells["G1"].Value = "Time activated loop [hh:mm:ss.ms]";
            statsSheet.Cells["G1"].Style.Font.Bold = true;
            statsSheet.Cells["H1"].Value = "Resection Volume [mm³]";
            statsSheet.Cells["H1"].Style.Font.Bold = true;
            statsSheet.Cells["I1"].Value = "Failure Reasons";
            statsSheet.Cells["I1"].Style.Font.Bold = true;

            for (int i = 0; i < surgeryDataList.Count; i++)
            {
                AddSurgeryRow(statsSheet, surgeryDataList[i], i + 2, surgeryDataList);
            }

            statsSheet.Cells[statsSheet.Dimension.Address].AutoFitColumns();
        }

        private void GenerateInformationSheet()
        {
            ExcelWorksheet informationSheet = excel.Workbook.Worksheets.Add("Information");
            informationSheet.Cells["A1"].Value = "Usage notes";
            informationSheet.Cells["A1"].Style.Font.Bold = true;
            informationSheet.Cells["A1"].Style.Font.Size = 14;

            string[] usageHints =
            {
                "1. The data in this document originates from a simulation-based software tool developed as an open-source prototype. It is intended solely for testing and evaluation purposes and is not suitable for clinical or productive use.",
                "2. This Excel document contains data on surgeries.",
                "3. Each surgery is represented by a row in the Overview table. You can click on the Username to navigate to the detailed statistics for the user, or on the SurgeryID to view the charts and images of the specific surgery.",
                "4. The data is organized in different tables, 2 for each user: _data holds all summarised data for all surgeries of a given user and _chart holds all data and charts of this user.",
                "5. The Graphs table contains detailed charts for each surgery, including depth over time, depth over main direction, velocity over time and main direction over time.",
                "6. This export uses the original usernames as stored in the system."
            };

            for (int i = 0; i < usageHints.Length; i++)
            {
                informationSheet.Cells[$"A{i + 3}"].Value = usageHints[i];
            }

            informationSheet.Cells[informationSheet.Dimension.Address].AutoFitColumns();
        }

        private void GenerateGraphWorksheet(List<SurgeryExportData> surgeryDataList, string graphSheetName)
        {
            ExcelWorksheet graphSheet = excel.Workbook.Worksheets.Add(graphSheetName);
            int dataRow = 1;
            int graphRow = 1;
            int overviewNumberOfSurgeries = 0;

            graphSheet.Cells[1, TIME_COLUMN].Value = "Time [s]";
            graphSheet.Cells[1, TIME_COLUMN].Style.Font.Bold = true;
            graphSheet.Cells[1, DEPTH_COLUMN].Value = "Depth [mm]";
            graphSheet.Cells[1, DEPTH_COLUMN].Style.Font.Bold = true;
            graphSheet.Cells[1, MAIN_DIRECTION_COLUMN].Value = "Main Direction [mm]";
            graphSheet.Cells[1, MAIN_DIRECTION_COLUMN].Style.Font.Bold = true;
            graphSheet.Cells[1, VELOCITY_COLUMN].Value = "Velocity [mm/s]";
            graphSheet.Cells[1, VELOCITY_COLUMN].Style.Font.Bold = true;

            ExcelChart depthOverviewChart = InitChart(graphSheet, null, graphRow, 1, "Depth / Time", "Time [s]", "Depth [mm]");
            ExcelChart deviationOverviewChart = InitChart(graphSheet, null, graphRow, CHART_COLUMN_SIZE + 1, "Depth / Main Direction", "Main Direction [mm]", "Depth [mm]");
            ExcelChart velocityOverviewChart = InitChart(graphSheet, null, graphRow, 2 * CHART_COLUMN_SIZE + 1, "Velocity / Time", "Time [s]", "Velocity [mm/s]");
            ExcelChart mainDirectionOverviewChart = InitChart(graphSheet, null, graphRow, 3 * CHART_COLUMN_SIZE + 1, "Main Direction / Time", "Time [s]", "Main Direction [mm]");

            depthOverviewChart.XAxis.MinValue = 0;
            deviationOverviewChart.XAxis.MinValue = 0;
            velocityOverviewChart.XAxis.MinValue = 0;
            mainDirectionOverviewChart.XAxis.MinValue = 0;

            float maxTimeValue = 0f;
            float maxMainDirectionValue = 0f;
            int remainingNumberOfSurgeries = surgeryDataList.Count;
            bool saveOverviewSurgery = false;
            graphRow += OVERVIEW_CHART_ROW_SIZE;

            foreach (SurgeryExportData surgeryData in surgeryDataList)
            {
                Surgery surgery = surgeryData.Surgery;

                graphSheet.Cells[graphRow, 1].Value = "Surgery ID: " + surgery.Id;
                graphSheet.Cells[graphRow, 1].Style.Font.Bold = true;
                graphSheet.Cells[graphRow, 1, graphRow, 41].Style.Fill.PatternType = ExcelFillStyle.Solid;
                graphSheet.Cells[graphRow, 1, graphRow, 41].Style.Fill.BackgroundColor.SetColor(Color.CornflowerBlue);

                if (surgeryData.DepthData.Any() && maxTimeValue < surgeryData.DepthData.Max(t => t.Item1))
                {
                    maxTimeValue = surgeryData.DepthData.Max(t => t.Item1);
                    depthOverviewChart.XAxis.MaxValue = maxTimeValue;
                    depthOverviewChart.XAxis.MajorUnit = Math.Round(maxTimeValue / 10.0, 2);
                    velocityOverviewChart.XAxis.MaxValue = maxTimeValue;
                    velocityOverviewChart.XAxis.MajorUnit = Math.Round(maxTimeValue / 10.0, 2);
                    mainDirectionOverviewChart.XAxis.MaxValue = maxTimeValue;
                    mainDirectionOverviewChart.XAxis.MajorUnit = Math.Round(maxTimeValue / 10.0, 2);
                }

                if (surgeryData.MainDirectionData.Any() && maxMainDirectionValue < surgeryData.MainDirectionData.Max(t => t.Item1))
                {
                    maxMainDirectionValue = surgeryData.MainDirectionData.Max(t => t.Item1);
                    deviationOverviewChart.XAxis.MaxValue = maxMainDirectionValue;
                    deviationOverviewChart.XAxis.MajorUnit = Math.Round(maxMainDirectionValue / 10.0, 2);
                }

                if (remainingNumberOfSurgeries < 6)
                    saveOverviewSurgery = true;

                ProcessSurgeryData(graphSheet, surgeryData, ref dataRow, ref graphRow,
                                   ref overviewNumberOfSurgeries, depthOverviewChart, deviationOverviewChart,
                                   velocityOverviewChart, mainDirectionOverviewChart, saveOverviewSurgery);

                remainingNumberOfSurgeries--;
            }

            if (graphSheet.Dimension != null)
                graphSheet.Cells[graphSheet.Dimension.Address].AutoFitColumns();
        }

        // =====================================================================
        //  Row / chart / image helpers
        // =====================================================================

        private static void AddSurgeryRow(ExcelWorksheet statsSheet, SurgeryExportData surgeryData,
                                          int row, List<SurgeryExportData> surgeryDataList)
        {
            Surgery surgery = surgeryData.Surgery;
            string sheetName = $"'{surgery.Username}_Data'";
            string graphName = $"'{surgery.Username}_Graphs'";

            const int FIRST_GRAPH_ROW = 23;
            const int ROWS_PER_SURGERY = 40;

            int surgeryIndex = 0;
            foreach (SurgeryExportData data in surgeryDataList)
            {
                if (data.Surgery.Username != surgery.Username) continue;
                if (data.Surgery.Id == surgery.Id) break;
                surgeryIndex++;
            }
            int targetRow = FIRST_GRAPH_ROW + ROWS_PER_SURGERY * surgeryIndex;
            string graphLink = $"#{graphName}!A{targetRow}";

            statsSheet.Cells[$"A{row}"].Hyperlink = new ExcelHyperLink($"#{sheetName}!A1", UriKind.RelativeOrAbsolute);
            statsSheet.Cells[$"A{row}"].Value = surgery.Username;
            statsSheet.Cells[$"B{row}"].Hyperlink = new ExcelHyperLink(graphLink, UriKind.RelativeOrAbsolute);
            statsSheet.Cells[$"B{row}"].Value = surgery.Id;
            statsSheet.Cells[$"C{row}"].Value = surgery.Timestamp.ToString("dd.MM.yyyy HH:mm:ss");
            statsSheet.Cells[$"D{row}"].Value = Math.Round(surgery.MaxDepthInMm, 2);
            statsSheet.Cells[$"E{row}"].Value = surgery.LLETZ;
            statsSheet.Cells[$"F{row}"].Value = TimeSpan.FromSeconds(surgery.ContactTimeInSeconds).ToString(@"hh\:mm\:ss\.ff");
            statsSheet.Cells[$"G{row}"].Value = TimeSpan.FromSeconds(surgery.SlingOnTimeInSeconds).ToString(@"hh\:mm\:ss\.ff");
            statsSheet.Cells[$"H{row}"].Value = Math.Round(surgery.VolumeInMm, 2);
            statsSheet.Cells[$"I{row}"].Value = surgeryData.FailureReasons;
        }

        private static void ProcessSurgeryData(ExcelWorksheet graphSheet, SurgeryExportData surgeryData,
                                               ref int dataRow, ref int graphRow, ref int overviewNumberOfSurgeries,
                                               ExcelChart depthOverviewChart, ExcelChart deviationOverviewChart,
                                               ExcelChart velocityOverviewChart, ExcelChart mainDirectionOverviewChart,
                                               bool saveOverviewSurgery)
        {
            AddChartToWorksheet(graphSheet, surgeryData, ref dataRow, ref graphRow,
                                ref overviewNumberOfSurgeries, depthOverviewChart, deviationOverviewChart,
                                velocityOverviewChart, mainDirectionOverviewChart, saveOverviewSurgery);
            AddImageToChart(graphSheet, surgeryData, ref graphRow);
        }

        private static void AddChartToWorksheet(ExcelWorksheet graphSheet, SurgeryExportData surgeryData,
                                                ref int dataRow, ref int graphRow, ref int overviewNumberOfSurgeries,
                                                ExcelChart depthOverviewChart, ExcelChart deviationOverviewChart,
                                                ExcelChart velocityOverviewChart, ExcelChart mainDirectionOverviewChart,
                                                bool saveOverviewSurgery)
        {
            Surgery s = surgeryData.Surgery;

            ExcelChart depthChart = InitChart(graphSheet, s, graphRow, 1, "Depth / Time", "Time [s]", "Depth [mm]");
            ExcelChart deviationChart = InitChart(graphSheet, s, graphRow, CHART_COLUMN_SIZE + 1, "Depth / Main Direction", "Main Direction [mm]", "Depth [mm]");
            ExcelChart velocityChart = InitChart(graphSheet, s, graphRow, 2 * CHART_COLUMN_SIZE + 1, "Velocity / Time", "Time [s]", "Velocity [mm/s]");
            ExcelChart mainDirectionChart = InitChart(graphSheet, s, graphRow, 3 * CHART_COLUMN_SIZE + 1, "Main Direction / Time", "Time [s]", "Main Direction [mm]");

            graphSheet.Cells[dataRow + 1, TIME_COLUMN, dataRow + 1, VELOCITY_COLUMN].Style.Fill.PatternType = ExcelFillStyle.Solid;
            graphSheet.Cells[dataRow + 1, TIME_COLUMN, dataRow + 1, VELOCITY_COLUMN].Style.Fill.BackgroundColor.SetColor(Color.CornflowerBlue);

            List<Tuple<float, float>> depthData = surgeryData.DepthData;
            List<Tuple<float, float>> velocityData = surgeryData.VelocityData;
            List<Tuple<float, float>> deviationData = surgeryData.MainDirectionData;

            if (depthData.Any())
            {
                float maxDepthTime = depthData.Max(t => t.Item1);
                depthChart.XAxis.MaxValue = maxDepthTime;
                depthChart.XAxis.MajorUnit = Math.Round(maxDepthTime / 10.0, 2);
                velocityChart.XAxis.MaxValue = maxDepthTime;
                velocityChart.XAxis.MajorUnit = Math.Round(maxDepthTime / 10.0, 2);
                mainDirectionChart.XAxis.MaxValue = maxDepthTime;
                mainDirectionChart.XAxis.MajorUnit = Math.Round(maxDepthTime / 10.0, 2);
            }
            else
            {
                depthChart.XAxis.MaxValue = 1;
                depthChart.XAxis.MajorUnit = 1;
                velocityChart.XAxis.MaxValue = 1;
                velocityChart.XAxis.MajorUnit = 1;
                mainDirectionChart.XAxis.MaxValue = 1;
                mainDirectionChart.XAxis.MajorUnit = 1;
            }

            depthChart.XAxis.MinValue = 0;
            velocityChart.XAxis.MinValue = 0;
            mainDirectionChart.XAxis.MinValue = 0;

            if (deviationData.Any())
            {
                float maxDeviation = deviationData.Max(t => t.Item1);
                deviationChart.XAxis.MaxValue = maxDeviation;
                deviationChart.XAxis.MajorUnit = Math.Round(maxDeviation / 10.0, 2);
            }
            else
            {
                deviationChart.XAxis.MaxValue = 1;
                deviationChart.XAxis.MajorUnit = 1;
            }

            deviationChart.XAxis.MinValue = 0;

            for (int i = 0; i < depthData.Count; i++)
            {
                graphSheet.Cells[dataRow + i + 1, TIME_COLUMN].Value = depthData[i].Item1;
                graphSheet.Cells[dataRow + i + 1, DEPTH_COLUMN].Value = depthData[i].Item2;
                graphSheet.Cells[dataRow + i + 1, MAIN_DIRECTION_COLUMN].Value = deviationData[i].Item1;
                graphSheet.Cells[dataRow + i + 1, VELOCITY_COLUMN].Value = velocityData[i].Item2;
            }

            int startRow = dataRow + 1;
            dataRow += depthData.Count;

            if (saveOverviewSurgery)
            {
                AddSeriesToChart(depthOverviewChart, graphSheet, startRow, dataRow, TIME_COLUMN, DEPTH_COLUMN, $"Surgery {s.Id}");
                AddSeriesToChart(deviationOverviewChart, graphSheet, startRow, dataRow, MAIN_DIRECTION_COLUMN, DEPTH_COLUMN, $"Surgery {s.Id}");
                AddSeriesToChart(velocityOverviewChart, graphSheet, startRow, dataRow, TIME_COLUMN, VELOCITY_COLUMN, $"Surgery {s.Id}");
                AddSeriesToChart(mainDirectionOverviewChart, graphSheet, startRow, dataRow, TIME_COLUMN, MAIN_DIRECTION_COLUMN, $"Surgery {s.Id}");
            }

            AddSeriesToChart(depthChart, graphSheet, startRow, dataRow, TIME_COLUMN, DEPTH_COLUMN, $"Surgery {s.Id}");
            AddSeriesToChart(deviationChart, graphSheet, startRow, dataRow, MAIN_DIRECTION_COLUMN, DEPTH_COLUMN, $"Surgery {s.Id}");
            AddSeriesToChart(velocityChart, graphSheet, startRow, dataRow, TIME_COLUMN, VELOCITY_COLUMN, $"Surgery {s.Id}");
            AddSeriesToChart(mainDirectionChart, graphSheet, startRow, dataRow, TIME_COLUMN, MAIN_DIRECTION_COLUMN, $"Surgery {s.Id}");

            graphRow += CHART_ROW_SIZE;
            overviewNumberOfSurgeries++;
        }

        private static ExcelChart InitChart(ExcelWorksheet sheet, Surgery s, int row,
            int columnOffset, string label, string xLabel, string yLabel)
        {
            string chartName = s == null
                ? label + "Overview"
                : label + "_Chart_Surgery_" + s.Id;

            ExcelChart chart = sheet.Drawings.AddChart(chartName, eChartType.XYScatterLines);
            chart.SetPosition(row, 0, columnOffset, 0);
            chart.SetSize(600, 400);
            chart.XAxis.Title.Text = xLabel;
            chart.XAxis.Format = "0.00";
            chart.YAxis.Title.Text = yLabel;
            chart.Title.Text = s != null
                ? label + " for SurgeryID: " + s.Id
                : label + " Overview of last 5 surgeries";
            chart.Font.Italic = true;

            return chart;
        }

        private static void AddSeriesToChart(ExcelChart chart, ExcelWorksheet sheet,
            int startRow, int endRow, int firstColumn, int secondColumn, string header)
        {
            ExcelChartSerie series = chart.Series.Add(
                sheet.Cells[startRow, secondColumn, endRow, secondColumn],
                sheet.Cells[startRow, firstColumn, endRow, firstColumn]);
            series.Header = header;

            if (series is not ExcelScatterChartSerie scatterSeries) return;
            scatterSeries.Marker.Size = 2;
            scatterSeries.Marker.Style = eMarkerStyle.None;
        }

        private static void AddImageToChart(ExcelWorksheet graphSheet, SurgeryExportData surgeryData,
            ref int graphRow)
        {
            const int IMAGE_WIDTH = 600;
            const double ASPECT_RATIO = 9.0 / 16.0;
            const int IMAGE_HEIGHT = (int)(IMAGE_WIDTH * ASPECT_RATIO);

            string[] imagePaths = Array.Empty<string>();
            if (!string.IsNullOrEmpty(surgeryData.ImagePath) && Directory.Exists(surgeryData.ImagePath))
                imagePaths = Directory.GetFiles(surgeryData.ImagePath, "*.png").Take(4).ToArray();

            if (imagePaths.Length == 4)
                imagePaths = new[] { imagePaths[3], imagePaths[0], imagePaths[1], imagePaths[2] };

            imagePaths = imagePaths.Take(4).ToArray();

            for (int i = 0; i < imagePaths.Length; i++)
            {
                string pictureName = $"Image_{graphRow}_{i}";
                ExcelPicture picture = graphSheet.Drawings.AddPicture(pictureName, new FileInfo(imagePaths[i]));
                int column = i * CHART_COLUMN_SIZE;
                picture.SetPosition(graphRow, 0, column + 1, 0);
                picture.SetSize(IMAGE_WIDTH, IMAGE_HEIGHT);
            }

            graphRow += IMAGE_ROW_SIZE;
        }

        // =====================================================================
        //  Cleanup
        // =====================================================================

        private static void CleanupPartialFile(string filePath)
        {
            try
            {
                if (File.Exists(filePath))
                    File.Delete(filePath);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"Could not delete partial export file: {ex.Message}");
            }
        }
    }
}
