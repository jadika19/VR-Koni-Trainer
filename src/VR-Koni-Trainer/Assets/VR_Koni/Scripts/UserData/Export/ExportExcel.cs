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

namespace VR_Koni.UserData.Export
{
    public static class ExportExcel
    {
        private static int obfuscateCounter = 0;
        
        public static async Task InitializeExcelExport()
        {
            string targetDirectory = await CustomDialogBox.OpenSaveFolderDialogAsync();
            if (string.IsNullOrEmpty(targetDirectory))
            {
                Debug.Log("Export cancelled.");
                return;
            }

            string timestamp = DateTime.Now.ToString("dd_MM_yyyy__HH_mm_ss");
            string fileName = $"KoniExport__{timestamp}.xlsx";
            string filePath = Path.Combine(targetDirectory, fileName);

            List<Surgery> surgeries = DataManager.Instance.GetAllSurgeries();
            CreateExcelFileForAllUsers(surgeries, filePath);
        }
        
        private static void CreateExcelFileForAllUsers(List<Surgery> surgeries, string filePath)
        {
            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;

            try
            {
                Dictionary<string, List<Surgery>> userMapping = CreateUserMapping(surgeries);

                using ExcelPackage excel = new();
                ProcessUserData(excel, userMapping);
                SaveExcelFile(excel, filePath);
            }
            catch (Exception ex)
            {
                Debug.LogError($"Error creating Excel file: {ex.Message}");
            }
        }
        
        private static Dictionary<string, List<Surgery>> CreateUserMapping(List<Surgery> surgeries)
        {
            Dictionary<string, string> obfuscateMapping = surgeries
                                                          .Select(x => x.Username)
                                                          .Distinct()
                                                          .ToDictionary(x => x, x => obfuscate(x));

            Dictionary<string, List<Surgery>> userMapping = new();

            foreach (Surgery surgery in surgeries)
            {
                string obfuscatedUsername = obfuscateMapping[surgery.Username];

                if (!userMapping.ContainsKey(obfuscatedUsername))
                {
                    userMapping[obfuscatedUsername] = new List<Surgery>();
                }

                surgery.Username =
                    obfuscatedUsername; // Obfuscate the Username in the surgery object because it's used later
                userMapping[obfuscatedUsername].Add(surgery);
            }

            return userMapping;
        }
        
        private static string obfuscate(string username)
        {
            string[] animals =
            {
                "🐉", "🐱", "🐳", "🦀", "🦖", "🦋", "🐛", "🐜", "🐝", "🐢", "🐶", "🦎", "🐍", "🦈", "🐚", "🦭", "🦜",
                "🐧", "🦉", "🐦", "🐙", "🦗", "🐞", "🐻",
            };

            string[] fruits =
            {
                "🌸", "💮", "🪷", "🏵️", "🌵", "🪻", "🌺", "🏝️", "🗻", "🫛", "🍒", "🥥", "🥝", "🫐", "🍈", "🍍", "🍊",
                "🫑", "🌽", "🥕", "🍏", "🌶️", "🍇", "🥑",
            };

            return "User #" + ++obfuscateCounter;
        }
        
        private static void ProcessUserData(ExcelPackage excel, Dictionary<string, List<Surgery>> userMapping)
        {
            generateStatsSheet(excel, userMapping.SelectMany(entry => entry.Value).ToList(), "Overview");
            generateInformationSheet(excel);

            foreach (KeyValuePair<string, List<Surgery>> entry in userMapping)
            {
                generateStatsSheet(excel, entry.Value, $"{entry.Key}_Data");
                GenerateGraphWorksheet(excel, entry.Value, $"{entry.Key}_Graphs");
            }
        }
        
        private static void generateStatsSheet(ExcelPackage excel, List<Surgery> surgeries, string worksheetName)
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
        
        private static void generateInformationSheet(ExcelPackage excel)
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
        
        private static void GenerateGraphWorksheet(ExcelPackage excel, List<Surgery> surgeries, string graphSheetName)
        {
            // TODO: Adapt the content
            ExcelWorksheet graphSheet = excel.Workbook.Worksheets.Add(graphSheetName);
            int dataRow = 1;
            int graphRow = 1;
            int overviewNumberOfSurgeries = 0;
            graphSheet.Cells[1, 42].Value = "Time [s]";
            graphSheet.Cells[1, 42].Style.Font.Bold = true;
            graphSheet.Cells[1, 43].Value = "Depth [mm]";
            graphSheet.Cells[1, 43].Style.Font.Bold = true;
            graphSheet.Cells[1, 44].Value = "Main Direction [mm]";
            graphSheet.Cells[1, 44].Style.Font.Bold = true;
            graphSheet.Cells[1, 45].Value = "Velocity [mm/s]";
            graphSheet.Cells[1, 45].Style.Font.Bold = true;
            
            ExcelChart depthOverviewChart = InitChart(graphSheet, null, graphRow, 1, "Depth / Time", "Time [s]", "Depth [mm]");
            ExcelChart deviationOverviewChart = InitChart(graphSheet, null, graphRow, 11, "Depth / Main Direction", "Main Direction [mm]", "Depth [mm]");
            ExcelChart velocityOverviewChart = InitChart(graphSheet, null, graphRow, 21, "Velocity / Time", "Time [s]", "Velocity [mm/s]");
            ExcelChart mainDirectionOverviewChart = InitChart(graphSheet, null, graphRow, 31, "Main Direction / Time", "Time [s]", "Main Direction [mm]");
            
            float maxTimeValue = 0f;
            float maxMainDirectionValue = 0f;
            depthOverviewChart.XAxis.MinValue = 0;
            deviationOverviewChart.XAxis.MinValue = 0;
            velocityOverviewChart.XAxis.MinValue = 0;
            mainDirectionOverviewChart.XAxis.MinValue = 0;
            graphRow += 22;
            int numberOfSurgeries = surgeries.Count;
            bool saveOverviewSurgery = false;
            
            foreach (Surgery surgery in surgeries)
            {
                graphSheet.Cells[graphRow, 1].Value = "Surgery ID: " + surgery.Id;
                graphSheet.Cells[graphRow, 1].Style.Font.Bold = true;
                graphSheet.Cells[graphRow, 1, graphRow, 41].Style.Fill.PatternType = ExcelFillStyle.Solid;
                graphSheet.Cells[graphRow, 1, graphRow, 41].Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.CornflowerBlue);
                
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
                if(numberOfSurgeries < 6)
                {
                    saveOverviewSurgery = true;
                }
                ProcessSurgeryData(graphSheet, surgery, ref dataRow, ref graphRow, ref overviewNumberOfSurgeries, depthOverviewChart, deviationOverviewChart, velocityOverviewChart, mainDirectionOverviewChart, saveOverviewSurgery);
                graphRow += 18;
                
                numberOfSurgeries --;
            }

            graphSheet.Cells[graphSheet.Dimension?.Address].AutoFitColumns();
        }

        private static void AddSurgeryRow(ExcelWorksheet statsSheet, Surgery surgery, int row, List<Surgery> surgeries)
        {
            string sheetName = $"'{surgery.Username}_Data'";
            string graphName = $"'{surgery.Username}_Graphs'";
            
            const int firstGraphRow = 23;
            const int rowsPerSurgery = 40;

            int surgeryIndex = 0;      
            foreach (Surgery t in surgeries)
            {
                if (t.Username != surgery.Username) continue;
                if (t.Id == surgery.Id)
                    break;
                surgeryIndex++;
            }
            int targetRow = firstGraphRow + rowsPerSurgery * surgeryIndex;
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

        private static void ProcessSurgeryData(ExcelWorksheet graphSheet, Surgery surgery, ref int dataRow,
                                               ref int graphRow, ref int overviewNumberOfSurgeries, ExcelChart depthOverviewChart, ExcelChart deviationOverviewChart, ExcelChart velocityOverviewChart, ExcelChart mainDirectionOverviewChart, bool saveOverviewSurgery)
        {
            AddChartToWorksheet(graphSheet, surgery, ref dataRow, ref graphRow, ref overviewNumberOfSurgeries, depthOverviewChart, deviationOverviewChart, velocityOverviewChart, mainDirectionOverviewChart, saveOverviewSurgery);
            AddImageToChart(graphSheet, surgery, ref graphRow);
        }

        
        private static void AddChartToWorksheet(ExcelWorksheet graphSheet, Surgery s, ref int dataRow, ref int graphRow, ref int overviewNumberOfSurgeries, ExcelChart depthOverviewChart, ExcelChart deviationOverviewChart, ExcelChart velocityOverviewChart, ExcelChart mainDirectionOverviewChart, bool saveOverviewSurgery)
        {
            ExcelChart depthChart = InitChart(graphSheet, s, graphRow, 1, "Depth / Time", "Time [s]", "Depth [mm]");
            ExcelChart deviationChart = InitChart(graphSheet, s, graphRow, 11, "Depth / Main Direction", "Main Direction [mm]", "Depth [mm]");
            ExcelChart velocityChart = InitChart(graphSheet, s, graphRow, 21, "Velocity / Time", "Time [s]", "Velocity [mm/s]");
            ExcelChart mainDirectionChart = InitChart(graphSheet, s, graphRow, 31, "Main Direction / Time", "Time [s]", "Main Direction [mm]");

            int startRow = dataRow + 1;

            graphSheet.Cells[dataRow + 1, 42, dataRow + 1, 45].Style.Fill.PatternType = ExcelFillStyle.Solid;
            graphSheet.Cells[dataRow + 1, 42, dataRow + 1, 45].Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.CornflowerBlue);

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

            for (int i = 0; i < depthData.Count; i++)
            {
                graphSheet.Cells[dataRow + i + 1, 42].Value = depthData[i].Item1; // time
                graphSheet.Cells[dataRow + i + 1, 43].Value = depthData[i].Item2; // depth
                graphSheet.Cells[dataRow + i + 1, 44].Value = deviationData[i].Item1; // main direction
                graphSheet.Cells[dataRow + i + 1, 45].Value = velocityData[i].Item2; // velocity
            }
            dataRow += depthData.Count;
            
            

            if (saveOverviewSurgery)
            {
                AddSeriesToChart(depthOverviewChart, graphSheet, startRow, dataRow, 42, 43, $"Surgery {s.Id}");
                AddSeriesToChart(deviationOverviewChart, graphSheet, startRow, dataRow, 44, 43, $"Surgery {s.Id}");
                AddSeriesToChart(velocityOverviewChart, graphSheet, startRow, dataRow, 42, 45, $"Surgery {s.Id}");
                AddSeriesToChart(mainDirectionOverviewChart, graphSheet, startRow, dataRow, 42, 44, $"Surgery {s.Id}");
            }

            AddSeriesToChart(depthChart, graphSheet, startRow, dataRow,42, 43, $"Surgery {s.Id}");
            AddSeriesToChart(deviationChart, graphSheet, startRow, dataRow, 44, 43, $"Surgery {s.Id}");
            AddSeriesToChart(velocityChart, graphSheet, startRow, dataRow, 42, 45,$"Surgery {s.Id}");
            AddSeriesToChart(mainDirectionChart, graphSheet, startRow, dataRow, 42, 44, $"Surgery {s.Id}");

            graphRow += 21;
            overviewNumberOfSurgeries++;
        }
        
        private static ExcelChart InitChart(ExcelWorksheet sheet, [CanBeNull] Surgery s, int row, int columnOffset, string label, string xLabel, string yLabel)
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

        private static void AddSeriesToChart(ExcelChart chart, ExcelWorksheet sheet, int startRow, int endRow, int firstColumn, int secondColumn, string header)
        {
            ExcelChartSerie series = chart.Series.Add(
                                                      sheet.Cells[startRow, secondColumn, endRow, secondColumn],
                                                      sheet.Cells[startRow, firstColumn, endRow, firstColumn]
                                                     );
            series.Header = header;
            var scatterSeries = series as ExcelScatterChartSerie;
            if (scatterSeries != null)
            {
                scatterSeries.Marker.Size = 2;
                scatterSeries.Marker.Style = eMarkerStyle.None;
            }
        }
        
        
        private static void AddImageToChart(ExcelWorksheet graphSheet, Surgery surgery, ref int graphRow)
        {
            const int IMAGE_WIDTH = 600;
            const double ASPECT_RATIO = 9.0 / 16.0;
            int imageHeight = (int)(IMAGE_WIDTH * ASPECT_RATIO);
            const int COLUMN_INCREMENT = 10;

            string path = surgery.GetImagePath();
            
            string[] imagePaths = Directory.GetFiles(path, "*.png").Take(4).ToArray();

            // We want to display the images in a specific order, so we order them here.
            if (imagePaths.Length == 4)
            {
                imagePaths = new[] { imagePaths[3], imagePaths[0], imagePaths[1], imagePaths[2] };
            }
            
            imagePaths = imagePaths.Take(4).ToArray();

            for (int i = 0; i < imagePaths.Length; i++)
            {
                string imagePath = imagePaths[i];
                string pictureName = $"Image_{graphRow}_{i}";
                ExcelPicture picture = graphSheet.Drawings.AddPicture(pictureName, new FileInfo(imagePath));
                int column = i * COLUMN_INCREMENT;
                picture.SetPosition(graphRow, 0, column + 1, 0);
                picture.SetSize(IMAGE_WIDTH, imageHeight);
            }

            graphRow++;
        }

        private static void SaveExcelFile(ExcelPackage excel, string filePath)
        {
            excel.SaveAs(new FileInfo(filePath));
            Debug.Log($"Excel file created successfully at: {filePath}");
            obfuscateCounter = 0;
        }
    }
}
