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

        private float rotateX = 20;
        private float rotateY = -30;
        private float zoom = -200;
        private Point lastMousePos;
        private bool rotating = false;
        private bool panning = false;
        private float panX = 0, panY = 0;

        public Form1()
        {
            InitializeComponent();
            this.Load += Form1_Load;

        }

        private void openGCodeToolStripMenuItem_Click(object sender, EventArgs e)
        {
            if (openFileDialog1.ShowDialog() == DialogResult.OK)
            {
                gcodeLines = GCodeParser.Parse(openFileDialog1.FileName);
                glControl1.Invalidate();
            }
        }

        private void exitToolStripMenuItem_Click(object sender, EventArgs e)
        {
            Close();
        }

        private void glControl1_Paint(object sender, PaintEventArgs e)
        {
            GL.Clear(ClearBufferMask.ColorBufferBit | ClearBufferMask.DepthBufferBit);

            Matrix4 projection = Matrix4.CreatePerspectiveFieldOfView(MathHelper.PiOver4,
                (float)glControl1.Width / glControl1.Height, 1.0f, 10000.0f);
            GL.MatrixMode(MatrixMode.Projection);
            GL.LoadMatrix(ref projection);

            Matrix4 modelview = Matrix4.Identity;
            modelview *= Matrix4.CreateTranslation(panX, panY, zoom);
            modelview *= Matrix4.CreateRotationX(MathHelper.DegreesToRadians(rotateX));
            modelview *= Matrix4.CreateRotationY(MathHelper.DegreesToRadians(rotateY));
            GL.MatrixMode(MatrixMode.Modelview);
            GL.LoadMatrix(ref modelview);

            DrawGroundPlane();
            DrawAxes();
            DrawGCode();

            glControl1.SwapBuffers();
        }

        private void DrawGCode()
        {
            foreach (var line in gcodeLines)
            {
                if (line.IsRapid)
                    GL.Color3(Color.Red);
                else if (line.IsLinear)
                    GL.Color3(Color.Green);
                else
                    GL.Color3(Color.Gray);

                GL.Begin(PrimitiveType.Lines);
                GL.Vertex3(line.Start);
                GL.Vertex3(line.End);
                GL.End();
            }
        }

        private void DrawGroundPlane()
        {
            GL.Color3(Color.DarkGray);
            GL.Begin(PrimitiveType.Lines);
            for (int i = -500; i <= 500; i += 50)
            {
                GL.Vertex3(i, 0, -500);
                GL.Vertex3(i, 0, 500);

                GL.Vertex3(-500, 0, i);
                GL.Vertex3(500, 0, i);
            }
            GL.End();
        }

        private void DrawAxes()
        {
            GL.Begin(PrimitiveType.Lines);

            // X Axis - Red
            GL.Color3(Color.Red);
            GL.Vertex3(0, 0, 0);
            GL.Vertex3(100, 0, 0);

            // Y Axis - Green
            GL.Color3(Color.Green);
            GL.Vertex3(0, 0, 0);
            GL.Vertex3(0, 100, 0);

            // Z Axis - Blue
            GL.Color3(Color.Blue);
            GL.Vertex3(0, 0, 0);
            GL.Vertex3(0, 0, 100);

            GL.End();
        }

        private void GlControl1_Resize(object sender, EventArgs e)
        {
            GL.Viewport(0, 0, glControl1.Width, glControl1.Height);
            glControl1.Invalidate();
        }

        private void GlControl1_MouseDown(object sender, MouseEventArgs e)
        {
            lastMousePos = e.Location;
            if (e.Button == MouseButtons.Left) rotating = true;
            if (e.Button == MouseButtons.Right) panning = true;
        }

        private void GlControl1_MouseUp(object sender, MouseEventArgs e)
        {
            rotating = false;
            panning = false;
        }

        private void GlControl1_MouseMove(object sender, MouseEventArgs e)
        {
            var dx = e.X - lastMousePos.X;
            var dy = e.Y - lastMousePos.Y;

            if (rotating)
            {
                rotateY += dx * 1.2f; // Faster rotation
                rotateX += dy * 1.2f;
                glControl1.Invalidate();
            }

            if (panning)
            {
                panX += dx * 2.0f; // Faster pan
                panY -= dy * 2.0f;
                glControl1.Invalidate();
            }

            lastMousePos = e.Location;
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            glControl1.MakeCurrent();
            GL.ClearColor(Color.Black);
            GL.Enable(EnableCap.DepthTest);
            GL.LineWidth(2.0f);

            glControl1.MouseDown += GlControl1_MouseDown;
            glControl1.MouseUp += GlControl1_MouseUp;
            glControl1.MouseMove += GlControl1_MouseMove;
            glControl1.MouseWheel += GlControl1_MouseWheel;
            glControl1.Resize += GlControl1_Resize;
        }

        private void GlControl1_MouseWheel(object sender, MouseEventArgs e)
        {
            zoom += e.Delta * 0.1f; // Slower zoom
            glControl1.Invalidate();
        }
    }
}
