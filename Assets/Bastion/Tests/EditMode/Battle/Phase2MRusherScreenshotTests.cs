using System;
using System.IO;
using System.Reflection;
using Bastion.Editor.Battle;
using NUnit.Framework;
using UnityEngine;

namespace Bastion.Tests.EditMode.Battle
{
    public sealed class Phase2MRusherScreenshotTests
    {
        [TestCase(false, "charge")]
        [TestCase(true, "impact")]
        public void Capture_RendersFramedPreviewSceneContent(
            bool impact, string stateName)
        {
            string outputPath =
                $"Library/BastionTests/phase-2m-rusher-{stateName}-preview.png";
            MethodInfo capture = typeof(Phase2MRusherScreenshot).GetMethod(
                "Capture", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.That(capture, Is.Not.Null);

            try
            {
                capture.Invoke(null, new object[] { outputPath, impact });
                Assert.That(File.Exists(outputPath), Is.True);

                byte[] bytes = File.ReadAllBytes(outputPath);
                var image = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                try
                {
                    Assert.That(image.LoadImage(bytes), Is.True);
                    Color32[] pixels = image.GetPixels32();
                    Color32 background = pixels[0];
                    int visiblyDifferentSamples = 0;
                    int sampleCount = 0;
                    for (int index = 0; index < pixels.Length; index += 16)
                    {
                        Color32 pixel = pixels[index];
                        int difference = Math.Abs(pixel.r - background.r) +
                                         Math.Abs(pixel.g - background.g) +
                                         Math.Abs(pixel.b - background.b);
                        if (difference > 12)
                            visiblyDifferentSamples++;
                        sampleCount++;
                    }

                    Assert.That(
                        visiblyDifferentSamples,
                        Is.GreaterThan(sampleCount / 100),
                        "The preview contains only the camera background; the prefab and ground were culled.");

                    if (impact)
                    {
                        int topmostBrightPixel = -1;
                        for (int y = 0; y < image.height; y++)
                        {
                            for (int x = 0; x < image.width; x += 4)
                            {
                                Color32 pixel = pixels[y * image.width + x];
                                if (pixel.r > 110 && pixel.g > 45 && pixel.b < 110)
                                    topmostBrightPixel = y;
                            }
                        }

                        Assert.That(topmostBrightPixel, Is.GreaterThan(0));
                        Assert.That(
                            topmostBrightPixel,
                            Is.LessThan(image.height - 20),
                            "The impact review camera crops the combatants against the top edge.");
                    }
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(image);
                }
            }
            finally
            {
                if (File.Exists(outputPath))
                    File.Delete(outputPath);
            }
        }
    }
}
