using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using VR_Koni.UserData.Export;

namespace UserData.Export
{
    public class ExportCSV
    {
        public static bool Export(List<Surgery> surgeries, string filename)
        {
            string docPath = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);

            Dictionary<string, string> nameMap = ExportUtils.CreateEmojis(surgeries);
            string data = "username, depth, lletz, contacttime, volume\n";
            data += string.Join("\n", surgeries.Select(x => x.ToCSV(nameMap[x.Username])));

            Debug.Log(data);

            using (StreamWriter outputFile = new StreamWriter(Path.Combine(docPath, filename + ".csv")))
            {
                outputFile.Write(data);
            }
            
            return true;
        }
    }
}
