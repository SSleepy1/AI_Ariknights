using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using Bastion.Gameplay.Levels;
using Bastion.Runtime.Levels;
using UnityEditor;
using UnityEditorInternal;
using UnityEngine;
using UnityEngine.UIElements;

namespace Bastion.Editor.Levels
{
    internal static class LevelEditorScreenshot
    {
        private const string ReviewScreenshotPath =
            "Assets/Screenshots/phase-2k-level-editor.png";
        private const string Phase2MAssetPath =
            "Assets/Bastion/Tests/Fixtures/Levels/Level_Phase2M_RusherGroups.asset";
        private const string Phase2MScreenshotPath =
            "Assets/Screenshots/phase-2m-spawn-group-editor.png";
        private const double CaptureReadyDeadlineSeconds = 15d;

        [MenuItem("Bastion/Capture Level Editor Review Screenshot")]
        private static void CaptureReviewScreenshot()
        {
            CaptureConfiguredWindow(LevelDefinitionAssetFactory.CanonicalDefaultPath,
                ReviewScreenshotPath, window =>
                {
                    window.SetTerrainBrush(LevelTerrain.HighGround);
                });
        }

        [MenuItem("Bastion/Capture Phase 2M Spawn Group Screenshot")]
        private static void CapturePhase2MSpawnGroupScreenshot()
        {
            CaptureConfiguredWindow(Phase2MAssetPath, Phase2MScreenshotPath, window =>
            {
                window.EnterWaveMode();
                window.SelectWaveForTests(1);
                ListView groupList = window.rootVisualElement.Q<ListView>("SpawnGroupList");
                if (groupList != null && groupList.itemsSource != null && groupList.itemsSource.Count > 1)
                    groupList.selectedIndex = 1;
            });
        }

        private static void CaptureConfiguredWindow(
            string assetPath,
            string screenshotPath,
            Action<BastionLevelEditorWindow> configure)
        {
            var window = ScriptableObject.CreateInstance<BastionLevelEditorWindow>();
            window.minSize = new Vector2(1200f, 720f);
            window.ShowUtility();
            EditorApplication.delayCall += () =>
            {
                float scale = EditorGUIUtility.pixelsPerPoint;
                window.position = new Rect(0f, 0f, 1920f / scale, 1080f / scale);
                LevelDefinitionAsset asset = AssetDatabase.LoadAssetAtPath<LevelDefinitionAsset>(
                    assetPath);
                if (asset != null)
                {
                    window.InvokeOpen(asset);
                    window.InvokeValidate();
                    configure?.Invoke(window);
                }

                window.Focus();
                window.Repaint();
                double deadline = EditorApplication.timeSinceStartup +
                    CaptureReadyDeadlineSeconds;
                ScheduleCaptureWhenReady(window, screenshotPath, deadline);
            };
        }

        private static void ScheduleCaptureWhenReady(
            EditorWindow window, string screenshotPath, double deadline)
        {
            EditorApplication.CallbackFunction poll = null;
            poll = () =>
            {
                if (window == null)
                {
                    EditorApplication.update -= poll;
                    return;
                }

                window.Focus();
                window.Repaint();
                bool ready = IsCaptureReady(window);
                if (!ready && EditorApplication.timeSinceStartup < deadline)
                    return;

                EditorApplication.update -= poll;
                if (!ready)
                {
                    Debug.LogError(
                        "Level editor screenshot cancelled because the target window never " +
                        "became the active Unity foreground window. No desktop pixels were saved.");
                    window.Close();
                    return;
                }

                try
                {
                    CaptureWindow(window, screenshotPath);
                    Debug.Log($"Level editor review screenshot saved to {screenshotPath}.");
                }
                finally
                {
                    window.Close();
                }
            };
            EditorApplication.update += poll;
        }

        private static bool IsCaptureReady(EditorWindow window)
        {
            return IsCaptureTargetFocused(window, EditorWindow.focusedWindow) &&
                InternalEditorUtility.isApplicationActive &&
                window.rootVisualElement.panel != null;
        }

        private static bool IsCaptureTargetFocused(
            EditorWindow target, EditorWindow focused)
        {
            return target != null && target == focused;
        }

        internal static void CaptureWindow(EditorWindow window, string path)
        {
            if (window == null) throw new ArgumentNullException(nameof(window));
            if (!IsCaptureReady(window))
            {
                throw new InvalidOperationException(
                    "The requested EditorWindow is not the active Unity foreground window.");
            }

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
