using System.Collections.Generic;
using OpenTK;
using OpenTK.Graphics.OpenGL;
using OpenTK.Platform.Windows;
using OpenTK.Graphics;
using OpenTK.Input;
using System;
namespace GCodeViewer3D
{
    public class GCodeViewer
    {
        private GLControl glControl;
        private List<GCodeLine> gcode;
        private float angleX = 30, angleY = 30;
        private float zoom = -300;

        public GCodeViewer(GLControl control)
        {
            glControl = control;
            glControl.Paint += OnPaint;
            glControl.Resize += OnResize;
            glControl.MouseMove += OnMouseMove;
            glControl.MouseWheel += OnMouseWheel;
        }

        public void SetGCode(List<GCodeLine> lines)
        {
            gcode = lines;
            glControl.Invalidate();
        }

        private void OnPaint(object sender, System.Windows.Forms.PaintEventArgs e)
        {
            GL.ClearColor(System.Drawing.Color.Black);
            GL.Clear(ClearBufferMask.ColorBufferBit | ClearBufferMask.DepthBufferBit);
            GL.Enable(EnableCap.DepthTest);

            GL.MatrixMode(MatrixMode.Projection);
            GL.LoadIdentity();
            GL.MatrixMode(MatrixMode.Projection);
            GL.LoadIdentity();
            SetPerspective(45.0f, (float)glControl.Width / glControl.Height, 1.0f, 10000.0f);
            GL.MatrixMode(MatrixMode.Modelview);
            GL.LoadIdentity();


            GL.MatrixMode(MatrixMode.Modelview);
            GL.LoadIdentity();
            GL.Translate(0, 0, zoom);
            GL.Rotate(angleX, 1, 0, 0);
            GL.Rotate(angleY, 0, 1, 0);

            if (gcode != null)
            {
                foreach (var line in gcode)
                {
                    if (line.IsRapid)
                        GL.Color3(System.Drawing.Color.Blue);
                    else if (line.IsLinear)
                        GL.Color3(System.Drawing.Color.Red);
                    else
                        GL.Color3(System.Drawing.Color.Green);

                    GL.Begin(PrimitiveType.Lines);
                    GL.Vertex3(line.StartXY);
                    GL.Vertex3(line.EndXY);
                    GL.End();
                }
            }

            glControl.SwapBuffers();
        }
        void SetPerspective(float fov, float aspect, float zNear, float zFar)
        {
            float ymax = zNear * (float)Math.Tan(fov * Math.PI / 360.0);
            float ymin = -ymax;
            float xmin = ymin * aspect;
            float xmax = ymax * aspect;
           
            GL.Frustum(xmin, xmax, ymin, ymax, zNear, zFar);
        }

        private void OnResize(object sender, System.EventArgs e)
        {
            GL.Viewport(0, 0, glControl.Width, glControl.Height);
        }

        private int lastX, lastY;
        private void OnMouseMove(object sender, System.Windows.Forms.MouseEventArgs e)
        {
            if (e.Button == System.Windows.Forms.MouseButtons.Left)
            {
                angleY += (e.X - lastX);
                angleX += (e.Y - lastY);
                glControl.Invalidate();
            }
            lastX = e.X;
            lastY = e.Y;
        }

        private void OnMouseWheel(object sender, System.Windows.Forms.MouseEventArgs e)
        {
            zoom += e.Delta * 0.5f;
            glControl.Invalidate();
        }
    }
}
