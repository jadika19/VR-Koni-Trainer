using System;
using System.Collections.Generic;
using System.Linq;
using MathNet.Numerics.Random;

namespace VR_Koni.UserData.Export
{
    public static class ExportUtils
    {
        /// <summary>
        /// Obfuscates Usernames using emojis and an increasing index.
        /// Emojis are only used, if the Username is longer than 2 characters.
        /// </summary>
        /// <param name="surgeries">A list of surgeries which needs to be obfuscated.</param>
        /// <returns>Dictionary that maps username to obfuscated username.</returns>
        public static Dictionary<string,string> CreateEmojis(List<Surgery> surgeries) {
            string[] animals = { //? should this ideally be named 動物?
                "🐉", "🐱", "🐳", "🦀", "🦖", "🦋", "🐛", "🐜",
                "🐝", "🐢", "🐶", "🦎", "🐍", "🦈", "🐚", "🦭",
                "🦜", "🐧", "🦉", "🐦", "🐙", "🦗", "🐞", "🐻",
            };

            string[] fruits = {
                "🌸", "💮", "🪷", "🏵️", "🌵", "🪻", "🌺", "🏝️",
                "🗻", "🫛", "🍒", "🥥", "🥝", "🫐", "🍈", "🍍",
                "🍊", "🫑", "🌽", "🥕", "🍏", "🌶️", "🍇", "🥑",
            };

            Dictionary<string, string> nameMap = new();
            int counter = 0;
            Random rand = new Random();

            foreach(string n in surgeries.Select(x => x.Username).Distinct()) {
                int first = (n.Length >= 2 ? n[0] : rand.Next()) % animals.Length;
                int secnd = (n.Length >= 2 ? n[0] : rand.Next()) % fruits.Length;
                nameMap.Add(n, fruits[first] + animals[secnd] + "#" + ++counter);
            }

            return nameMap;
        }
    }
}
