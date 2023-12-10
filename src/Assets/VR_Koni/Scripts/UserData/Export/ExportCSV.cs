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
            string[] emojiAnimal = {
                "🐉", "🐱", "🐳", "🦀", "🦖", "🦋", "🐛", "🐜",
                "🐝", "🐢", "🐶", "🦎", "🐍", "🦈", "🐚", "🦭",
                "🦜", "🐧", "🦉", "🐦", "🐙", "🐙", "🦗", "🐞",
            };

            string[] emojiPlant = {
                "🌸", "💮", "🪷", "🏵️", "🌵", "🪻", "🌺", "🏝️",
                "🗻", "🫛", "🍒", "🥥", "🥝", "🫐", "🍈", "🍍",
                "🍊", "🫑", "🌽", "🥕", "🍏", "🌶️", "🍇", "🥑",
            };

            
            System.Random random = new System.Random();
            List<int> choices = new ();
            Dictionary<string, string> nameMap = new Dictionary<string, string>();

            foreach(var n in surgeries.Select(x => x.Username).Distinct().ToList())
            {
                int animal, plant;
                do
                {
                    animal = random.Next(0, 24);
                    plant = random.Next(0, 24);
                } while (choices.Contains(animal + plant * 2));
                choices.Add(animal + plant * 2);
                
                nameMap.Add(n, emojiPlant[plant] + emojiAnimal[animal]);
            }


            string docPath = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);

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
