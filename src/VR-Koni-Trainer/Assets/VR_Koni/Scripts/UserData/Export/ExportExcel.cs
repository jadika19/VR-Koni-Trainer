using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using JetBrains.Annotations;
using OfficeOpenXml;
using OfficeOpenXml.Drawing;
using OfficeOpenXml.Drawing.Chart;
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

            return fruits[username[0] % animals.Length] + animals[username[1] % fruits.Length] + '#' +
                   ++obfuscateCounter;
        }
        
        private static void ProcessUserData(ExcelPackage excel, Dictionary<string, List<Surgery>> userMapping)
        {
            generateStatsSheet(excel, userMapping.SelectMany(entry => entry.Value).ToList(), "Overview");
            generateInformationSheet(excel);

            foreach (KeyValuePair<string, List<Surgery>> entry in userMapping)
            {
                generateStatsSheet(excel, entry.Value, $"{entry.Key}_DataStatistics");
                GenerateGraphWorksheet(excel, entry.Value, $"{entry.Key}_Graphs");
            }
        }
        
        private static void generateStatsSheet(ExcelPackage excel, List<Surgery> surgeries, string worksheetName)
        {
            ExcelWorksheet statsSheet = excel.Workbook.Worksheets.Add(worksheetName);

            statsSheet.Cells["A1"].Value = "SurgeryID";
            statsSheet.Cells["A1"].Style.Font.Bold = true;

            statsSheet.Cells["B1"].Value = "Username";
            statsSheet.Cells["B1"].Style.Font.Bold = true;

            statsSheet.Cells["C1"].Value = "Operation Date";
            statsSheet.Cells["C1"].Style.Font.Bold = true;

            statsSheet.Cells["D1"].Value = "Depth [mm]";
            statsSheet.Cells["D1"].Style.Font.Bold = true;

            statsSheet.Cells["E1"].Value = "LLETZ";
            statsSheet.Cells["E1"].Style.Font.Bold = true;

            statsSheet.Cells["F1"].Value = "Contact Time [hh:mm:ss]";
            statsSheet.Cells["F1"].Style.Font.Bold = true;

            statsSheet.Cells["G1"].Value = "Operation Time [hh:mm:ss]";
            statsSheet.Cells["G1"].Style.Font.Bold = true;

            statsSheet.Cells["H1"].Value = "Mass Volume [mm³]";
            statsSheet.Cells["H1"].Style.Font.Bold = true;


            for (int i = 0; i < surgeries.Count; i++)
            {
                AddSurgeryRow(statsSheet, surgeries[i], i + 2);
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
                "2. This Excel document contains data on operations.",
                "3. The data is organized in different spreadsheets, 2 for each user.",
                "4. Hyperlinks in the Overview sheet provide direct access to detailed charts for each surgery or user.",
                "5. To ensure data protection, all usernames have been obfuscated."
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
            graphSheet.Cells[1, 32].Value = "Time [s]";
            graphSheet.Cells[1, 32].Style.Font.Bold = true;
            graphSheet.Cells[1, 33].Value = "Depth [mm]";
            graphSheet.Cells[1, 33].Style.Font.Bold = true;
            
            ExcelChart depthOverviewChart = InitChart(graphSheet, null, graphRow, 1, "Depth");
            ExcelChart deviationOverviewChart = InitChart(graphSheet, null, graphRow, 11, "Deviation");
            ExcelChart velocityOverviewChart = InitChart(graphSheet, null, graphRow, 21, "Velocity");
            graphRow += 21;

            foreach (Surgery surgery in surgeries)
            {
                ProcessSurgeryData(graphSheet, surgery, ref dataRow, ref graphRow, depthOverviewChart, deviationOverviewChart, velocityOverviewChart);
                dataRow += 2;
                graphRow += 21;
            }

            graphSheet.Cells[graphSheet.Dimension?.Address].AutoFitColumns();
        }

        private static void AddSurgeryRow(ExcelWorksheet statsSheet, Surgery surgery, int row)
        {
            string sheetName = $"'{surgery.Username}_DataStatistics'";
            statsSheet.Cells[$"A{row}"].Hyperlink = new ExcelHyperLink($"#{sheetName}!A1", UriKind.RelativeOrAbsolute);
            statsSheet.Cells[$"A{row}"].Value = surgery.Id;
            statsSheet.Cells[$"B{row}"].Hyperlink = new ExcelHyperLink($"#{sheetName}!A1", UriKind.RelativeOrAbsolute);
            statsSheet.Cells[$"B{row}"].Value = surgery.Username;
            statsSheet.Cells[$"C{row}"].Value = surgery.Timestamp.ToString("dd.MM.yyyy HH:mm:ss");
            statsSheet.Cells[$"D{row}"].Value = Math.Round(surgery.MaxDepthInMM, 2);
            statsSheet.Cells[$"E{row}"].Value = surgery.LLETZ;
            statsSheet.Cells[$"F{row}"].Value = TimeSpan.FromSeconds(surgery.ContactTime).ToString(@"hh\:mm\:ss");
            statsSheet.Cells[$"G{row}"].Value = TimeSpan.FromSeconds(surgery.SlingOnTime).ToString(@"hh\:mm\:ss");
            statsSheet.Cells[$"H{row}"].Value = Math.Round(surgery.VolumeInMM, 2);
        }

        private static void ProcessSurgeryData(ExcelWorksheet graphSheet, Surgery surgery, ref int dataRow,
                                               ref int graphRow, ExcelChart depthOverviewChart, ExcelChart deviationOverviewChart, ExcelChart velocityOverviewChart)
        {
            AddChartToWorksheet(graphSheet, surgery, ref dataRow, ref graphRow, depthOverviewChart, deviationOverviewChart, velocityOverviewChart);
            //AddImageToChart(graphSheet, surgery, ref graphRow);
        }

        
        private static void AddChartToWorksheet(ExcelWorksheet graphSheet, Surgery s, ref int dataRow, ref int graphRow, ExcelChart depthOverviewChart, ExcelChart deviationOverviewChart, ExcelChart velocityOverviewChart)
        {
            ExcelChart depthChart = InitChart(graphSheet, s, graphRow, 1, "Depth");
            ExcelChart deviationChart = InitChart(graphSheet, s, graphRow, 11, "Deviation");
            ExcelChart velocityChart = InitChart(graphSheet, s, graphRow, 21, "Velocity");

            int startRow = dataRow + 1;

            foreach (Tuple<float, float> t in s.getDepthData().Where((item, index) => index % 3 == 0))
            {
                graphSheet.Cells[++dataRow, 32].Value = t.Item1;
                graphSheet.Cells[dataRow, 33].Value = t.Item2;
            }

            
            AddSeriesToChart(depthChart, graphSheet, startRow, dataRow, $"Surgery {s.Id}");
            AddSeriesToChart(deviationChart, graphSheet, startRow, dataRow, $"Surgery {s.Id}");
            AddSeriesToChart(velocityChart, graphSheet, startRow, dataRow, $"Surgery {s.Id}");
            AddSeriesToChart(depthOverviewChart, graphSheet, startRow, dataRow, $"Surgery {s.Id}");
            AddSeriesToChart(deviationOverviewChart, graphSheet, startRow, dataRow, $"Surgery {s.Id}");
            AddSeriesToChart(velocityOverviewChart, graphSheet, startRow, dataRow, $"Surgery {s.Id}");

            graphRow += 21;
        }
        
        private static ExcelChart InitChart(ExcelWorksheet sheet, [CanBeNull] Surgery s, int row, int columnOffset, string label)
        {
            ExcelChart chart = s == null ? sheet.Drawings.AddChart(label + "Overview", eChartType.Line) : sheet.Drawings.AddChart(label + "_Chart_Surgery_" + s.Id, eChartType.Line);

            chart.SetPosition(row, 0, columnOffset, 0);
            chart.SetSize(600, 400);

            chart.XAxis.Title.Text = "Time(seconds)";
            chart.XAxis.Format = "0.00";
            chart.YAxis.Title.Text = "Depth(mm)";
            if (s != null) chart.Title.Text = label + " v/s Time for SurgeryID: " + s.Id;
            else chart.Title.Text = label + " Overview";
            chart.Font.Italic = true;
            chart.XAxis.LabelPosition = eTickLabelPosition.Low;
            chart.XAxis.MajorUnit = 5;

            return chart;
        }

        private static void AddSeriesToChart(ExcelChart chart, ExcelWorksheet sheet, int startRow, int endRow, string header)
        {
            ExcelChartSerie series = chart.Series.Add(
                                                      sheet.Cells[startRow, 33, endRow, 33],
                                                      sheet.Cells[startRow, 32, endRow, 32]
                                                     );
            series.Header = header;
        }

        private static void AddImageToChart(ExcelWorksheet graphSheet, Surgery surgery, ref int graphRow)
        {
            const int IMAGE_WIDTH = 400;
            const int IMAGE_HEIGHT = 400;
            const int COLUMN_INCREMENT = 7;

            string path = surgery.GetImagePath();
            string[] imagePaths =
            {
                Path.Combine(path, "testImage1.png"), Path.Combine(path, "testImage2.png"),
                Path.Combine(path, "testImage3.png"), Path.Combine(path, "testImage4.png")
            };

            for (int i = 0; i < imagePaths.Length; i++)
            {
                string imagePath = imagePaths[i];

                ExcelPicture picture = graphSheet.Drawings.AddPicture(imagePath, new FileInfo(imagePath));

                int column = i * COLUMN_INCREMENT;
                picture.SetPosition(graphRow, 0, column + 2, 0);
                picture.SetSize(IMAGE_WIDTH, IMAGE_HEIGHT);
            }

            graphRow++;
        }

        private static void SaveExcelFile(ExcelPackage excel, string filePath)
        {
            excel.SaveAs(new FileInfo(filePath));
            Debug.Log($"Excel file created successfully at: {filePath}");
        }
    }
}
