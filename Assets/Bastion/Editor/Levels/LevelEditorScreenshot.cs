using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using Bastion.Gameplay.Levels;
using Bastion.Runtime.Levels;
using UnityEditor;
using UnityEngine;

namespace Bastion.Editor.Levels
{
    internal static class LevelEditorScreenshot
    {
        private const string ReviewScreenshotPath =
            "Assets/Screenshots/phase-2k-level-editor.png";

        [MenuItem("Bastion/Level Editor/Capture Review Screenshot")]
        private static void CaptureReviewScreenshot()
        {
            var window = ScriptableObject.CreateInstance<BastionLevelEditorWindow>();
            window.minSize = new Vector2(1200f, 720f);
            window.ShowUtility();
            EditorApplication.delayCall += () =>
            {
                window.position = new Rect(80f, 60f, 1600f, 900f);
                LevelDefinitionAsset asset = AssetDatabase.LoadAssetAtPath<LevelDefinitionAsset>(
                    LevelDefinitionAssetFactory.CanonicalDefaultPath);
                if (asset != null)
                {
                    window.InvokeOpen(asset);
                    window.InvokeValidate();
                    window.SetTerrainBrush(LevelTerrain.HighGround);
                }

                window.Focus();
                window.Repaint();
                EditorApplication.delayCall += () =>
                {
                    CaptureWindow(window, ReviewScreenshotPath);
                    Debug.Log($"Level editor review screenshot saved to {ReviewScreenshotPath}.");
                    window.Close();
                };
            };
        }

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
