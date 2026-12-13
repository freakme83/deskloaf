using System;
using System.Collections.Generic;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace DeskLoafWin
{
    public enum SpritePlayback
    {
        Loop,
        Once
    }

    public sealed class SpriteFrame
    {
        public BitmapSource Image { get; private set; }
        public double Duration { get; private set; }

        public SpriteFrame(BitmapSource image, double duration)
        {
            Image = image;
            Duration = duration;
        }
    }

    public sealed class SpriteClip
    {
        private readonly SpriteFrame[] frames;
        private readonly SpritePlayback playback;
        private readonly double[] frameEnds;
        private readonly double totalDuration;

        public SpriteClip(SpriteFrame[] frames, SpritePlayback playback)
        {
            if (frames == null || frames.Length == 0)
            {
                throw new InvalidDataException("SpriteClip requires at least one frame.");
            }
            this.frames = frames;
            this.playback = playback;
            frameEnds = new double[frames.Length];
            double end = 0.0;
            for (int i = 0; i < frames.Length; i++)
            {
                end += frames[i].Duration;
                frameEnds[i] = end;
            }
            totalDuration = end;
        }

        public SpriteFrame[] Frames { get { return frames; } }
        public SpritePlayback Playback { get { return playback; } }
        public double Duration { get { return totalDuration; } }

        public int FrameIndex(double elapsed)
        {
            double time = playback == SpritePlayback.Loop ? elapsed % totalDuration : elapsed;
            if (time < 0)
            {
                time = 0;
            }
            for (int i = 0; i < frameEnds.Length; i++)
            {
                if (time < frameEnds[i])
                {
                    return i;
                }
            }
            return frames.Length - 1;
        }

        public double TimeToNextFrame(double elapsed)
        {
            double time = playback == SpritePlayback.Loop ? elapsed % totalDuration : elapsed;
            if (time < 0)
            {
                time = 0;
            }
            for (int i = 0; i < frameEnds.Length; i++)
            {
                if (time < frameEnds[i])
                {
                    return frameEnds[i] - time;
                }
            }
            return Math.Max(0.0, totalDuration - time);
        }
    }

    public sealed class IdleFidget
    {
        public int[] Frames { get; private set; }
        public int Weight { get; private set; }

        public IdleFidget(int[] frames, int weight)
        {
            Frames = frames;
            Weight = weight;
        }
    }

    public sealed class SeatedIdleConfig
    {
        public int Neutral { get; private set; }
        public int[] Blink { get; private set; }
        public double MinInterval { get; private set; }
        public double MaxInterval { get; private set; }
        public IdleFidget[] Fidgets { get; private set; }

        public SeatedIdleConfig(int neutral, int[] blink, double minInterval, double maxInterval, IdleFidget[] fidgets)
        {
            Neutral = neutral;
            Blink = blink;
            MinInterval = minInterval;
            MaxInterval = maxInterval;
            Fidgets = fidgets != null ? fidgets : new IdleFidget[0];
        }
    }

    public sealed class SpriteLibrary
    {
        public int CanvasWidth { get; private set; }
        public int CanvasHeight { get; private set; }
        public int TopLeftAnchorX { get; private set; }
        public int TopLeftAnchorY { get; private set; }
        public double ReferenceHeight { get; private set; }
        public Dictionary<string, SpriteClip> Clips { get; private set; }
        public SeatedIdleConfig SeatedIdle { get; private set; }

        public SpriteLibrary(string metadataPath)
        {
            if (string.IsNullOrEmpty(metadataPath) || !File.Exists(metadataPath))
            {
                throw new FileNotFoundException("Runtime metadata file not found.", metadataPath);
            }

            string fullMetadataPath = Path.GetFullPath(metadataPath);
            string json = File.ReadAllText(fullMetadataPath);
            Dictionary<string, object> root = JsonUtil.ParseObject(json, fullMetadataPath);

            int[] canvasSize = JsonUtil.GetIntArray(root, "canvas_size", fullMetadataPath);
            int[] anchor = JsonUtil.GetIntArray(root, "anchor", fullMetadataPath);
            if (canvasSize.Length != 2 || canvasSize[0] <= 0 || canvasSize[1] <= 0 ||
                anchor.Length != 2 || anchor[0] < 0 || anchor[0] > canvasSize[0] ||
                anchor[1] < 0 || anchor[1] > canvasSize[1])
            {
                throw new InvalidDataException("Invalid runtime canvas or anchor.");
            }

            CanvasWidth = canvasSize[0];
            CanvasHeight = canvasSize[1];
            TopLeftAnchorX = anchor[0];
            TopLeftAnchorY = anchor[1];

            string baseDirectory = Path.GetFullPath(Path.GetDirectoryName(fullMetadataPath));
            string directoryPrefix = baseDirectory.EndsWith(Path.DirectorySeparatorChar.ToString(), StringComparison.Ordinal)
                ? baseDirectory
                : baseDirectory + Path.DirectorySeparatorChar;

            Dictionary<string, object> animationsRaw = JsonUtil.GetDict(root, "animations", fullMetadataPath);
            Clips = new Dictionary<string, SpriteClip>(StringComparer.Ordinal);
            Dictionary<string, object> seatedIdleRaw = null;

            foreach (KeyValuePair<string, object> kv in animationsRaw)
            {
                string clipName = kv.Key;
                Dictionary<string, object> animDict = kv.Value as Dictionary<string, object>;
                if (animDict == null)
                {
                    throw new InvalidDataException(string.Format("Invalid animation object for '{0}'.", clipName));
                }

                string relPath = JsonUtil.GetString(animDict, "path", clipName);
                if (Path.IsPathRooted(relPath) || relPath.StartsWith("/", StringComparison.Ordinal) || relPath.StartsWith("\\", StringComparison.Ordinal))
                {
                    throw new InvalidDataException(string.Format("Sheet path escapes runtime directory: {0}.", relPath));
                }

                string normalizedRel = relPath.Replace('/', Path.DirectorySeparatorChar);
                string sheetPath = Path.GetFullPath(Path.Combine(baseDirectory, normalizedRel));
                if (!sheetPath.StartsWith(directoryPrefix, StringComparison.OrdinalIgnoreCase))
                {
                    throw new InvalidDataException(string.Format("Sheet path escapes runtime directory: {0}.", relPath));
                }
                if (!File.Exists(sheetPath))
                {
                    throw new InvalidDataException(string.Format("Missing sheet for {0}.", relPath));
                }

                string playbackStr = JsonUtil.GetString(animDict, "playback", clipName);
                SpritePlayback playback;
                if (playbackStr == "loop")
                {
                    playback = SpritePlayback.Loop;
                }
                else if (playbackStr == "once")
                {
                    playback = SpritePlayback.Once;
                }
                else
                {
                    throw new InvalidDataException(string.Format("Invalid playback mode '{0}' in {1}.", playbackStr, clipName));
                }

                object[] frameObjs = JsonUtil.GetList(animDict, "frames", clipName);
                if (frameObjs.Length == 0)
                {
                    throw new InvalidDataException(string.Format("Missing frames for {0}.", relPath));
                }

                BitmapSource sheet = LoadBitmapIntoMemory(sheetPath);
                int sheetWidth = sheet.PixelWidth;
                int sheetHeight = sheet.PixelHeight;

                SpriteFrame[] frames = new SpriteFrame[frameObjs.Length];
                for (int i = 0; i < frameObjs.Length; i++)
                {
                    Dictionary<string, object> frameDict = frameObjs[i] as Dictionary<string, object>;
                    if (frameDict == null)
                    {
                        throw new InvalidDataException(string.Format("Invalid frame entry in {0}.", relPath));
                    }
                    int[] edges = JsonUtil.GetIntArray(frameDict, "rect", relPath);
                    int durationMs = JsonUtil.GetInt(frameDict, "duration_ms", relPath);
                    if (edges.Length != 4 || edges[0] < 0 || edges[1] < 0 ||
                        edges[2] > sheetWidth || edges[3] > sheetHeight ||
                        edges[2] <= edges[0] || edges[3] <= edges[1] ||
                        edges[2] - edges[0] != CanvasWidth || edges[3] - edges[1] != CanvasHeight ||
                        durationMs <= 0)
                    {
                        throw new InvalidDataException(string.Format("Invalid frame in {0}.", relPath));
                    }

                    CroppedBitmap cropped = new CroppedBitmap(sheet, new Int32Rect(edges[0], edges[1], CanvasWidth, CanvasHeight));
                    cropped.Freeze();
                    frames[i] = new SpriteFrame(cropped, durationMs / 1000.0);
                }

                Clips[clipName] = new SpriteClip(frames, playback);
                if (clipName == "seated-idle")
                {
                    seatedIdleRaw = JsonUtil.GetOptionalDict(animDict, "idle", clipName);
                }
            }

            SpriteClip seatedClip;
            if (!Clips.TryGetValue("seated-idle", out seatedClip))
            {
                throw new InvalidDataException("The runtime needs a seated-idle clip for size calibration.");
            }

            if (seatedIdleRaw != null)
            {
                int neutralFrame = JsonUtil.GetInt(seatedIdleRaw, "neutral_frame", "seated-idle.idle");
                int[] blinkFrames = JsonUtil.GetIntArray(seatedIdleRaw, "blink_frames", "seated-idle.idle");
                int[] interval = JsonUtil.GetIntArray(seatedIdleRaw, "blink_interval_ms", "seated-idle.idle");

                int count = seatedClip.Frames.Length;
                if (neutralFrame < 1 || neutralFrame > count ||
                    interval.Length != 2 || interval[0] <= 0 || interval[1] < interval[0])
                {
                    throw new InvalidDataException("Invalid seated idle timing.");
                }
                for (int i = 0; i < blinkFrames.Length; i++)
                {
                    if (blinkFrames[i] < 1 || blinkFrames[i] > count)
                    {
                        throw new InvalidDataException("Invalid seated idle timing.");
                    }
                }

                int neutral = neutralFrame - 1;
                List<int> blinkList = new List<int>(blinkFrames.Length);
                for (int i = 0; i < blinkFrames.Length; i++)
                {
                    blinkList.Add(blinkFrames[i] - 1);
                }
                if (blinkList.Count > 0 && blinkList[blinkList.Count - 1] == neutral)
                {
                    blinkList.RemoveAt(blinkList.Count - 1);
                }

                List<IdleFidget> fidgetList = new List<IdleFidget>();
                object rawFidgets;
                if (seatedIdleRaw.TryGetValue("fidgets", out rawFidgets) && rawFidgets != null)
                {
                    object[] fidgetObjs = JsonUtil.GetList(seatedIdleRaw, "fidgets", "seated-idle.idle");
                    for (int i = 0; i < fidgetObjs.Length; i++)
                    {
                        Dictionary<string, object> fDict = fidgetObjs[i] as Dictionary<string, object>;
                        if (fDict == null)
                        {
                            throw new InvalidDataException("Invalid seated idle fidget entry.");
                        }
                        int[] rawFrames = JsonUtil.GetIntArray(fDict, "frames", "seated-idle.idle.fidgets");
                        if (rawFrames.Length == 0)
                        {
                            throw new InvalidDataException("Seated idle fidget requires frames.");
                        }
                        int? weightOpt = JsonUtil.GetOptionalInt(fDict, "weight", "seated-idle.idle.fidgets");
                        int weight = weightOpt.HasValue ? weightOpt.Value : 10;
                        if (weight <= 0)
                        {
                            throw new InvalidDataException("Seated idle fidget weight must be positive.");
                        }
                        List<int> zeroFrames = new List<int>(rawFrames.Length);
                        for (int j = 0; j < rawFrames.Length; j++)
                        {
                            if (rawFrames[j] < 1 || rawFrames[j] > count)
                            {
                                throw new InvalidDataException("Invalid seated idle fidget frame index.");
                            }
                            zeroFrames.Add(rawFrames[j] - 1);
                        }
                        if (zeroFrames.Count > 1 && zeroFrames[zeroFrames.Count - 1] == neutral)
                        {
                            zeroFrames.RemoveAt(zeroFrames.Count - 1);
                        }
                        fidgetList.Add(new IdleFidget(zeroFrames.ToArray(), weight));
                    }
                }

                SeatedIdle = new SeatedIdleConfig(neutral, blinkList.ToArray(), interval[0] / 1000.0, interval[1] / 1000.0, fidgetList.ToArray());
            }

            BitmapSource reference = seatedClip.Frames[SeatedIdle != null ? SeatedIdle.Neutral : 0].Image;
            int? visibleHeight = ComputeVisibleHeight(reference);
            if (!visibleHeight.HasValue)
            {
                throw new InvalidDataException("The neutral seated frame is empty.");
            }
            ReferenceHeight = visibleHeight.Value;
        }

        private static BitmapSource LoadBitmapIntoMemory(string path)
        {
            using (FileStream fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                BitmapDecoder decoder = BitmapDecoder.Create(fs, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
                if (decoder.Frames.Count == 0)
                {
                    throw new InvalidDataException(string.Format("No image frames in {0}.", path));
                }
                BitmapSource frame = decoder.Frames[0];
                if (frame.CanFreeze)
                {
                    frame.Freeze();
                }
                return frame;
            }
        }

        private static int? ComputeVisibleHeight(BitmapSource image)
        {
            BitmapSource bgra = image;
            if (bgra.Format != PixelFormats.Bgra32)
            {
                FormatConvertedBitmap converted = new FormatConvertedBitmap(bgra, PixelFormats.Bgra32, null, 0.0);
                converted.Freeze();
                bgra = converted;
            }

            int width = bgra.PixelWidth;
            int height = bgra.PixelHeight;
            int stride = width * 4;
            byte[] pixels = new byte[height * stride];
            bgra.CopyPixels(pixels, stride, 0);

            int first = -1;
            int last = -1;
            for (int row = 0; row < height; row++)
            {
                int rowOffset = row * stride;
                bool hasOpaque = false;
                for (int col = 0; col < width; col++)
                {
                    if (pixels[rowOffset + col * 4 + 3] != 0)
                    {
                        hasOpaque = true;
                        break;
                    }
                }
                if (hasOpaque)
                {
                    if (first < 0)
                    {
                        first = row;
                    }
                    last = row;
                }
            }
            if (first < 0)
            {
                return null;
            }
            return last - first + 1;
        }
    }
}
