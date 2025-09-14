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
        
        /// Opens a folder dialog and starts the Excel export process.
        public async Task<bool> InitializeExcelExport()
        {
            string targetDirectory = await CustomDialogBox.OpenSaveFolderDialogAsync();
            if (string.IsNullOrEmpty(targetDirectory) || targetDirectory == "")
            {
                Debug.LogWarning("Export cancelled.");
                return false;
            }

            string timestamp = DateTime.Now.ToString("dd_MM_yyyy__HH_mm_ss");
            string fileName = $"KoniExport__{timestamp}.xlsx";
            string filePath = Path.Combine(targetDirectory, fileName);

            List<Surgery> surgeries = DataManager.Instance.GetAllSurgeriesExceptAdmin();
            CreateExcelFileForAllUsers(surgeries, filePath);
            return true;
        }
        
        /// Creates an Excel file containing all user data and saves it to the given file path.
        private void CreateExcelFileForAllUsers(List<Surgery> surgeries, string filePath)
        {
            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;

            try
            {
                Dictionary<string, List<Surgery>> userMapping = CreateUserMapping(surgeries);

                excel = new ExcelPackage();
                ProcessUserData(userMapping);
                SaveExcelFile(filePath);
            }
            catch (Exception ex)
            {
                Debug.LogError($"Error creating Excel file: {ex.Message}");
            }
            finally
            {
                excel?.Dispose();
                excel = null;
            }
        }
        
        /// Creates a mapping to obfuscate usernames and groups surgeries by user.
        private Dictionary<string, List<Surgery>> CreateUserMapping(List<Surgery> surgeries)
        {
            Dictionary<string, string> obfuscateMapping = surgeries
                                                          .Select(s => s.Username)
                                                          .Distinct()
                                                          .Select((username, index) => new KeyValuePair<string, string>(username, $"User #{index + 1}"))
                                                          .ToDictionary(pair => pair.Key, pair => pair.Value);
            
            Dictionary<string, List<Surgery>> userMapping = new Dictionary<string, List<Surgery>>();

            foreach (Surgery surgery in surgeries)
            {
                string obfuscatedUsername = obfuscateMapping[surgery.Username];
                surgery.Username = obfuscatedUsername;

                if (!userMapping.TryGetValue(obfuscatedUsername, out List<Surgery> list))
                {
                    list = new List<Surgery>();
                    userMapping[obfuscatedUsername] = list;
                }
                
                list.Add(surgery);
            }
            
            return userMapping;
        }
        
        /// Generates data and graph worksheets for each user, including a general overview.
        private void ProcessUserData(Dictionary<string, List<Surgery>> userMapping)
        {
            GenerateStatsSheet( userMapping.SelectMany(entry => entry.Value).ToList(), "Overview");
            GenerateInformationSheet();

            // We generate a Stats and Graph Sheet for every User
            foreach (KeyValuePair<string, List<Surgery>> entry in userMapping)
            {
                GenerateStatsSheet( entry.Value, $"{entry.Key}_Data");
                GenerateGraphWorksheet(entry.Value, $"{entry.Key}_Graphs");
            }
        }
        
        /// Generates a statistics worksheet containing summary information for the given surgeries.
        private void GenerateStatsSheet(List<Surgery> surgeries, string worksheetName)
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

            for (int i = 0; i < surgeries.Count; i++)
            {
                AddSurgeryRow(statsSheet, surgeries[i], i + 2, surgeries);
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
                "5. The Graphs table contains detailed charts for each surgery, including depth over time, depth over main direction, velocity over time and main direction over time.",
                "6. To ensure data protection, all usernames have been obfuscated."
            };

            for (int i = 0; i < usageHints.Length; i++)
            {
                informationSheet.Cells[$"A{i + 3}"].Value = usageHints[i];
            }

            informationSheet.Cells[informationSheet.Dimension.Address].AutoFitColumns();
        }
        
        /// Generates a worksheet with detailed charts and optional overview charts for the surgeries.
        private void GenerateGraphWorksheet(List<Surgery> surgeries, string graphSheetName)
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
            int remainingNumberOfSurgeries = surgeries.Count;
            bool saveOverviewSurgery = false;
            graphRow += OVERVIEW_CHART_ROW_SIZE;
            
            foreach (Surgery surgery in surgeries)
            {
                // Add the surgery ID for the surgery charts and set the background color to make it stand out
                graphSheet.Cells[graphRow, 1].Value = "Surgery ID: " + surgery.Id;
                graphSheet.Cells[graphRow, 1].Style.Font.Bold = true;
                graphSheet.Cells[graphRow, 1, graphRow, 41].Style.Fill.PatternType = ExcelFillStyle.Solid;
                graphSheet.Cells[graphRow, 1, graphRow, 41].Style.Fill.BackgroundColor.SetColor(Color.CornflowerBlue);
                
                // Set the x-Axis max values for the overview charts based on the current surgery data
                if (maxTimeValue < surgery.GetDepthData().Max(t => t.Item1))
                {
                    maxTimeValue = surgery.GetDepthData().Max(t => t.Item1);
                    depthOverviewChart.XAxis.MaxValue = maxTimeValue;
                    depthOverviewChart.XAxis.MajorUnit = Math.Round(maxTimeValue / 10.0, 2);
                    velocityOverviewChart.XAxis.MaxValue = maxTimeValue;
                    velocityOverviewChart.XAxis.MajorUnit = Math.Round(maxTimeValue / 10.0, 2);
                    mainDirectionOverviewChart.XAxis.MaxValue = maxTimeValue;
                    mainDirectionOverviewChart.XAxis.MajorUnit = Math.Round(maxTimeValue / 10.0, 2);
                }
                if (maxMainDirectionValue < surgery.GetMainDirectionData().Max(t => t.Item1))
                {
                    maxMainDirectionValue = surgery.GetMainDirectionData().Max(t => t.Item1);
                    deviationOverviewChart.XAxis.MaxValue = maxMainDirectionValue;
                    deviationOverviewChart.XAxis.MajorUnit = Math.Round(maxMainDirectionValue / 10.0, 2);
                }
                // make sure only the last 5 surgeries are saved in the overview charts
                if(remainingNumberOfSurgeries < 6)
                    saveOverviewSurgery = true;
                
                // Fill the Overview Charts and create the charts and images for the current surgery
                ProcessSurgeryData(graphSheet, surgery, ref dataRow, ref graphRow, ref overviewNumberOfSurgeries, depthOverviewChart, deviationOverviewChart, velocityOverviewChart, mainDirectionOverviewChart, saveOverviewSurgery);
                
                remainingNumberOfSurgeries --;
            }

            graphSheet.Cells[graphSheet.Dimension?.Address].AutoFitColumns();
        }

        /// Adds a row to the statistics sheet for a given surgery, including hyperlinks to graphs.
        private void AddSurgeryRow(ExcelWorksheet statsSheet, Surgery surgery, int row, List<Surgery> surgeries)
        {
            string sheetName = $"'{surgery.Username}_Data'";
            string graphName = $"'{surgery.Username}_Graphs'";
            
            const int FIRST_GRAPH_ROW = 23;
            const int ROWS_PER_SURGERY = 40;

            int surgeryIndex = 0;      
            foreach (Surgery t in surgeries)
            {
                if (t.Username != surgery.Username) continue;
                if (t.Id == surgery.Id)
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
            statsSheet.Cells[$"D{row}"].Value = Math.Round(surgery.MaxDepthInMM, 2);
            statsSheet.Cells[$"E{row}"].Value = surgery.LLETZ;
            statsSheet.Cells[$"F{row}"].Value = TimeSpan.FromSeconds(surgery.ContactTimeInSeconds).ToString(@"hh\:mm\:ss\.ff");
            statsSheet.Cells[$"G{row}"].Value = TimeSpan.FromSeconds(surgery.SlingOnTimeInSeconds).ToString(@"hh\:mm\:ss\.ff");
            statsSheet.Cells[$"H{row}"].Value = Math.Round(surgery.VolumeInMM, 2);
            statsSheet.Cells[$"I{row}"].Value = surgery.GetFailureReasons();
        }

        /// Processes a single surgery's data and adds it to the graph sheet, including overview charts if needed.
        private void ProcessSurgeryData(ExcelWorksheet graphSheet, Surgery surgery, ref int dataRow,
                                               ref int graphRow, ref int overviewNumberOfSurgeries, ExcelChart depthOverviewChart, ExcelChart deviationOverviewChart, ExcelChart velocityOverviewChart, ExcelChart mainDirectionOverviewChart, bool saveOverviewSurgery)
        {
            AddChartToWorksheet(graphSheet, surgery, ref dataRow, ref graphRow, ref overviewNumberOfSurgeries, depthOverviewChart, deviationOverviewChart, velocityOverviewChart, mainDirectionOverviewChart, saveOverviewSurgery);
            AddImageToChart(graphSheet, surgery, ref graphRow);
        }
        
        /// Creates individual charts for a single surgery and adds corresponding data and series.
        private void AddChartToWorksheet(ExcelWorksheet graphSheet, Surgery s, ref int dataRow, ref int graphRow, ref int overviewNumberOfSurgeries, ExcelChart depthOverviewChart, ExcelChart deviationOverviewChart, ExcelChart velocityOverviewChart, ExcelChart mainDirectionOverviewChart, bool saveOverviewSurgery)
        {
            // Initialize the charts for the current surgery
            ExcelChart depthChart = InitChart(graphSheet, s, graphRow, 1, "Depth / Time", "Time [s]", "Depth [mm]");
            ExcelChart deviationChart = InitChart(graphSheet, s, graphRow, CHART_COLUMN_SIZE + 1, "Depth / Main Direction", "Main Direction [mm]", "Depth [mm]");
            ExcelChart velocityChart = InitChart(graphSheet, s, graphRow, 2 * CHART_COLUMN_SIZE + 1, "Velocity / Time", "Time [s]", "Velocity [mm/s]");
            ExcelChart mainDirectionChart = InitChart(graphSheet, s, graphRow, 3 * CHART_COLUMN_SIZE + 1, "Main Direction / Time", "Time [s]", "Main Direction [mm]");
            
            // Mark the first row of the surgery data with a blue background
            graphSheet.Cells[dataRow + 1, TIME_COLUMN, dataRow + 1, VELOCITY_COLUMN].Style.Fill.PatternType = ExcelFillStyle.Solid;
            graphSheet.Cells[dataRow + 1, TIME_COLUMN, dataRow + 1, VELOCITY_COLUMN].Style.Fill.BackgroundColor.SetColor(Color.CornflowerBlue);

            List<Tuple<float, float>> depthData = s.GetDepthData();
            List<Tuple<float, float>> velocityData = s.GetVelocityData();
            List<Tuple<float, float>> deviationData = s.GetMainDirectionData();
            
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
                graphSheet.Cells[dataRow + i + 1, DEPTH_COLUMN].Value = depthData[i].Item2; // depth
                graphSheet.Cells[dataRow + i + 1, MAIN_DIRECTION_COLUMN].Value = deviationData[i].Item1; // main direction
                graphSheet.Cells[dataRow + i + 1, VELOCITY_COLUMN].Value = velocityData[i].Item2; // velocity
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
        
        /// Initializes an XY scatter chart with titles, position, and formatting.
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
        private void AddImageToChart(ExcelWorksheet graphSheet, Surgery surgery, ref int graphRow)
        {
            const int IMAGE_WIDTH = 600;
            const double ASPECT_RATIO = 9.0 / 16.0;
            int imageHeight = (int)(IMAGE_WIDTH * ASPECT_RATIO);
            
            string[] imagePaths = Directory.GetFiles(surgery.GetImagePath(), "*.png").Take(4).ToArray();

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
            Debug.Log($"Excel file created successfully at: {filePath}");
        }
    }
}
