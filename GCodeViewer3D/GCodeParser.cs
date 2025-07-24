using OpenTK;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;

namespace GCodeViewer3D
{
    public static class GCodeParser
    {
        public static List<GCodeLine> Parse(string filePath)
        {
            var lines = new List<GCodeLine>();

            Vector3 currentXY = Vector3.Zero;
            Vector2 currentUV = Vector2.Zero;
            float currentZ = 0;

            foreach (var rawLine in File.ReadLines(filePath))
            {
                var clean = rawLine.Trim().Split(';')[0];
                if (string.IsNullOrWhiteSpace(clean)) continue;

                string command = null;
                float x = currentXY.X, y = currentXY.Y, z = currentZ;
                float u = 0, v = 0;
                float i = 0, j = 0;

                var matches = Regex.Matches(clean, @"([A-Z])([-+]?[0-9]*\.?[0-9]+)");
                foreach (Match match in matches)
                {
                    string code = match.Groups[1].Value;
                    float value = float.Parse(match.Groups[2].Value, CultureInfo.InvariantCulture);

                    switch (code)
                    {
                        case "G":
                            command = "G" + value.ToString("0");
                            break;
                        case "X": x = value; break;
                        case "Y": y = value; break;
                        case "Z": z = value; break;
                        case "U": u = value; break;
                        case "V": v = value; break;
                        case "I": i = value; break;
                        case "J": j = value; break;
                    }
                }

                if (command == "G0" || command == "G1" || command == "G2" || command == "G3")
                {
                    var endXY = new Vector3(x, y, 0);
                    var endUV = new Vector2(x + u, y + v);

                    lines.Add(new GCodeLine
                    {
                        Command = command,
                        StartXY = currentXY,
                        EndXY = endXY,
                        StartUV = currentUV,
                        EndUV = endUV,
                        Z = z,
                        I = i,
                        J = j
                    });

                    currentXY = endXY;
                    currentUV = endUV;
                    currentZ = z;
                }
            }

            return lines;
        }
    }
}
