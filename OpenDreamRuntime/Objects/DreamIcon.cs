using System.Buffers;
using System.IO;
using System.Linq;
using OpenDreamRuntime.Resources;
using OpenDreamShared.Dream;
using OpenDreamShared.Resources;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats.Png;
using SixLabors.ImageSharp.Formats.Png.Chunks;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;
using Color = Robust.Shared.Maths.Color;
using ParsedDMIDescription = OpenDreamShared.Resources.DMIParser.ParsedDMIDescription;
using ParsedDMIState = OpenDreamShared.Resources.DMIParser.ParsedDMIState;
using ParsedDMIFrame = OpenDreamShared.Resources.DMIParser.ParsedDMIFrame;

namespace OpenDreamRuntime.Objects;

public sealed class DreamIcon(DreamManager dreamManager, DreamResourceManager resourceManager) {
    private static readonly ArrayPool<Rgba32> PixelArrayPool = ArrayPool<Rgba32>.Shared;
    private static readonly PngEncoder PngEncoder = new() { TextCompressionThreshold = 0 }; // Always encode the description in a zTXt chunk

    /// <summary>
    /// BYOND doesn't resize icons to more than this many pixels in either direction
    /// </summary>
    private const int MaxFrameSize = 4096;

    public int Width, Height;
    public readonly Dictionary<string, IconState> States = new();

    private IconResource? _cachedDMI;

    private int FrameCount => States.Values.Sum(state => state.Frames * DMIParser.GetExportedDirectionCount(state.Directions));

    /// <summary>
    /// A list of operations to be applied when generating the DMI, along with what frames to apply them on
    /// </summary>
    private readonly List<(int AppliedFrames, IDreamIconOperation Operation)> _operations = new();

    /// <summary>
    /// Represents one of the icon states an icon is made of.
    /// </summary>
    public sealed class IconState {
        public int Frames;
        public readonly Dictionary<AtomDirection, List<IconFrame>> Directions = new();

        public IconState Copy() {
            var copy = new IconState { Frames = Frames };

            copy.Directions.EnsureCapacity(Directions.Count);
            foreach (var pair in Directions) {
                copy.Directions.Add(pair.Key, pair.Value);
            }

            return copy;
        }
    }

    /// <summary>
    /// Represents one of the icon frames an icon is made of.<br/>
    /// Contains everything needed to create a new DMI in <see cref="DreamIcon.GenerateDMI()"/>
    /// </summary>
    public sealed class IconFrame(Image<Rgba32>? image, ParsedDMIFrame dmiFrame, int width, int height) {
        /// <summary>
        /// The image this icon frame originally comes from<br/>
        /// Null if empty
        /// </summary>
        public readonly Image<Rgba32>? Image = image;

        /// <summary>
        /// The DMI information about this icon frame
        /// </summary>
        public readonly ParsedDMIFrame DMIFrame = dmiFrame;

        /// <summary>
        /// The size of the original icon frame
        /// </summary>
        public readonly int Width = width, Height = height;
    }

    public void CopyFrom(DreamIcon other) {
        Width = other.Width;
        Height = other.Height;

        States.Clear();
        States.EnsureCapacity(other.States.Count);
        foreach (var pair in other.States) {
            States.Add(pair.Key, pair.Value.Copy());
        }

        _operations.Clear();
        _operations.EnsureCapacity(other._operations.Count);
        foreach (var operation in other._operations) {
            _operations.Add(operation);
        }

        _cachedDMI = other._cachedDMI;
    }

    /// <summary>
    /// Generate a DMI using all the inserted icon states
    /// </summary>
    /// <remarks>The resulting DMI will consist of one long flat row of frames</remarks>
    /// <returns>The DreamResource containing the DMI and the ParsedDMIDescription used to construct it</returns>
    /// <exception cref="NotImplementedException">Using icon states of various sizes is unimplemented</exception>
    public IconResource GenerateDMI() {
        if (_cachedDMI != null)
            return _cachedDMI;

        var (dmiImage, newDescription) = RenderFrames();

        using var dmiImageStream = new MemoryStream();
        var pngTextData = new PngTextData("Description", newDescription.ExportAsText(), null, null);
        var pngMetadata = dmiImage.Metadata.GetPngMetadata();
        pngMetadata.TextData.Add(pngTextData);

        dmiImage.SaveAsPng(dmiImageStream, PngEncoder);

        IconResource newResource = resourceManager.CreateIconResource(dmiImageStream.GetBuffer(), dmiImage, newDescription);
        _cachedDMI = newResource;
        return _cachedDMI;
    }

    /// <summary>
    /// Draw every frame with all the operations applied, without creating a resource for it
    /// </summary>
    private (Image<Rgba32> Image, ParsedDMIDescription Description) RenderFrames() {
        if(Width == 0 && Height == 0)
           Width = Height = dreamManager.WorldInstance.IconSize;

        int frameCount = FrameCount;

        int frameWidth = Width, frameHeight = Height;
        if (frameCount == 0) { // No frames creates a blank world.icon_size square image
            frameWidth = dreamManager.WorldInstance.IconSize;
            frameHeight = dreamManager.WorldInstance.IconSize;
        }

        ParsedDMIDescription newDescription = new() {Width = frameWidth, Height = frameHeight};
        newDescription.States.EnsureCapacity(States.Count);

        int span = frameWidth * Math.Max(frameCount, 1);
        Rgba32[] pixels = PixelArrayPool.Rent(span * frameHeight);

        int currentFrame = 0;
        foreach (var iconStatePair in States) {
            var iconState = iconStatePair.Value;
            ParsedDMIState newState = new(iconStatePair.Key) { Loop = false, Rewind = false };

            newDescription.States.Add(newState.Name, newState);

            int exportedDirectionCount = DMIParser.GetExportedDirectionCount(iconState.Directions);
            for (int directionIndex = 0; directionIndex < exportedDirectionCount; directionIndex++) {
                AtomDirection direction = DMIParser.DMIFrameDirections[directionIndex];
                int firstFrame = currentFrame;

                currentFrame += iconState.Frames;
                if (!iconState.Directions.TryGetValue(direction, out var frames))
                    continue; // Blank frames

                var newFrames = DrawFrames(pixels, firstFrame, frames, direction);
                newState.Directions.Add(direction, newFrames);
            }
        }

        Image<Rgba32> dmiImage = Image.LoadPixelData<Rgba32>(pixels, span, frameHeight);

        PixelArrayPool.Return(pixels, clearArray: true);

        return (dmiImage, newDescription);
    }

    public void ApplyOperation(IDreamIconOperation operation) {
        operation.OnApply(this);

        // The operation gets applied to every current frame, but not any inserted after this
        _operations.Add( (FrameCount, operation) );
        _cachedDMI = null;
    }

    /// <summary>
    /// Resize every frame. Makes pixels bigger without smoothing them, but averages them when shrinking.
    /// </summary>
    public void Scale(int width, int height) {
        if (width is <= 0 or > MaxFrameSize || height is <= 0 or > MaxFrameSize)
            throw new ArgumentException("bad icon operation");

        var columns = GetScaleWeights(Width, width);
        var rows = GetScaleWeights(Height, height);

        RedrawFrames(width, height, (src, srcX, srcY, dst, dstX) => {
            for (int y = 0; y < height; y++) {
                var dstRow = dst.GetRowSpan(y).Slice(dstX, width);
                var (firstRow, rowWeights) = rows[y];

                if (width >= Width && height >= Height) { // Nothing to average
                    var srcRow = src.GetRowSpan(srcY + firstRow).Slice(srcX, Width);
                    for (int x = 0; x < width; x++)
                        dstRow[x] = srcRow[columns[x].First];
                    continue;
                }

                for (int x = 0; x < width; x++)
                    dstRow[x] = AveragePixels(src, srcX + columns[x].First, srcY + firstRow, columns[x].Weights, rowWeights);
            }
        });
    }

    private static Rgba32 AveragePixels(PixelAccessor<Rgba32> src, int left, int top, int[] columnWeights, int[] rowWeights) {
        // The weights of a pixel add up to at most the old width * the old height, so these can't overflow
        long r = 0, g = 0, b = 0, a = 0, total = 0, visible = 0;

        for (int row = 0; row < rowWeights.Length; row++) {
            var pixels = src.GetRowSpan(top + row).Slice(left, columnWeights.Length);

            for (int column = 0; column < pixels.Length; column++) {
                var pixel = pixels[column];
                long weight = (long)rowWeights[row] * columnWeights[column];

                total += weight;
                if (pixel.A == 0) // Fully transparent pixels don't affect the color
                    continue;

                visible += weight;
                a += pixel.A * weight;
                r += pixel.R * weight;
                g += pixel.G * weight;
                b += pixel.B * weight;
            }
        }

        return visible == 0 ? default : new Rgba32((byte)(r / visible), (byte)(g / visible), (byte)(b / visible), (byte)(a / total));
    }

    /// <summary>
    /// Cut a rectangle out of every frame. Positions start at 1 in the bottom left corner.
    /// Anything outside the current bounds becomes transparent.
    /// </summary>
    public void Crop(int x1, int y1, int x2, int y2) {
        if (x1 > x2)
            (x1, x2) = (x2, x1);
        if (y1 > y2)
            (y1, y2) = (y2, y1);

        if ((long)x2 - x1 >= MaxFrameSize || (long)y2 - y1 >= MaxFrameSize)
            throw new ArgumentException("bad icon operation");

        int width = x2 - x1 + 1, height = y2 - y1 + 1;
        int left = x1 - 1, top = Height - y2; // The top left corner of the new frame in the old one

        // The part of the new frame that the old one covers
        int startX = Math.Max(0, -left), endX = Math.Min(width, Width - left);
        int startY = Math.Max(0, -top), endY = Math.Min(height, Height - top);

        RedrawFrames(width, height, (src, srcX, srcY, dst, dstX) => {
            if (startX >= endX)
                return;

            for (int y = startY; y < endY; y++) {
                src.GetRowSpan(srcY + top + y).Slice(srcX + left + startX, endX - startX)
                    .CopyTo(dst.GetRowSpan(y)[(dstX + startX)..]);
            }
        });
    }

    /// <summary>
    /// For every row or column of a scaled frame, get which ones of the original frame it covers and how much of each
    /// </summary>
    private static (int First, int[] Weights)[] GetScaleWeights(int oldSize, int newSize) {
        var result = new (int First, int[] Weights)[newSize];

        for (int i = 0; i < newSize; i++) {
            if (newSize >= oldSize) {
                result[i] = ((int)((long)i * oldSize / newSize), [1]);
                continue;
            }

            // In units of 1/newSize of an original pixel, so that everything is a whole number
            long start = (long)i * oldSize, end = start + oldSize;
            int first = (int)(start / newSize), last = (int)((end - 1) / newSize);
            var weights = new int[last - first + 1];
            for (int j = first; j <= last; j++)
                weights[j - first] = (int)(Math.Min(end, (long)(j + 1) * newSize) - Math.Max(start, (long)j * newSize));

            result[i] = (first, weights);
        }

        return result;
    }

    /// <summary>
    /// Draws a frame at a new size. The new image starts out transparent.
    /// </summary>
    private delegate void DrawFrameDelegate(PixelAccessor<Rgba32> src, int srcX, int srcY, PixelAccessor<Rgba32> dst, int dstX);

    /// <summary>
    /// Replace every frame with one of another size
    /// </summary>
    private void RedrawFrames(int newWidth, int newHeight, DrawFrameDelegate drawFrame) {
        int frameCount = FrameCount;
        if (frameCount == 0) {
            Width = newWidth;
            Height = newHeight;
            return;
        }

        // The operations up to now were made for the old size, so apply them first
        var (oldImage, oldDescription) = _cachedDMI != null ? (_cachedDMI.Texture, _cachedDMI.DMI) : RenderFrames();
        var newImage = new Image<Rgba32>(newWidth * frameCount, newHeight);
        int frameX = 0;

        States.Clear();
        foreach (var (stateName, state) in oldDescription.States) {
            var newState = new IconState();

            foreach (var (direction, frames) in state.Directions) {
                var newFrames = new List<IconFrame>(frames.Length);

                foreach (var frame in frames) {
                    int dstX = frameX;
                    oldImage.ProcessPixelRows(newImage, (src, dst) => drawFrame(src, frame.X, frame.Y, dst, dstX));
                    newFrames.Add(new IconFrame(newImage, new ParsedDMIFrame {X = dstX, Y = 0, Delay = frame.Delay}, newWidth, newHeight));
                    frameX += newWidth;
                }

                newState.Directions.Add(direction, newFrames);
                newState.Frames = Math.Max(newState.Frames, newFrames.Count);
            }

            States.Add(stateName, newState);
        }

        if (_cachedDMI == null) // Nothing else uses it
            oldImage.Dispose();

        _operations.Clear();
        _cachedDMI = null;
        Width = newWidth;
        Height = newHeight;
    }

    public void InsertStates(IconResource icon, DreamValue state, DreamValue dir, DreamValue frame,
        bool isConstructor = false) {
        bool copyingAllDirs = !dir.TryGetValueAsInteger(out var dirVal);
        bool copyingAllStates = !state.TryGetValueAsString(out var copyingState);
        bool copyingAllFrames = !frame.TryGetValueAsInteger(out var copyingFrame);
        // TODO: Copy movement states?

        AtomDirection copyingDirection = (AtomDirection) dirVal;
        if (!Enum.IsDefined(copyingDirection) || copyingDirection == AtomDirection.None) {
            copyingAllDirs = true;
        }

        // The size of every state will be resized to match the largest state
        Width = Math.Max(Width, icon.DMI.Width);
        Height = Math.Max(Height, icon.DMI.Height);

        if (copyingAllStates) {
            foreach (var copyStateName in icon.DMI.States.Keys) {
                InsertState(icon, copyStateName, copyStateName,
                    copyingAllDirs ? null : copyingDirection, copyingAllFrames ? null : copyingFrame,
                    forceSouth: isConstructor);
            }
        } else {
            InsertState(icon, isConstructor ? string.Empty : copyingState!, copyingState!,
                copyingAllDirs ? null : copyingDirection, copyingAllFrames ? null : copyingFrame,
                forceSouth: isConstructor);
        }
    }

    private void InsertState(IconResource icon, string stateName, string copyingState, AtomDirection? dir = null,
        int? frame = null, bool forceSouth = false) {
        ParsedDMIState? inserting = icon.DMI.GetStateOrDefault(copyingState);
        if (inserting == null)
            return;

        var insertingDirections = inserting.GetFrames(dir, frame - 1, asSouth: forceSouth);

        if (!States.TryGetValue(stateName, out var iconState)) {
            iconState = new IconState();
        }

        foreach (var insertingPair in insertingDirections) {
            if (insertingPair.Value.Length == 0)
                continue;

            List<IconFrame> iconFrames = new(insertingPair.Value.Length);

            foreach (var dmiFrame in insertingPair.Value) {
                iconFrames.Add(new IconFrame(icon.Texture, dmiFrame, icon.DMI.Width, icon.DMI.Height));
            }

            iconState.Directions[insertingPair.Key] = iconFrames;
            iconState.Frames = Math.Max(iconState.Frames, iconFrames.Count);
        }

        // Only add the state if it contains any frames
        if (!States.ContainsKey(stateName) && iconState.Frames > 0) {
            States.Add(stateName, iconState);
        }

        _cachedDMI = null;
    }

    private ParsedDMIFrame[] DrawFrames(Rgba32[] pixels, int firstFrameIndex, List<IconFrame> frames, AtomDirection dir) {
        ParsedDMIFrame[] newFrames = new ParsedDMIFrame[frames.Count];
        int x = firstFrameIndex * Width;
        int imageSpan = FrameCount * Width;

        for (var frameIndex = 0; frameIndex < frames.Count; frameIndex++) {
            var frame = frames[frameIndex];

            newFrames[frameIndex] = new ParsedDMIFrame {X = x, Y = 0, Delay = frame.DMIFrame.Delay};
            if (frameIndex > frames.Count)
                continue; // Empty frame

            ParsedDMIFrame dmiFrame = frame.DMIFrame;
            Image<Rgba32>? image = frame.Image;
            int srcFrameX = dmiFrame.X, srcFrameY = dmiFrame.Y;
            if (image != null) {
                if (frame.Width != Width || frame.Height != Height) { // Resize the frame to match our size
                    // There is no way this is performant with a large number of frames...
                    // TODO: Try to reduce the amount of cloned images here somehow
                    image = image.Clone();
                    image.Mutate(mutator => {
                        mutator.Crop(new Rectangle(srcFrameX, srcFrameY, frame.Width, frame.Height));
                        mutator.Resize(Width, Height);
                        srcFrameX = 0;
                        srcFrameY = 0;
                    });
                }

                // Copy the frame from the original image to the new one
                image?.ProcessPixelRows(accessor => {
                    for (int y = 0; y < Height; y++) {
                        var rowSpan = accessor.GetRowSpan(srcFrameY + y);

                        for (int frameX = 0; frameX < Width; frameX++) {
                            int pixelLocation = (y * imageSpan) + x + frameX;

                            pixels[pixelLocation] = rowSpan[srcFrameX + frameX];
                        }
                    }
                });
            }

            foreach (var operation in _operations) {
                if (operation.AppliedFrames <= firstFrameIndex + frameIndex)
                    break; // operation.AppliedFrames should be in ascending order; we can quit now

                var bounds = UIBox2i.FromDimensions(x, 0, Width, Height);
                operation.Operation.ApplyToFrame(pixels, imageSpan, frameIndex, dir, bounds);
            }

            x += Width;
        }

        return newFrames;
    }
}

public interface IDreamIconOperation {
    /// <summary>
    /// Called before icon operations are processed.
    /// </summary>
    /// <param name="icon">The icon that's being operated on.</param>
    public void OnApply(DreamIcon icon);

    /// <summary>
    /// For every frame, in every direction, do this.
    /// </summary>
    /// <param name="pixels">A span of every pixel in the image sequence.</param>
    /// <param name="imageSpan">The width of the entire image sequence, in pixels.</param>
    /// <param name="frame">The index of the current frame.</param>
    /// <param name="dir">The current direction of the frame.</param>
    /// <param name="bounds">The width and height of a given frame.</param>
    public void ApplyToFrame(Rgba32[] pixels, int imageSpan, int frame, AtomDirection dir, UIBox2i bounds);
}

public abstract class DreamIconOperationBlend : IDreamIconOperation {
    // With the same values as the ICON_* defines in DMStandard
    public enum BlendType {
        Add = 0,
        Subtract = 1,
        Multiply = 2,
        Overlay = 3,
        And = 4,
        Or = 5,
        Underlay = 6
    }

    private readonly BlendType _type;
    private readonly int _xOffset, _yOffset;

    protected DreamIconOperationBlend(BlendType type, int xOffset, int yOffset) {
        _type = type;
        _xOffset = xOffset;
        _yOffset = yOffset;
    }

    public virtual void OnApply(DreamIcon icon) { }

    public virtual void ApplyToFrame(Rgba32[] pixels, int imageSpan, int frame, AtomDirection dir, UIBox2i bounds) {
        throw new NotImplementedException();
    }

    protected void BlendPixel(Rgba32[] pixels, int dstPixelPosition, Rgba32 src) {
        Rgba32 dst = pixels[dstPixelPosition];

        switch (_type) {
            case BlendType.And: // Byond for reasons known only to God does And as a copy of Add.
            case BlendType.Add: {
                pixels[dstPixelPosition].R = (byte)Math.Min(dst.R + src.R, byte.MaxValue);
                pixels[dstPixelPosition].G = (byte)Math.Min(dst.G + src.G, byte.MaxValue);
                pixels[dstPixelPosition].B = (byte)Math.Min(dst.B + src.B, byte.MaxValue);

                pixels[dstPixelPosition].A = (byte)Math.Round((dst.A * src.A)/255.0);
                break;
            }
            case BlendType.Subtract: {
                pixels[dstPixelPosition].R = (byte)Math.Max(dst.R - src.R, byte.MinValue);
                pixels[dstPixelPosition].G = (byte)Math.Max(dst.G - src.G, byte.MinValue);
                pixels[dstPixelPosition].B = (byte)Math.Max(dst.B - src.B, byte.MinValue);

                pixels[dstPixelPosition].A = (byte)Math.Round((dst.A * src.A)/255.0);
                break;
            }

            case BlendType.Multiply: {
                pixels[dstPixelPosition].R = (byte)Math.Round((double)dst.R * src.R / 0xFF); // It rounds!
                pixels[dstPixelPosition].G = (byte)Math.Round((double)dst.G * src.G / 0xFF);
                pixels[dstPixelPosition].B = (byte)Math.Round((double)dst.B * src.B / 0xFF);

                pixels[dstPixelPosition].A = (byte)Math.Round((double)dst.A * src.A / 0xFF);
                break;
            }

            case BlendType.Overlay: {
                // When overlaying onto 0 alpha, don't multiply the RGB values by alpha.
                if (dst.A == 0) {
                    pixels[dstPixelPosition].R = src.R;
                    pixels[dstPixelPosition].G = src.G;
                    pixels[dstPixelPosition].B = src.B;
                    pixels[dstPixelPosition].A = src.A;
                    break;
                }

                pixels[dstPixelPosition].R = (byte) Math.Round(dst.R + (src.R - dst.R) * src.A / 255.0);
                pixels[dstPixelPosition].G = (byte) Math.Round(dst.G + (src.G - dst.G) * src.A / 255.0);
                pixels[dstPixelPosition].B = (byte) Math.Round(dst.B + (src.B - dst.B) * src.A / 255.0);

                pixels[dstPixelPosition].A = (byte) Math.Round(dst.A + src.A - (dst.A * src.A)/255.0);
                break;
            }
            case BlendType.Underlay: {
                // Opposite of overlay
                (dst, src) = (src, dst);
                goto case BlendType.Overlay;
            }
            case BlendType.Or: {
                pixels[dstPixelPosition].R = (byte)(dst.R | src.R);
                pixels[dstPixelPosition].G = (byte)(dst.G | src.G);
                pixels[dstPixelPosition].B = (byte)(dst.B | src.B);

                pixels[dstPixelPosition].A = (byte) Math.Round(dst.A + src.A - (dst.A * src.A)/255.0);
                break;
            }
            default:
                throw new NotImplementedException($"Blend type {_type} not implemented");
        }
    }
}

public sealed class DreamIconOperationBlendImage : DreamIconOperationBlend {
    private readonly Image<Rgba32> _blending;
    private readonly ParsedDMIState? _blendingState;

    public DreamIconOperationBlendImage(BlendType type, int xOffset, int yOffset, DreamValue blending) : base(type, xOffset, yOffset) {
        //TODO: Find a way to get rid of this!
        var resourceManager = IoCManager.Resolve<DreamResourceManager>();

        if (!resourceManager.TryLoadIcon(blending, out var blendingIcon)) {
            throw new DMException($"Value {blending} is not a valid icon to blend");
        }

        _blending = blendingIcon.Texture;
        _blendingState = blendingIcon.DMI.States.Values.FirstOrDefault();
    }

    public override void OnApply(DreamIcon icon) {
        if (_blendingState == null)
            return;

        // If any states in the icon have less directions than the one we're blending onto it,
        // We give them the new directions.
        foreach (var state in icon.States.Values) {
            foreach (var dir in _blendingState.Directions.Keys) {
                if (!state.Directions.ContainsKey(dir)) { // Direction doesn't exist, add it
                    var newFrames = new List<DreamIcon.IconFrame>(state.Frames);

                    // Create the empty frames
                    for (int i = 0; i < state.Frames; i++) {
                        newFrames.Add(new(null, new ParsedDMIFrame(), icon.Width, icon.Height));
                    }

                    state.Directions.Add(dir, newFrames);
                }
            }
        }

        // TODO: We add frames too
    }

    public override void ApplyToFrame(Rgba32[] pixels, int imageSpan, int frame, AtomDirection dir, UIBox2i bounds) {
        if (_blendingState?.Directions.TryGetValue(dir, out var blendingDirFrames) is not true)
            return;
        if (blendingDirFrames.Length <= frame)
            return;

        var blendingFrame = blendingDirFrames[frame];

        // Use the smaller of the two sizes if they're different
        // TODO: 1,1 should be bottom left, not top left
        bounds = UIBox2i.FromDimensions(bounds.Left, bounds.Top, Math.Min(_blending.Width, bounds.Width),
            Math.Min(_blending.Height, bounds.Height));

        _blending.ProcessPixelRows(accessor => {
            // TODO: x & y offsets

            for (int y = bounds.Top; y < bounds.Bottom; y++) {
                var row = accessor.GetRowSpan(blendingFrame.Y + y - bounds.Top);

                for (int x = bounds.Left; x < bounds.Right; x++) {
                    int dstPixelPosition = (y * imageSpan) + x;
                    Rgba32 src = row[blendingFrame.X + x - bounds.Left];

                    BlendPixel(pixels, dstPixelPosition, src);
                }
            }
        });
    }
}

public sealed class DreamIconOperationBlendColor(DreamIconOperationBlend.BlendType type, int xOffset, int yOffset, Color color) : DreamIconOperationBlend(type, xOffset, yOffset) {
    private readonly Rgba32 _color = new(color.RByte, color.GByte, color.BByte, color.AByte);

    public override void ApplyToFrame(Rgba32[] pixels, int imageSpan, int frame, AtomDirection dir, UIBox2i bounds) {
        // TODO: x & y offsets

        for (int y = bounds.Top; y < bounds.Bottom; y++) {
            for (int x = bounds.Left; x < bounds.Right; x++) {
                int dstPixelPosition = (y * imageSpan) + x;

                BlendPixel(pixels, dstPixelPosition, _color);
            }
        }
    }
}

public sealed class DreamIconOperationDrawBox(Color rgb, Vector2i startPixel, Vector2i endPixel) : IDreamIconOperation {
    private readonly Rgba32 _color = new(rgb.RByte, rgb.GByte, rgb.BByte, rgb.AByte);
    private readonly Vector2i _bottomLeft = Vector2i.ComponentMin(startPixel, endPixel) - 1;
    private readonly Vector2i _topRight = Vector2i.ComponentMax(startPixel, endPixel);

    public void OnApply(DreamIcon icon) { }

    public void ApplyToFrame(Rgba32[] pixels, int imageSpan, int frame, AtomDirection dir, UIBox2i bounds) {
        // FIXME: This stuff can definitely be calculated once/ahead of time but we can't guarantee this in OnApply
        var left = Math.Max(_bottomLeft.X, bounds.Left);
        var top = Math.Max(bounds.Bottom - (_topRight.Y - bounds.Top), bounds.Top);
        var right = Math.Min(_topRight.X, bounds.Right);
        var bottom = Math.Min(bounds.Bottom - (_bottomLeft.Y - bounds.Top), bounds.Bottom);

        if (left > right || top > bottom)
            return; // The box is entirely outside this frame's bounds; nothing to draw

        var workingBounds = new UIBox2i(left, top, right, bottom);

        var endPosY = Math.Min(bounds.Bottom, workingBounds.Bottom);
        var endPosX = Math.Min(bounds.Right, workingBounds.Right);

        for (int y = workingBounds.Top; y < endPosY; y++) {
            for (int x = workingBounds.Left; x < endPosX; x++) {
                int dstPixelPosition = (y * imageSpan) + x;

                pixels[dstPixelPosition].FromRgba32(_color);
            }
        }
    }
}

public sealed class DreamIconOperationFlip(bool flipVertical, bool flipHorizontal) : IDreamIconOperation {
    public void OnApply(DreamIcon icon) { }

    public void ApplyToFrame(Rgba32[] pixels, int imageSpan, int frame, AtomDirection dir, UIBox2i bounds) {
        //copy step
        Rgba32[] referencePixels = new Rgba32[bounds.Width * bounds.Height];
        int i = 0;
        for (int y = bounds.Top; y < bounds.Bottom; y++) {
            for (int x = bounds.Left; x < bounds.Right; x++) {
                int dstPixelPosition = (y * imageSpan) + x;

                referencePixels[i++] = pixels[dstPixelPosition];
            }
        }

        // flip step
        for (int y = bounds.Top; y < bounds.Bottom; y++) {
            var relativeY = y - bounds.Top;
            int verticalIndex = !flipVertical ? relativeY : (bounds.Height - 1) - relativeY;

            for (int x = bounds.Left; x < bounds.Right; x++) {
                var relativeX = x - bounds.Left;
                int horizontalIndex = !flipHorizontal ? relativeX : (bounds.Width - 1) - relativeX;

                int dstPixelPosition = (y * imageSpan) + x;
                int refPixelPosition = verticalIndex * bounds.Width + horizontalIndex;
                pixels[dstPixelPosition] = referencePixels[refPixelPosition];
            }
        }
    }
}

public sealed class DreamIconOperationMapColors(Matrix4x4 colorMatrix, Vector4 vec0, bool calculateTransparency) : IDreamIconOperation {
    private readonly Vector4 _maxBytes = new(byte.MaxValue);
    private readonly Vector4 _vecR = colorMatrix[0];
    private readonly Vector4 _vecG = colorMatrix[1];
    private readonly Vector4 _vecB = colorMatrix[2];
    private readonly Vector4 _vecA = colorMatrix[3];

    private static Vector4 GenerateColor(Vector4 vec, byte strength) => vec * strength / byte.MaxValue;

    public void OnApply(DreamIcon icon) { }

    public void ApplyToFrame(Rgba32[] pixels, int imageSpan, int frame, AtomDirection dir, UIBox2i bounds) {
        for (int y = bounds.Top; y < bounds.Bottom; y++) {
            for (int x = bounds.Left; x < bounds.Right; x++) {
                int dstPixelPosition = (y * imageSpan) + x;
                var pixelData = pixels[dstPixelPosition];

                Vector4 finalVec = new(0);

                finalVec += GenerateColor(_vecR, pixelData.R);
                finalVec += GenerateColor(_vecG, pixelData.G);
                finalVec += GenerateColor(_vecB, pixelData.B);
                finalVec += GenerateColor(_vecA, pixelData.A);
                finalVec += vec0;

                // Noting that MapColors preserves pixel color even if the pixel becomes transparent (this is probably a BYOND bug)
                Rgba32 finalPixel = new(Vector4.Clamp(finalVec, Vector4.Zero, _maxBytes));
                if(!calculateTransparency)
                    finalPixel.A = pixelData.A;

                pixels[dstPixelPosition] = finalPixel;
            }
        }
    }
}

public sealed class DreamIconOperationSetIntensity(float intensityR, float intensityG, float intensityB) : IDreamIconOperation {
    public void OnApply(DreamIcon icon) { }

    public void ApplyToFrame(Rgba32[] pixels, int imageSpan, int frame, AtomDirection dir, UIBox2i bounds) {
        for (int y = bounds.Top; y < bounds.Bottom; y++) {
            for (int x = bounds.Left; x < bounds.Right; x++) {
                int dstPixelPosition = (y * imageSpan) + x;

                // Assumes that RGB are positive floats
                ref var pixelData = ref pixels[dstPixelPosition];
                pixelData.R = (byte)Math.Min(MathF.Round(pixelData.R * intensityR), byte.MaxValue);
                pixelData.G = (byte)Math.Min(MathF.Round(pixelData.G * intensityG), byte.MaxValue);
                pixelData.B = (byte)Math.Min(MathF.Round(pixelData.B * intensityB), byte.MaxValue);
            }
        }
    }
}

public sealed class DreamIconOperationShift(Vector2i shift, bool wrap) : IDreamIconOperation {
    public void OnApply(DreamIcon icon) { }

    public void ApplyToFrame(Rgba32[] pixels, int imageSpan, int frame, AtomDirection dir, UIBox2i bounds) {
        //copy step
        Rgba32[] referencePixels = new Rgba32[bounds.Width * bounds.Height];
        int i = 0;
        for (int y = bounds.Top; y < bounds.Bottom; y++) {
            for (int x = bounds.Left; x < bounds.Right; x++) {
                int dstPixelPosition = (y * imageSpan) + x;

                referencePixels[i++] = pixels[dstPixelPosition];
            }
        }

        // shift step
        int shiftY = wrap ? shift.Y % bounds.Height : Math.Clamp(shift.Y, -bounds.Height, bounds.Height);
        int shiftX = wrap ? shift.X % bounds.Width : Math.Clamp(shift.X, -bounds.Width, bounds.Width);

        for (int y = bounds.Top; y < bounds.Bottom; y++) {
            bool wrappingY = false;
            var relativeY = y - bounds.Top + shiftY; // this one is backwards because icons are top to bottom in RT
            if(relativeY < bounds.Top) {
                relativeY += bounds.Height;
                wrappingY = true;
            } else if (relativeY >= bounds.Bottom) {
                relativeY -= bounds.Height;
                wrappingY = true;
            }

            for (int x = bounds.Left; x < bounds.Right; x++) {
                bool wrappingX = false;
                var relativeX = x - bounds.Left - shiftX;
                if(relativeX < bounds.Left) {
                    relativeX += bounds.Width;
                    wrappingX = true;
                } else if (relativeX >= bounds.Right) {
                    relativeX -= bounds.Width;
                    wrappingX = true;
                }

                Rgba32 pickedColor;

                if(!wrap && (wrappingY || wrappingX)) {
                    pickedColor = default; // transparent
                } else {
                    int refPixelPosition = relativeY * bounds.Width + relativeX;
                    pickedColor = referencePixels[refPixelPosition];
                }

                int dstPixelPosition = (y * imageSpan) + x;
                pixels[dstPixelPosition] = pickedColor;
            }
        }
    }
}

public sealed class DreamIconOperationSwapColor(Color oldColor, Color newColor, bool considerAlpha) : IDreamIconOperation {
    private readonly bool _onlyTransparency = oldColor.A <= 0;
    private readonly Rgba32 _searchValue = new(oldColor.RByte, oldColor.GByte, oldColor.BByte, oldColor.AByte);
    private readonly Rgba32 _replaceValue = newColor.A > 0 ? new(newColor.RByte, newColor.GByte, newColor.BByte, newColor.AByte) : default;

    public void OnApply(DreamIcon icon) { }

    public void ApplyToFrame(Rgba32[] pixels, int imageSpan, int frame, AtomDirection dir, UIBox2i bounds) {
        for (int y = bounds.Top; y < bounds.Bottom; y++) {
            for (int x = bounds.Left; x < bounds.Right; x++) {
                int dstPixelPosition = (y * imageSpan) + x;
                ref var pixelData = ref pixels[dstPixelPosition];

                if(_onlyTransparency) {
                    if(pixelData.A != 0)
                        continue;
                } else if(pixelData.Rgb != _searchValue.Rgb || (considerAlpha && pixelData.A != _searchValue.A))
                    continue;

                pixelData.R = _replaceValue.R;
                pixelData.G = _replaceValue.G;
                pixelData.B = _replaceValue.B;
                if(considerAlpha || _replaceValue.A == 0) {
                    pixelData.A = _replaceValue.A;
                }
            }
        }
    }
}

public sealed class DreamIconOperationTurn(float angle) : IDreamIconOperation {
    // TODO: Figure out the rotation algorithm which is going to be a PITA while respecting clean room design
    // For now this is just gonna rotate in 90 degree intervals
    private int _degrees;

    public void OnApply(DreamIcon icon) {
        _degrees = (int)Math.Round((angle % 360) / 90, MidpointRounding.AwayFromZero) * 90;
        if(_degrees < 0)
            _degrees += 360;
    }

    public void ApplyToFrame(Rgba32[] pixels, int imageSpan, int frame, AtomDirection dir, UIBox2i bounds) {
        // I'm not gonna lie I just looked this up and translated it from JS, far from a math buff
        int size = bounds.Width;
        var copy = new Rgba32[size, size];
        for (int y = bounds.Top; y < bounds.Bottom; y++) {
            for (int x = bounds.Left; x < bounds.Right; x++) {
                int dstPixelPosition = (y * imageSpan) + x;

                copy[y, x] = pixels[dstPixelPosition];
            }
        }

        // We assume bounds is a square
        for (int y = bounds.Top; y < bounds.Bottom; y++) {
            for (int x = bounds.Left; x < bounds.Right; x++) {
                int dstPixelPosition = (y * imageSpan) + x;

                pixels[dstPixelPosition] = _degrees switch {
                    90 => copy[size - 1 - x, y],
                    180 => copy[size - 1 - y, size - 1 - x],
                    270 => copy[x, size - 1 - y],
                    _ => copy[y, x]
                };
            }
        }
    }
}
