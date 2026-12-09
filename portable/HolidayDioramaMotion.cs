using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Media3D;

namespace NghiLe
{
    internal static partial class HolidayDiorama
    {
        private sealed class Rig
        {
            internal readonly Model3DGroup Model = new Model3DGroup();
            private readonly List<Action<double>> motion = new List<Action<double>>();
            internal readonly bool Version2;

            internal Rig(bool version2) { Version2 = version2; }

            internal void Animate(Action<double> pose) { motion.Add(pose); }

            internal void Pose(double phase)
            {
                foreach (var pose in motion) pose(phase);
            }
        }

        private const int Stride = SceneWidth * 4;
        private const int PixelBytes = Stride * SceneHeight;
        private const string ArchivePrefix = "NghiLe.Diorama.";

        private static int FramesPerCycle(bool version2)
        {
            return HolidayScene.CycleSeconds *
                (version2 ? HolidayScene.Version2FramesPerSecond : HolidayScene.FramesPerSecond);
        }

        // The archive index is shared. Each playback reads only the compressed frame it is about to draw.
        private sealed class FrameArchive
        {
            internal readonly string Name;
            internal readonly int FrameCount;
            internal readonly int BufferSize;
            private readonly long[] offsets;

            internal FrameArchive(string name, long[] offsets, int bufferSize)
            {
                Name = name;
                FrameCount = offsets.Length - 2; // The first entry is the still image.
                BufferSize = bufferSize;
                this.offsets = offsets;
            }

            internal Stream Open() { return typeof(HolidayDiorama).Assembly.GetManifestResourceStream(Name); }

            internal bool ReadFrame(Stream asset, int index, byte[] destination, byte[] pixels)
            {
                asset.Position = offsets[index];
                int length = (int)(offsets[index + 1] - offsets[index]);
                int read = 0;
                while (read < length)
                {
                    int count = asset.Read(destination, read, length - read);
                    if (count == 0) return false;
                    read += count;
                }
                return DecodeFrame(destination, length, pixels);
            }
        }

        internal sealed class Playback
        {
            private static readonly Int32Rect Bounds = new Int32Rect(0, 0, SceneWidth, SceneHeight);
            private Diorama current;
            private bool currentVersion2;
            private FrameArchive archive;
            private Stream asset;
            private byte[] compressedFrame;
            private byte[] pixels;
            private WriteableBitmap display;
            private int displayed = -1;

            internal BitmapSource Frame(HolidayTheme theme, bool apricot, double phase, bool version2)
            {
                var next = SceneFor(theme, apricot);
                if (current != next || currentVersion2 != version2)
                {
                    Reset();
                    current = next;
                    currentVersion2 = version2;
                    archive = next.GetArchive(version2);
                    if (archive != null)
                    {
                        asset = archive.Open();
                        if (asset != null)
                        {
                            compressedFrame = new byte[archive.BufferSize];
                            pixels = new byte[PixelBytes];
                            display = new WriteableBitmap(SceneWidth, SceneHeight, 96, 96, PixelFormats.Pbgra32, null);
                        }
                    }
                }

                if (asset == null) return null;
                int frame = Math.Max(0, Math.Min(archive.FrameCount - 1, (int)(phase * archive.FrameCount)));
                if (displayed == frame) return display;

                if (!archive.ReadFrame(asset, frame + 1, compressedFrame, pixels))
                {
                    Reset();
                    current = next;
                    return null;
                }

                display.WritePixels(Bounds, pixels, Stride, 0);
                displayed = frame;
                return display;
            }

            internal void Reset()
            {
                if (asset != null) asset.Dispose();
                current = null;
                archive = null;
                asset = null;
                compressedFrame = null;
                pixels = null;
                display = null;
                displayed = -1;
            }
        }

        private static BitmapSource LoadStill(Diorama scene, bool version2)
        {
            var archive = scene.GetArchive(version2);
            if (archive == null) return null;

            var pixels = new byte[PixelBytes];
            using (var asset = archive.Open())
            {
                if (asset == null || !archive.ReadFrame(asset, 0, new byte[archive.BufferSize], pixels)) return null;
            }
            var image = BitmapSource.Create(SceneWidth, SceneHeight, 96, 96, PixelFormats.Pbgra32, null, pixels, Stride);
            image.Freeze();
            return image;
        }

        private static FrameArchive ReadArchive(Diorama scene, bool version2)
        {
            string name = ArchivePrefix + scene.AssetName + (version2 ? Version2Suffix : "");
            int entries = FramesPerCycle(version2) + 1;
            using (var asset = typeof(HolidayDiorama).Assembly.GetManifestResourceStream(name))
            {
                if (asset == null || asset.Length < entries * sizeof(int)) return null;
                using (var reader = new BinaryReader(asset))
                {
                    var offsets = new long[entries + 1];
                    offsets[0] = entries * sizeof(int);
                    int bufferSize = 0;
                    for (int index = 0; index < entries; index++)
                    {
                        int length = reader.ReadInt32();
                        if (length <= 0 || length > PixelBytes * 2) return null;
                        offsets[index + 1] = offsets[index] + length;
                        bufferSize = Math.Max(bufferSize, length);
                    }
                    return offsets[entries] == asset.Length ? new FrameArchive(name, offsets, bufferSize) : null;
                }
            }
        }

        private static bool DecodeFrame(byte[] compressed, int length, byte[] pixels)
        {
            try
            {
                using (var source = new MemoryStream(compressed, 0, length, false))
                using (var stream = new DeflateStream(source, CompressionMode.Decompress))
                {
                    int offset = 0;
                    while (offset < pixels.Length)
                    {
                        int count = stream.Read(pixels, offset, pixels.Length - offset);
                        if (count == 0) return false;
                        offset += count;
                    }
                }
                return true;
            }
            catch (InvalidDataException) { return false; }
        }

        internal static void BakeArchives(string folder)
        {
            foreach (var version2 in new[] { false, true })
            {
                foreach (var scene in Scenes.Values) BakeArchive(folder, scene, version2);
                BakeArchive(folder, Apricot, version2);
            }
        }

        private static void BakeArchive(string folder, Diorama scene, bool version2)
        {
            var pixels = new byte[PixelBytes];
            int frameCount = FramesPerCycle(version2);
            var frames = new byte[frameCount + 1][];
            frames[0] = BakeFrame(new Shot(scene, false, version2), 0, pixels, scene.AssetName);
            var shot = new Shot(scene, true, version2);
            for (int frame = 0; frame < frameCount; frame++)
                frames[frame + 1] = BakeFrame(shot, frame / (double)frameCount, pixels, scene.AssetName);

            string fileName = scene.AssetName + (version2 ? Version2Suffix : "") + ".diorama";
            using (var writer = new BinaryWriter(File.Create(Path.Combine(folder, fileName))))
            {
                foreach (var frame in frames) writer.Write(frame.Length);
                foreach (var frame in frames) writer.Write(frame);
            }
        }

        private static byte[] BakeFrame(Shot shot, double phase, byte[] pixels, string scene)
        {
            if (!shot.CopyFrame(phase, pixels)) throw new InvalidOperationException("Cannot render " + scene);
            using (var compressed = new MemoryStream())
            {
                using (var stream = new DeflateStream(compressed, CompressionLevel.Optimal, true))
                    stream.Write(pixels, 0, pixels.Length);
                return compressed.ToArray();
            }
        }

        private sealed class Shot
        {
            private readonly Rig rig;
            private readonly Viewport3D viewport;
            private readonly OrthographicCamera camera;
            private readonly DirectionalLight key;
            private readonly bool moving;
            private readonly RenderTargetBitmap bitmap = new RenderTargetBitmap(
                SceneWidth, SceneHeight, 96, 96, PixelFormats.Pbgra32);
            private bool checkedArtwork;

            internal Shot(Diorama source, bool moving, bool version2)
            {
                this.moving = moving;
                rig = new Rig(version2);

                var scene = rig.Model;
                scene.Children.Add(new AmbientLight(Color.FromRgb(112, 101, 111)));
                key = new DirectionalLight(Color.FromRgb(242, 225, 203), new Vector3D(.56, -1, -.52));
                scene.Children.Add(key);
                scene.Children.Add(new DirectionalLight(Color.FromRgb(99, 93, 118), new Vector3D(-.7, -.52, .54)));
                BuildTray(scene, source.BaseColor, source.Surface);
                var model = version2 && source.LacquerModel != null ? source.LacquerModel : source.Model;
                model(rig);

                camera = new OrthographicCamera
                {
                    UpDirection = new Vector3D(0, 1, 0),
                    Width = 5.35
                };
                AimCamera(2.4, 3.35);
                viewport = new Viewport3D { Camera = camera, IsHitTestVisible = false };
                viewport.Children.Add(new ModelVisual3D { Content = scene });
                var size = new Size(SceneWidth, SceneHeight);
                viewport.Measure(size);
                viewport.Arrange(new Rect(size));
            }

            private void AimCamera(double x, double y)
            {
                var eye = new Point3D(x, y, 10);
                camera.Position = eye;
                camera.LookDirection = new Point3D(.02, 1.06, 0) - eye;
            }



            internal bool CopyFrame(double phase, byte[] destination)
            {
                if (!RenderFrame(phase)) return false;
                bitmap.CopyPixels(destination, SceneWidth * 4, 0);
                return true;
            }

            private bool RenderFrame(double phase)
            {
                if (moving)
                {
                    if (rig.Version2)
                    {
                        double angle = phase * 2 * Math.PI;
                        double dolly = HolidayMotion.Wave(phase);
                        AimCamera(2.40 + .39 * Math.Sin(angle), 3.35 + .28 * dolly);
                        key.Direction = new Vector3D(.56 - .34 * Math.Sin(angle), -1, -.52 - .24 * dolly);
                        key.Color = Color.FromRgb(242, (byte)(219 + 16 * dolly), (byte)(189 + 25 * dolly));
                    }
                    else
                    {
                        double sway = Math.Sin(phase * 2 * Math.PI);
                        AimCamera(2.4 + .68 * sway, 3.35);
                        key.Direction = new Vector3D(.56 + .16 * sway, -1, -.52);
                    }
                    rig.Pose(phase);
                }

                try
                {
                    if (checkedArtwork) bitmap.Clear();
                    bitmap.Render(viewport);
                    if (!checkedArtwork)
                    {
                        if (!HasArtwork(bitmap)) return false;
                        checkedArtwork = true;
                    }
                    return true;
                }
                catch (InvalidOperationException)
                {
                    // A visual failure can fall back to the still or the original 2D artwork.
                    return false;
                }
            }

            private static bool HasArtwork(BitmapSource bitmap)
            {
                var row = new byte[SceneWidth * 4];
                bitmap.CopyPixels(new Int32Rect(0, SceneHeight / 2, SceneWidth, 1), row, row.Length, 0);
                for (int index = 3; index < row.Length; index += 4)
                    if (row[index] != 0) return true;
                return false;
            }
        }

        private static AxisAngleRotation3D Pivot(Model3DGroup group, Vector3D axis, Point3D origin)
        {
            var rotation = new AxisAngleRotation3D(axis, 0);
            group.Transform = new RotateTransform3D(rotation, origin);
            return rotation;
        }

        private static void ContactShadow(Model3DGroup scene, Point3D center, double width, double depth)
        {
            var mesh = new MeshGeometry3D();
            double x = width / 2, z = depth / 2;
            Quad(mesh, center + new Vector3D(-x, 0, z), center + new Vector3D(x, 0, z),
                center + new Vector3D(x, 0, -z), center + new Vector3D(-x, 0, -z));
            var shadow = new DiffuseMaterial(new RadialGradientBrush(
                Color.FromArgb(173, 16, 9, 14), Color.FromArgb(0, 16, 9, 14))
            {
                GradientOrigin = new Point(.46, .45)
            });
            scene.Children.Add(new GeometryModel3D(mesh, shadow));
        }
    }
}
