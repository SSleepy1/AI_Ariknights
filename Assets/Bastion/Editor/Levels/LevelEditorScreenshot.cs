using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Bastion.Editor.Levels
{
    internal static class LevelEditorScreenshot
    {
        internal static void CaptureWindow(EditorWindow window, string path)
        {
            if (window == null) throw new ArgumentNullException(nameof(window));
            Rect position = window.position;
            float scale = EditorGUIUtility.pixelsPerPoint;
            var bounds = new Rectangle(
                Mathf.RoundToInt(position.x * scale),
                Mathf.RoundToInt(position.y * scale),
                Mathf.RoundToInt(position.width * scale),
                Mathf.RoundToInt(position.height * scale));
            using (var bitmap = new Bitmap(bounds.Width, bounds.Height, PixelFormat.Format32bppArgb))
            {
                using (System.Drawing.Graphics graphics = System.Drawing.Graphics.FromImage(bitmap))
                {
                    graphics.CopyFromScreen(bounds.Location, Point.Empty, bounds.Size);
                }

                string fullPath = Path.GetFullPath(path);
                string directory = Path.GetDirectoryName(fullPath);
                if (!Directory.Exists(directory))
                    Directory.CreateDirectory(directory);
                bitmap.Save(fullPath, ImageFormat.Png);
            }

            AssetDatabase.ImportAsset(path);
        }
    }
}
