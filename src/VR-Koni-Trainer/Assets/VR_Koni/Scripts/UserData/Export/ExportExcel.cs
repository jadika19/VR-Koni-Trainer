using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Spreadsheet;

namespace VR_Koni.UserData.Export
{
    public static class ExportExcel
    {
        public static bool Export(List<Surgery> surgeries, string filename)
        {
            // Pfad zum Ordner "Surgery Data" auf dem Desktop
            string folderPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), "Surgery Data");

            // Überprüfen, ob der Ordner existiert, und falls nicht, den Ordner erstellen
            if (!Directory.Exists(folderPath))
            {
                Directory.CreateDirectory(folderPath);
            }

            // Vollständigen Dateipfad zusammensetzen
            string fileName = Path.Combine(folderPath, filename + ".xlsx");

            try
            {
                // Create a spreadsheet document by supplying the fileName.
                using SpreadsheetDocument spreadsheetDocument =
                    SpreadsheetDocument.Create(fileName, SpreadsheetDocumentType.Workbook);
                // Add a WorkbookPart to the document.
                WorkbookPart workbookPart = spreadsheetDocument.AddWorkbookPart();
                workbookPart.Workbook = new Workbook();

                // Add a WorksheetPart to the WorkbookPart.
                WorksheetPart worksheetPart = workbookPart.AddNewPart<WorksheetPart>();
                worksheetPart.Worksheet = new Worksheet(new SheetData());

                // Add Sheets to the Workbook.
                Sheets sheets = spreadsheetDocument.WorkbookPart.Workbook.AppendChild(new Sheets());

                // Append a new worksheet and associate it with the workbook.
                Sheet sheet = new()
                {
                    Id = spreadsheetDocument.WorkbookPart.GetIdOfPart(worksheetPart),
                    SheetId = 1,
                    Name = "VR Koni"
                };

                sheets.Append(sheet);
                Worksheet worksheet = new Worksheet();
                SheetData sheetData = new SheetData();

                Row row = new Row();

                row.AppendChild(AddCellWithText("username"));
                row.AppendChild(AddCellWithText("depth"));
                row.AppendChild(AddCellWithText("lletz"));
                row.AppendChild(AddCellWithText("contacttime"));
                row.AppendChild(AddCellWithText("volume"));
                row.AppendChild(AddCellWithText("operationtime"));
                row.AppendChild(AddCellWithText("operationdate"));
                row.AppendChild(AddCellWithText("numofcuts"));

                sheetData.AppendChild(row);

                Dictionary<string, string> nameMap = ExportUtils.CreateEmojis(surgeries);
                foreach (Row r in surgeries.Select(x => x.ToExcel(nameMap[x.Username])))
                {
                    sheetData.AppendChild(r);
                }

                worksheet.Append(sheetData);
                worksheetPart.Worksheet = worksheet;
                workbookPart.Workbook.Save();
            }
            catch (Exception e)
            {  Console.WriteLine("Fehler beim Erstellen oder Speichern der Excel-Datei: " + e.Message);
                return false;
            }

            return true;
        }

        public static Cell AddCellWithDate(DateTime date)
        {
            Cell cell = new()
            {
                CellValue = new CellValue(date.ToString("yyyy-MM-dd")),
                DataType = CellValues.Date
            };

            return cell;
        }

        public static Cell AddCellWithNumber(IFormattable number)
        {
            CultureInfo ci = new("en-us");
            Cell cell = new()
            {
                CellValue = new CellValue(number.ToString("F3", ci)),
                DataType = CellValues.Number
            };

            return cell;
        }

        public static Cell AddCellWithText(string text)
        {
            Cell cell = new()
            {
                DataType = CellValues.InlineString
            };

            Text t = new()
            {
                Text = text
            };

            InlineString inlineString = new InlineString();
            inlineString.AppendChild(t);

            cell.AppendChild(inlineString);

            return cell;
        }
    }
}
