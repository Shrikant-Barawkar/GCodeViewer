using OpenTK;

namespace GCodeViewer3D
{
    public class GCodeLine
    {
        public string Command { get; set; }

        // XY plane (bottom)
        public Vector3 StartXY { get; set; }
        public Vector3 EndXY { get; set; }

        // UV plane (top) - U/V offsets added to XY
        public Vector2 StartUV { get; set; }
        public Vector2 EndUV { get; set; }

        // Z height
        public float Z { get; set; }

        // Arc offset center
        public float I { get; set; }
        public float J { get; set; }

        public bool IsRapid => Command == "G0";
        public bool IsLinear => Command == "G1";
        public bool IsArcCW => Command == "G2";
        public bool IsArcCCW => Command == "G3";
    }
}
