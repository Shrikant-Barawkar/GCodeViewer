using OpenTK;
using OpenTK.Graphics.OpenGL;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace GCodeViewer3D
{
    public partial class Form1 : Form
    {
        private List<GCodeLine> gcodeLines = new List<GCodeLine>();

        private float rotateX = 0, rotateY = 0, zoom = -200;
        private Point lastMouse;
        private float panX = 0, panY = 0;
        private bool rotating, panning;

        public Form1()
        {
            InitializeComponent();
            this.Load += Form1_Load;

        }
        private Vector3 modelCenter = Vector3.Zero;
        private float modelScale = 1.0f;

        private void CalculateModelBounds()
        {
            if (gcodeLines.Count == 0) return;

            float minX = float.MaxValue, minY = float.MaxValue, minZ = float.MaxValue;
            float maxX = float.MinValue, maxY = float.MinValue, maxZ = float.MinValue;

            foreach (var line in gcodeLines)
            {
                Vector3[] points = new[] { line.StartXY, line.EndXY };
                foreach (var p in points)
                {
                    minX = Math.Min(minX, p.X);
                    minY = Math.Min(minY, p.Y);
                    minZ = Math.Min(minZ, p.Z);
                    maxX = Math.Max(maxX, p.X);
                    maxY = Math.Max(maxY, p.Y);
                    maxZ = Math.Max(maxZ, p.Z);
                }
            }

            modelCenter = new Vector3(
                (minX + maxX) / 2,
                (minY + maxY) / 2,
                (minZ + maxZ) / 2
            );

            float dx = maxX - minX;
            float dy = maxY - minY;
            float dz = maxZ - minZ;

            float maxDim = Math.Max(dx, Math.Max(dy, dz));
            modelScale = 200.0f / maxDim; // Scale model to fit ~200 units in view
        }

        private void openGCodeToolStripMenuItem_Click(object sender, EventArgs e)
        {
            if (openFileDialog1.ShowDialog() == DialogResult.OK)
            {
                gcodeLines = GCodeParser.Parse(openFileDialog1.FileName);
                //ComputeModelBounds(); // << Auto center and zoom
                glControl1.Invalidate();
            }
        }


        private void exitToolStripMenuItem_Click(object sender, EventArgs e) => Close();

        private void GlControl_Paint(object sender, PaintEventArgs e)
        {
            GL.Clear(ClearBufferMask.ColorBufferBit | ClearBufferMask.DepthBufferBit);

            Matrix4 projection = Matrix4.CreatePerspectiveFieldOfView(
                MathHelper.PiOver4,
                (float)glControl1.Width / glControl1.Height,
                1.0f, 10000.0f);
            GL.MatrixMode(MatrixMode.Projection);
            GL.LoadMatrix(ref projection);

            Matrix4 modelview = Matrix4.Identity;

            modelview *= Matrix4.CreateTranslation(-modelCenter); // Move model to origin
            modelview *= Matrix4.CreateScale(modelScale);         // Scale model uniformly
            modelview *= Matrix4.CreateRotationX(MathHelper.DegreesToRadians(rotateX));
            modelview *= Matrix4.CreateRotationY(MathHelper.DegreesToRadians(rotateY));
            modelview *= Matrix4.CreateTranslation(panX, panY, zoom); // View control

            GL.MatrixMode(MatrixMode.Modelview);
            GL.LoadMatrix(ref modelview);

            DrawGrid();
            DrawAxes();
            DrawUVAxes();
            DrawGCode();

            glControl1.SwapBuffers();
        }

        private void DrawGCode()
        {
            foreach (var line in gcodeLines)
            {
                // Draw XY movement (bottom plane)
                if (line.IsRapid)
                    GL.Color3(Color.Red);
                else if (line.IsLinear)
                    GL.Color3(Color.Green);
                else if (line.IsArcCW || line.IsArcCCW)
                    GL.Color3(Color.Orange);

                if (line.IsArcCW || line.IsArcCCW)
                {
                    // Draw arc on XY plane
                    DrawArc(line.StartXY, line.EndXY, line.I, line.J, line.IsArcCW, line.Z);
                }
                else
                {
                    GL.Begin(PrimitiveType.Lines);
                    GL.Vertex3(line.StartXY);
                    GL.Vertex3(line.EndXY);
                    GL.End();
                }

                // Draw taper line connecting XY and UV planes at Z height
                if (line.Z > 0)
                {
                    GL.Color3(Color.Blue); // connection line for taper

                    GL.Begin(PrimitiveType.Lines);
                    GL.Vertex3(line.StartXY);
                    GL.Vertex3(new Vector3(line.StartUV.X, line.StartUV.Y, line.Z));
                    GL.Vertex3(line.EndXY);
                    GL.Vertex3(new Vector3(line.EndUV.X, line.EndUV.Y, line.Z));
                    GL.End();

                    // Draw UV movement (top plane)
                    if (line.IsLinear || line.IsRapid)
                    {
                        GL.Color3(Color.Gray); // UV plane line
                        GL.Begin(PrimitiveType.Lines);
                        GL.Vertex3(new Vector3(line.StartUV.X, line.StartUV.Y, line.Z));
                        GL.Vertex3(new Vector3(line.EndUV.X, line.EndUV.Y, line.Z));
                        GL.End();
                    }
                }
            }
        }
        //private void ComputeModelBounds()
        //{
        //    List<Vector3> points = new List<Vector3>();
        //    if (gcodeLines.Count == 0) return;

        //    float minX = float.MaxValue, minY = float.MaxValue, minZ = float.MaxValue;
        //    float maxX = float.MinValue, maxY = float.MinValue, maxZ = float.MinValue;

        //    foreach (var line in gcodeLines)
        //    {
        //        //Vector3[] points = { line.StartXY, line.EndXY, line.StartUV, line.EndUV };
        //        GL.Vertex3(line.StartUV.X, line.StartUV.Y, line.Z);
        //        GL.Vertex3(line.EndUV.X, line.EndUV.Y, line.Z);
        //        foreach (var pt in points)
        //        {
        //            if (pt.X < minX) minX = pt.X;
        //            if (pt.Y < minY) minY = pt.Y;
        //            if (pt.Z < minZ) minZ = pt.Z;

        //            if (pt.X > maxX) maxX = pt.X;
        //            if (pt.Y > maxY) maxY = pt.Y;
        //            if (pt.Z > maxZ) maxZ = pt.Z;
        //        }
        //    }

        //    modelMin = new Vector3(minX, minY, minZ);
        //    modelMax = new Vector3(maxX, maxY, maxZ);
        //    modelCenter = (modelMin + modelMax) * 0.5f;

        //    // Adjust view to center
        //    panX = -modelCenter.X;
        //    panY = -modelCenter.Y;

        //    float modelSize = Math.Max(maxX - minX, Math.Max(maxY - minY, maxZ - minZ));
        //    zoom = -modelSize * 2; // Distance based on size
        //}

        void DrawArc(Vector3 start, Vector3 end, float i, float j, bool clockwise, float z)
        {
            const int segments = 50;

            float cx = start.X + i;
            float cy = start.Y + j;
            float radius = (float)Math.Sqrt(i * i + j * j);

            float startAngle = (float)Math.Atan2(start.Y - cy, start.X - cx);
            float endAngle = (float)Math.Atan2(end.Y - cy, end.X - cx);

            if (clockwise && endAngle > startAngle)
                endAngle -= 2 * (float)Math.PI;
            else if (!clockwise && endAngle < startAngle)
                endAngle += 2 * (float)Math.PI;

            GL.Begin(PrimitiveType.LineStrip);
            for (int s = 0; s <= segments; s++)
            {
                float t = (float)s / segments;
                float angle = startAngle + t * (endAngle - startAngle);
                float x = cx + radius * (float)Math.Cos(angle);
                float y = cy + radius * (float)Math.Sin(angle);
                GL.Vertex3(x, y, z); // use Z for elevation
            }
            GL.End();
        }

        private void DrawUVAxes()
        {
            GL.Begin(PrimitiveType.Lines);

            // U axis (mapped to X)
            GL.Color3(Color.Blue);
            GL.Vertex3(0, 0, 0);
            GL.Vertex3(100, 0, 0); // Adjust length as needed

            // V axis (mapped to Y)
            GL.Color3(Color.Orange);
            GL.Vertex3(0, 0, 0);
            GL.Vertex3(0, 100, 0); // Adjust length as needed

            GL.End();
        }
        private void DrawGrid()
        {
            GL.Color3(Color.FromArgb(50, 50, 50));
            GL.Begin(PrimitiveType.Lines);
            for (int i = -100; i <= 100; i += 10)
            {
                GL.Vertex3(i, -100, 0); GL.Vertex3(i, 100, 0); // vertical
                GL.Vertex3(-100, i, 0); GL.Vertex3(100, i, 0); // horizontal
            }
            GL.End();

            GL.Color3(Color.FromArgb(50,50,50));
            GL.Begin(PrimitiveType.Lines);
            for (int i = -50; i <= 50; i += 10)
            {
                GL.Vertex3(i, -50, 50); GL.Vertex3(i, 50, 50); // vertical
                GL.Vertex3(-50, i, 50); GL.Vertex3(50, i, 50); // horizontal
            }
            GL.End();
        }

        private void DrawAxes()
        {
            GL.Begin(PrimitiveType.Lines);

            // X axis
            GL.Color3(Color.Red);
            GL.Vertex3(0, 0, 0); GL.Vertex3(50, 0, 0);

            // Y axis
            GL.Color3(Color.Green);
            GL.Vertex3(0, 0, 0); GL.Vertex3(0, 50, 0);

            // Z axis
            GL.Color3(Color.Blue);
            GL.Vertex3(0, 0, 0); GL.Vertex3(0, 0, 50);

            GL.End();
        }

        private void GlControl_Resize(object sender, EventArgs e)
        {
            GL.Viewport(0, 0, glControl1.Width, glControl1.Height);
            glControl1.Invalidate();
        }

        private void Form1_Load(object sender, EventArgs e)
        {

            glControl1.MakeCurrent();
            GL.ClearColor(Color.Black);
            GL.Enable(EnableCap.DepthTest);

            glControl1.MouseDown += GlControl_MouseDown;
            glControl1.MouseUp += GlControl_MouseUp;
            glControl1.MouseMove += GlControl_MouseMove;
            glControl1.MouseWheel += GlControl_MouseWheel;
            glControl1.Paint += GlControl_Paint;
            glControl1.Resize += GlControl_Resize;
        }

        private void GlControl_MouseDown(object sender, MouseEventArgs e)
        {
            lastMouse = e.Location;
            if (e.Button == MouseButtons.Left) rotating = true;
            if (e.Button == MouseButtons.Right) panning = true;
        }

        private void glControl1_Load(object sender, EventArgs e)
        {

        }

        private void GlControl_MouseUp(object sender, MouseEventArgs e)
        {
            rotating = false;
            panning = false;
        }

        private void GlControl_MouseMove(object sender, MouseEventArgs e)
        {
            int dx = e.X - lastMouse.X;
            int dy = e.Y - lastMouse.Y;

            if (rotating)
            {
                rotateY -= dx * 0.5f;
                rotateX -= dy * 0.5f;
            }
            else if (panning)
            {
                panX += dx * 0.5f;
                panY -= dy * 0.5f;
            }

            lastMouse = e.Location;
            glControl1.Invalidate();
        }
        private float Clamp(float value, float min, float max)
        {
            return Math.Max(min, Math.Min(max, value));
        }
        private void GlControl_MouseWheel(object sender, MouseEventArgs e)
        {
            float zoomStep = 10f;
            zoom += e.Delta > 0 ? zoomStep : -zoomStep;
            zoom = Clamp(zoom, -5000, -10); // Prevent extreme zoom in/out
            glControl1.Invalidate();
        }
    }
}
