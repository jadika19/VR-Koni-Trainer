using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using JetBrains.Annotations;
using OfficeOpenXml;
using OfficeOpenXml.Drawing;
using OfficeOpenXml.Drawing.Chart;
using OfficeOpenXml.Style;
using UnityEngine;
using VR_Koni.Domain;
using Color = System.Drawing.Color;

namespace VR_Koni.UserData.Export
{
    public class ExportExcel
    {
        private const int TIME_COLUMN = 42;
        private const int DEPTH_COLUMN = 43;
        private const int MAIN_DIRECTION_COLUMN = 44;
        private const int VELOCITY_COLUMN = 45;
        private const int CHART_COLUMN_SIZE = 10;
        private const int CHART_ROW_SIZE = 21;
        private const int OVERVIEW_CHART_ROW_SIZE = 22;
        private const int IMAGE_ROW_SIZE = 19;
        
        private ExcelPackage excel;
        
        /// <summary>
        /// Helper class to store surgery data with pre-resolved paths (for thread safety)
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
        
        /// Opens a folder dialog and starts the Excel export process.
        public async Task<bool> InitializeExcelExport(string targetDirectory = "")
        {
            if (string.IsNullOrEmpty(targetDirectory) || targetDirectory == "")
            {
                targetDirectory = await CustomDialogBox.OpenSaveFolderDialogAsync();
            }
            if (string.IsNullOrEmpty(targetDirectory) || targetDirectory == "")
            {
                Debug.LogWarning("Export cancelled.");
                return false;
            }

            string timestamp = DateTime.Now.ToString("dd_MM_yyyy__HH_mm_ss");
            string fileName = $"KoniExport__{timestamp}.xlsx";
            string filePath = Path.Combine(targetDirectory, fileName);

            List<Surgery> surgeries = DataManager.Instance.GetAllSurgeriesExceptAdmin();
            await CreateExcelFileForAllUsersAsync(surgeries, filePath);
            return true;
        }
        
        /// Creates an Excel file containing all user data and saves it to the given file path.
        private async Task CreateExcelFileForAllUsersAsync(List<Surgery> surgeries, string filePath)
        {
            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;

            try
            {
                // Pre-process all surgeries on the main thread to get Unity-specific data
                List<SurgeryExportData> surgeryExportData = new List<SurgeryExportData>();
                
                foreach (Surgery surgery in surgeries)
                {
                    surgeryExportData.Add(new SurgeryExportData
                    {
                        Surgery = surgery,
                        ImagePath = surgery.GetImagePath(), // Call on main thread
                        DepthData = surgery.GetDepthData(), // Call on main thread
                        VelocityData = surgery.GetVelocityData(), // Call on main thread
                        MainDirectionData = surgery.GetMainDirectionData(), // Call on main thread
                        FailureReasons = surgery.GetFailureReasons() // Call on main thread
                    });
                }

                // Run the Excel creation on a background thread
                await Task.Run(() =>
                {
                    try
                    {
                        Dictionary<string, List<SurgeryExportData>> userMapping = CreateUserMapping(surgeryExportData);

                        excel = new ExcelPackage();
                        ProcessUserData(userMapping);
                        SaveExcelFile(filePath);
                    }
                    catch (Exception innerEx)
                    {
                        throw new Exception($"Background thread error: {innerEx.Message}\n{innerEx.StackTrace}", innerEx);
                    }
                });
                
                Debug.Log($"Excel file created successfully at: {filePath}");
            }
            catch (Exception ex)
            {
                Debug.LogError($"Error creating Excel file: {ex.Message}\n{ex. StackTrace}");
            }
            finally
            {
                excel?.Dispose();
                excel = null;
            }
        }
        
        /// Creates a mapping with usernames and groups surgeries by user.
        private Dictionary<string, List<SurgeryExportData>> CreateUserMapping(List<SurgeryExportData> surgeryDataList)
        {
            Dictionary<string, List<SurgeryExportData>> userMapping = new();

            foreach (SurgeryExportData surgeryData in surgeryDataList)
            {
                Surgery surgery = surgeryData.Surgery;
                string username = surgery.Username;
                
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



        
        /// Generates data and graph worksheets for each user, including a general overview.
        private void ProcessUserData(Dictionary<string, List<SurgeryExportData>> userMapping)
        {
            GenerateStatsSheet(userMapping.SelectMany(entry => entry.Value).ToList(), "Overview");
            GenerateInformationSheet();

            // We generate a Stats and Graph Sheet for every User
            foreach (KeyValuePair<string, List<SurgeryExportData>> entry in userMapping)
            {
                GenerateStatsSheet(entry.Value, $"{entry.Key}_Data");
                GenerateGraphWorksheet(entry.Value, $"{entry.Key}_Graphs");
            }
        }
        
        /// Generates a statistics worksheet containing summary information for the given surgeries.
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
        
        
        /// Generates an informational worksheet with usage instructions and notes.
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
                "5. The Graphs table contains detailed charts for each surgery, including Depth over time, Depth over main direction, Velocity over time and main direction over time.",
                "6. This export uses the original usernames as stored in the system."
            };

            for (int i = 0; i < usageHints.Length; i++)
            {
                informationSheet.Cells[$"A{i + 3}"].Value = usageHints[i];
            }

            informationSheet.Cells[informationSheet.Dimension.Address].AutoFitColumns();
        }
        
        /// Generates a worksheet with detailed charts and optional overview charts for the surgeries.
        private void GenerateGraphWorksheet(List<SurgeryExportData> surgeryDataList, string graphSheetName)
        {
            ExcelWorksheet graphSheet = excel.Workbook.Worksheets.Add(graphSheetName);
            int dataRow = 1;
            int graphRow = 1;
            int overviewNumberOfSurgeries = 0;
            
            // Set up the header for the graph sheet
            graphSheet.Cells[1, TIME_COLUMN].Value = "Time [s]";
            graphSheet.Cells[1, TIME_COLUMN].Style.Font.Bold = true;
            graphSheet.Cells[1, DEPTH_COLUMN].Value = "Depth [mm]";
            graphSheet.Cells[1, DEPTH_COLUMN].Style.Font.Bold = true;
            graphSheet.Cells[1, MAIN_DIRECTION_COLUMN].Value = "Main Direction [mm]";
            graphSheet.Cells[1, MAIN_DIRECTION_COLUMN].Style.Font.Bold = true;
            graphSheet.Cells[1, VELOCITY_COLUMN].Value = "Velocity [mm/s]";
            graphSheet.Cells[1, VELOCITY_COLUMN].Style.Font.Bold = true;
            
            // Initialize the overview charts
            ExcelChart depthOverviewChart = InitChart(graphSheet, null, graphRow, 1, "Depth / Time", "Time [s]", "Depth [mm]");
            ExcelChart deviationOverviewChart = InitChart(graphSheet, null, graphRow, CHART_COLUMN_SIZE + 1, "Depth / Main Direction", "Main Direction [mm]", "Depth [mm]");
            ExcelChart velocityOverviewChart = InitChart(graphSheet, null, graphRow, 2 * CHART_COLUMN_SIZE + 1, "Velocity / Time", "Time [s]", "Velocity [mm/s]");
            ExcelChart mainDirectionOverviewChart = InitChart(graphSheet, null, graphRow, 3 * CHART_COLUMN_SIZE + 1, "Main Direction / Time", "Time [s]", "Main Direction [mm]");
            
            // Adjust the chart settings to ensure they fit the data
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
                
                // Add the surgery ID for the surgery charts and set the background color to make it stand out
                graphSheet.Cells[graphRow, 1].Value = "Surgery ID: " + surgery.Id;
                graphSheet.Cells[graphRow, 1].Style.Font.Bold = true;
                graphSheet.Cells[graphRow, 1, graphRow, 41].Style.Fill.PatternType = ExcelFillStyle.Solid;
                graphSheet.Cells[graphRow, 1, graphRow, 41].Style.Fill.BackgroundColor.SetColor(Color.CornflowerBlue);
                
                // Set the x-Axis max values for the overview charts based on the current surgery data
                if (maxTimeValue < surgeryData.DepthData.Max(t => t.Item1))
                {
                    maxTimeValue = surgeryData.DepthData.Max(t => t.Item1);
                    depthOverviewChart.XAxis.MaxValue = maxTimeValue;
                    depthOverviewChart.XAxis.MajorUnit = Math.Round(maxTimeValue / 10.0, 2);
                    velocityOverviewChart.XAxis.MaxValue = maxTimeValue;
                    velocityOverviewChart.XAxis.MajorUnit = Math.Round(maxTimeValue / 10.0, 2);
                    mainDirectionOverviewChart.XAxis.MaxValue = maxTimeValue;
                    mainDirectionOverviewChart.XAxis.MajorUnit = Math.Round(maxTimeValue / 10.0, 2);
                }
                if (maxMainDirectionValue < surgeryData.MainDirectionData.Max(t => t.Item1))
                {
                    maxMainDirectionValue = surgeryData.MainDirectionData.Max(t => t.Item1);
                    deviationOverviewChart.XAxis.MaxValue = maxMainDirectionValue;
                    deviationOverviewChart.XAxis.MajorUnit = Math.Round(maxMainDirectionValue / 10.0, 2);
                }
                // make sure only the last 5 surgeries are saved in the overview charts
                if(remainingNumberOfSurgeries < 6)
                    saveOverviewSurgery = true;
                
                // Fill the Overview Charts and create the charts and images for the current surgery
                ProcessSurgeryData(graphSheet, surgeryData, ref dataRow, ref graphRow, ref overviewNumberOfSurgeries, depthOverviewChart, deviationOverviewChart, velocityOverviewChart, mainDirectionOverviewChart, saveOverviewSurgery);
                
                remainingNumberOfSurgeries --;
            }

            graphSheet.Cells[graphSheet.Dimension?.Address].AutoFitColumns();
        }

        /// Adds a row to the statistics sheet for a given surgery, including hyperlinks to graphs.
        private void AddSurgeryRow(ExcelWorksheet statsSheet, SurgeryExportData surgeryData, int row, List<SurgeryExportData> surgeryDataList)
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
                if (data.Surgery.Id == surgery.Id)
                    break;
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

        /// Processes a single surgery's data and adds it to the graph sheet, including overview charts if needed.
        private void ProcessSurgeryData(ExcelWorksheet graphSheet, SurgeryExportData surgeryData, ref int dataRow,
                                               ref int graphRow, ref int overviewNumberOfSurgeries, ExcelChart depthOverviewChart, ExcelChart deviationOverviewChart, ExcelChart velocityOverviewChart, ExcelChart mainDirectionOverviewChart, bool saveOverviewSurgery)
        {
            AddChartToWorksheet(graphSheet, surgeryData, ref dataRow, ref graphRow, ref overviewNumberOfSurgeries, depthOverviewChart, deviationOverviewChart, velocityOverviewChart, mainDirectionOverviewChart, saveOverviewSurgery);
            AddImageToChart(graphSheet, surgeryData, ref graphRow);
        }
        
        /// Creates individual charts for a single surgery and adds corresponding data and series.
        private void AddChartToWorksheet(ExcelWorksheet graphSheet, SurgeryExportData surgeryData, ref int dataRow, ref int graphRow, ref int overviewNumberOfSurgeries, ExcelChart depthOverviewChart, ExcelChart deviationOverviewChart, ExcelChart velocityOverviewChart, ExcelChart mainDirectionOverviewChart, bool saveOverviewSurgery)
        {
            Surgery s = surgeryData.Surgery;
            
            // Initialize the charts for the current surgery
            ExcelChart depthChart = InitChart(graphSheet, s, graphRow, 1, "Depth / Time", "Time [s]", "Depth [mm]");
            ExcelChart deviationChart = InitChart(graphSheet, s, graphRow, CHART_COLUMN_SIZE + 1, "Depth / Main Direction", "Main Direction [mm]", "Depth [mm]");
            ExcelChart velocityChart = InitChart(graphSheet, s, graphRow, 2 * CHART_COLUMN_SIZE + 1, "Velocity / Time", "Time [s]", "Velocity [mm/s]");
            ExcelChart mainDirectionChart = InitChart(graphSheet, s, graphRow, 3 * CHART_COLUMN_SIZE + 1, "Main Direction / Time", "Time [s]", "Main Direction [mm]");
            
            // Mark the first row of the surgery data with a blue background
            graphSheet.Cells[dataRow + 1, TIME_COLUMN, dataRow + 1, VELOCITY_COLUMN].Style.Fill.PatternType = ExcelFillStyle.Solid;
            graphSheet.Cells[dataRow + 1, TIME_COLUMN, dataRow + 1, VELOCITY_COLUMN].Style.Fill.BackgroundColor.SetColor(Color.CornflowerBlue);

            List<Tuple<float, float>> depthData = surgeryData.DepthData;
            List<Tuple<float, float>> velocityData = surgeryData.VelocityData;
            List<Tuple<float, float>> deviationData = surgeryData.MainDirectionData;
            
            // Set x-axis values for the charts
            depthChart.XAxis.MaxValue = depthData.Max(t => t.Item1);
            depthChart.XAxis.MinValue = 0;
            depthChart.XAxis.MajorUnit = Math.Round(depthData.Max(t => t.Item1) / 10.0, 2);
            deviationChart.XAxis.MaxValue = deviationData.Max(t => t.Item1);
            deviationChart.XAxis.MinValue = 0;
            deviationChart.XAxis.MajorUnit = Math.Round(deviationData.Max(t => t.Item1) / 10.0, 2);
            velocityChart.XAxis.MaxValue = depthData.Max(t => t.Item1);
            velocityChart.XAxis.MinValue = 0;
            velocityChart.XAxis.MajorUnit = Math.Round(depthData.Max(t => t.Item1) / 10.0, 2);
            mainDirectionChart.XAxis.MaxValue = depthData.Max(t => t.Item1);
            mainDirectionChart.XAxis.MinValue = 0;
            mainDirectionChart.XAxis.MajorUnit = Math.Round(depthData.Max(t => t.Item1) / 10.0, 2);
            
            // Add the data to the graph sheet
            for (int i = 0; i < depthData.Count; i++)
            {
                graphSheet.Cells[dataRow + i + 1, TIME_COLUMN].Value = depthData[i].Item1; // time
                graphSheet.Cells[dataRow + i + 1, DEPTH_COLUMN].Value = depthData[i].Item2; // Depth
                graphSheet.Cells[dataRow + i + 1, MAIN_DIRECTION_COLUMN].Value = deviationData[i].Item1; // main direction
                graphSheet.Cells[dataRow + i + 1, VELOCITY_COLUMN].Value = velocityData[i].Item2; // Velocity
            }
            
            
            int startRow = dataRow + 1;
            dataRow += depthData.Count;
            
            // Add the series to the overview charts for the current surgery if we are in the last 5 surgeries of the user
            if (saveOverviewSurgery)
            {
                AddSeriesToChart(depthOverviewChart, graphSheet, startRow, dataRow, TIME_COLUMN, DEPTH_COLUMN, $"Surgery {s.Id}");
                AddSeriesToChart(deviationOverviewChart, graphSheet, startRow, dataRow, MAIN_DIRECTION_COLUMN, DEPTH_COLUMN, $"Surgery {s.Id}");
                AddSeriesToChart(velocityOverviewChart, graphSheet, startRow, dataRow, TIME_COLUMN, VELOCITY_COLUMN, $"Surgery {s.Id}");
                AddSeriesToChart(mainDirectionOverviewChart, graphSheet, startRow, dataRow, TIME_COLUMN, MAIN_DIRECTION_COLUMN, $"Surgery {s.Id}");
            }
            // Add the series to the charts for the current surgery
            AddSeriesToChart(depthChart, graphSheet, startRow, dataRow,TIME_COLUMN, DEPTH_COLUMN, $"Surgery {s.Id}");
            AddSeriesToChart(deviationChart, graphSheet, startRow, dataRow, MAIN_DIRECTION_COLUMN, DEPTH_COLUMN, $"Surgery {s.Id}");
            AddSeriesToChart(velocityChart, graphSheet, startRow, dataRow, TIME_COLUMN, VELOCITY_COLUMN,$"Surgery {s.Id}");
            AddSeriesToChart(mainDirectionChart, graphSheet, startRow, dataRow, TIME_COLUMN, MAIN_DIRECTION_COLUMN, $"Surgery {s.Id}");
            
            
            graphRow += CHART_ROW_SIZE;
            overviewNumberOfSurgeries++;
        }
        
        /// Initializes an XY scatter chart with titles, Position, and formatting.
        private ExcelChart InitChart(ExcelWorksheet sheet, [CanBeNull] Surgery s, int row, int columnOffset, string label, string xLabel, string yLabel)
        {
            ExcelChart chart = s == null ? sheet.Drawings.AddChart(label + "Overview", eChartType.XYScatterLines) : sheet.Drawings.AddChart(label + "_Chart_Surgery_" + s.Id, eChartType.XYScatterLines);

            chart.SetPosition(row, 0, columnOffset, 0);
            chart.SetSize(600, 400);

            chart.XAxis.Title.Text = xLabel;
            chart.XAxis.Format = "0.00";
            chart.YAxis.Title.Text = yLabel;
            if (s != null) chart.Title.Text = label + " for SurgeryID: " + s.Id;
            else chart.Title.Text = label + " Overview of last 5 surgeries";
            chart.Font.Italic = true;

            return chart;
        }

        /// Adds a data series to the specified chart using a given range of cells.
        private void AddSeriesToChart(ExcelChart chart, ExcelWorksheet sheet, int startRow, int endRow, int firstColumn, int secondColumn, string header)
        {
            ExcelChartSerie series = chart.Series.Add(
                                                      sheet.Cells[startRow, secondColumn, endRow, secondColumn],
                                                      sheet.Cells[startRow, firstColumn, endRow, firstColumn]
                                                     );
            series.Header = header;
            if (series is ExcelScatterChartSerie scatterSeries)
            {
                scatterSeries.Marker.Size = 2;
                scatterSeries.Marker.Style = eMarkerStyle.None;
            }
        }
        
        /// Adds up to four images from a surgery to the graph sheet in a horizontal layout.
        private void AddImageToChart(ExcelWorksheet graphSheet, SurgeryExportData surgeryData, ref int graphRow)
        {
            const int IMAGE_WIDTH = 600;
            const double ASPECT_RATIO = 9.0 / 16.0;
            int imageHeight = (int)(IMAGE_WIDTH * ASPECT_RATIO);
            
            string[] imagePaths = Array.Empty<string>();
            if (!string.IsNullOrEmpty(surgeryData.ImagePath) && Directory.Exists(surgeryData.ImagePath))
            {
                imagePaths = Directory.GetFiles(surgeryData.ImagePath, "*.png").Take(4).ToArray();
            }


            // We want to display the images in a specific order, so we order them here.
            if (imagePaths.Length == 4)
                imagePaths = new[] { imagePaths[3], imagePaths[0], imagePaths[1], imagePaths[2] };
            
            
            imagePaths = imagePaths.Take(4).ToArray();

            for (int i = 0; i < imagePaths.Length; i++)
            {
                string imagePath = imagePaths[i];
                string pictureName = $"Image_{graphRow}_{i}";
                ExcelPicture picture = graphSheet.Drawings.AddPicture(pictureName, new FileInfo(imagePath));
                int column = i * CHART_COLUMN_SIZE;
                picture.SetPosition(graphRow, 0, column + 1, 0);
                picture.SetSize(IMAGE_WIDTH, imageHeight);
            }

            graphRow += IMAGE_ROW_SIZE;
        }

        /// Saves the Excel file to the given path and logs a confirmation message.
        private void SaveExcelFile(string filePath)
        {
            excel.SaveAs(new FileInfo(filePath));
        }
    }
}
