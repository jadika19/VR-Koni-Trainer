using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Spreadsheet;
using UnityEngine;
using VR_Koni.UserData.Export;

namespace UserData
{
    public class ExportExcel
    {
        public static bool Export(List<Surgery> surgeries, string filename)
        {
            string fileName = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), filename + ".xlsx");
            
            // Create a spreadsheet document by supplying the fileName. 
            using (SpreadsheetDocument spreadsheetDocument = SpreadsheetDocument.  
                       Create(fileName, SpreadsheetDocumentType.Workbook))
            {
                // Add a WorkbookPart to the document.  
                WorkbookPart workbookpart = spreadsheetDocument.AddWorkbookPart();  
                workbookpart.Workbook = new Workbook();  

                // Add a WorksheetPart to the WorkbookPart.  
                WorksheetPart worksheetPart = workbookpart.AddNewPart<WorksheetPart>();  
                worksheetPart.Worksheet = new Worksheet(new SheetData());  

                // Add Sheets to the Workbook.  
                Sheets sheets = spreadsheetDocument.WorkbookPart.Workbook.AppendChild<Sheets>(new Sheets());  

                // Append a new worksheet and associate it with the workbook.  
                Sheet sheet = new Sheet()  
                {  
                    Id = spreadsheetDocument.WorkbookPart.  
                                             GetIdOfPart(worksheetPart),  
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
            
                var nameMap = ExportUtils.CreateEmojis(surgeries);
                var rows = surgeries.Select(x => x.ToExcel(nameMap[x.Username]));
                foreach (var r in rows)
                {
                    sheetData.AppendChild(r);
                }
            
                worksheet.Append(sheetData);  
                worksheetPart.Worksheet = worksheet;  
                workbookpart.Workbook.Save(); 
            }

            return true;
        }
        
        public static Cell AddCellWithNumber(IFormattable number)
        {
            CultureInfo ci = new CultureInfo("en-us");
            Cell cell = new Cell();
            
            cell.CellValue = new CellValue(number.ToString("F3", ci));
            cell.DataType = CellValues.Number;
            cell.DataType = new EnumValue<CellValues>(CellValues.Number);

            return cell;
        }
        
        public static Cell AddCellWithText(string text)
        {
            Cell cell = new Cell();
            cell.DataType = CellValues.InlineString;

            InlineString inlineString = new InlineString();
            Text t = new Text();
            t.Text = text;
            inlineString.AppendChild(t);

            cell.AppendChild(inlineString);

            return cell;
        }
    }
}
