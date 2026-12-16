using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(RawImage))]
public class GifPlayerUI : MonoBehaviour
{
    [Tooltip("拡張子を .bytes に変えたGIFファイルを入れる")]
    [SerializeField] private TextAsset gifBytesFile;
    [SerializeField] private float defaultFrameDelay = 0.08f;

    private RawImage targetRawImage;
    private List<Texture2D> frames = new List<Texture2D>();
    private List<float> frameDelays = new List<float>();
    private int currentFrame = 0;
    private float timer = 0f;

    private void Awake()
    {
        targetRawImage = GetComponent<RawImage>();
        if (gifBytesFile != null)
        {
            LoadGif(gifBytesFile.bytes);
        }
    }

    public void SetGif(TextAsset newGifBytes)
    {
        gifBytesFile = newGifBytes;
        if (gifBytesFile != null)
        {
            LoadGif(gifBytesFile.bytes);
        }
    }

    private void Update()
    {
        if (frames.Count <= 1) return;

        timer += Time.deltaTime;
        float delay = frameDelays[currentFrame];
        if (timer >= delay)
        {
            timer -= delay;
            currentFrame = (currentFrame + 1) % frames.Count;
            targetRawImage.texture = frames[currentFrame];
        }
    }

    private void LoadGif(byte[] data)
    {
        foreach (var tex in frames)
        {
            if (tex != null) Destroy(tex);
        }
        frames.Clear();
        frameDelays.Clear();
        currentFrame = 0;
        timer = 0f;

        if (data == null || data.Length < 13) return;

        int width = data[6] | (data[7] << 8);
        int height = data[8] | (data[9] << 8);
        int packed = data[10];
        bool hasGct = (packed & 0x80) != 0;
        int gctSize = 3 * (1 << ((packed & 0x07) + 1));

        int pos = 13;
        Color32[] globalPalette = null;
        if (hasGct)
        {
            globalPalette = ReadPalette(data, pos, gctSize / 3);
            pos += gctSize;
        }

        Color32[] canvas = new Color32[width * height];
        Color32[] prevCanvas = new Color32[width * height];
        float nextDelay = defaultFrameDelay;
        int transparentIndex = -1;
        int disposalMethod = 0;

        while (pos < data.Length)
        {
            byte blockType = data[pos++];
            if (blockType == 0x3B) break; // Trailer

            if (blockType == 0x21) // Extension
            {
                if (pos >= data.Length) break;
                byte label = data[pos++];
                if (label == 0xF9 && pos + 5 < data.Length) // Graphic Control Extension
                {
                    int blockSize = data[pos++];
                    int gcePacked = data[pos];
                    disposalMethod = (gcePacked >> 2) & 0x07;
                    bool hasTrans = (gcePacked & 0x01) != 0;
                    int delayCs = data[pos + 1] | (data[pos + 2] << 8);
                    nextDelay = delayCs > 0 ? delayCs * 0.01f : defaultFrameDelay;
                    transparentIndex = hasTrans ? data[pos + 3] : -1;
                    pos += blockSize;
                    if (pos < data.Length && data[pos] == 0) pos++;
                }
                else
                {
                    while (pos < data.Length)
                    {
                        int subSize = data[pos++];
                        if (subSize == 0) break;
                        pos += subSize;
                    }
                }
            }
            else if (blockType == 0x2C && pos + 9 <= data.Length) // Image Descriptor
            {
                int left = data[pos] | (data[pos + 1] << 8);
                int top = data[pos + 2] | (data[pos + 3] << 8);
                int imgW = data[pos + 4] | (data[pos + 5] << 8);
                int imgH = data[pos + 6] | (data[pos + 7] << 8);
                int imgPacked = data[pos + 8];
                pos += 9;

                bool hasLct = (imgPacked & 0x80) != 0;
                bool interlaced = (imgPacked & 0x40) != 0;
                Color32[] palette = globalPalette;

                if (hasLct)
                {
                    int lctCount = 1 << ((imgPacked & 0x07) + 1);
                    palette = ReadPalette(data, pos, lctCount);
                    pos += lctCount * 3;
                }

                if (pos >= data.Length) break;
                int lzwMinCodeSize = data[pos++];
                List<byte> compressed = new List<byte>();
                while (pos < data.Length)
                {
                    int subSize = data[pos++];
                    if (subSize == 0) break;
                    for (int i = 0; i < subSize && pos < data.Length; i++)
                    {
                        compressed.Add(data[pos++]);
                    }
                }

                if (disposalMethod == 3)
                {
                    System.Array.Copy(canvas, prevCanvas, canvas.Length);
                }

                byte[] indices = DecodeLzw(compressed.ToArray(), lzwMinCodeSize, imgW * imgH);
                if (palette != null && indices != null)
                {
                    int idx = 0;
                    int[] passStart = { 0, 4, 2, 1 };
                    int[] passStep = { 8, 8, 4, 2 };
                    int passes = interlaced ? 4 : 1;

                    for (int p = 0; p < passes; p++)
                    {
                        int yStart = interlaced ? passStart[p] : 0;
                        int yStep = interlaced ? passStep[p] : 1;
                        for (int y = yStart; y < imgH; y += yStep)
                        {
                            for (int x = 0; x < imgW; x++)
                            {
                                if (idx >= indices.Length) break;
                                int colorIdx = indices[idx++];
                                if (colorIdx != transparentIndex && colorIdx < palette.Length)
                                {
                                    int cx = left + x;
                                    int cy = top + y;
                                    if (cx >= 0 && cx < width && cy >= 0 && cy < height)
                                    {
                                        canvas[(height - 1 - cy) * width + cx] = palette[colorIdx];
                                    }
                                }
                            }
                        }
                    }
                }

                Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
                tex.SetPixels32(canvas);
                tex.Apply();
                frames.Add(tex);
                frameDelays.Add(nextDelay);

                if (disposalMethod == 2)
                {
                    for (int y = 0; y < imgH; y++)
                    {
                        for (int x = 0; x < imgW; x++)
                        {
                            int cx = left + x;
                            int cy = top + y;
                            if (cx >= 0 && cx < width && cy >= 0 && cy < height)
                            {
                                canvas[(height - 1 - cy) * width + cx] = new Color32(0, 0, 0, 0);
                            }
                        }
                    }
                }
                else if (disposalMethod == 3)
                {
                    System.Array.Copy(prevCanvas, canvas, canvas.Length);
                }

                disposalMethod = 0;
                transparentIndex = -1;
            }
        }

        if (frames.Count > 0 && targetRawImage != null)
        {
            targetRawImage.texture = frames[0];
        }
    }

    private Color32[] ReadPalette(byte[] data, int offset, int count)
    {
        Color32[] pal = new Color32[count];
        for (int i = 0; i < count && offset + i * 3 + 2 < data.Length; i++)
        {
            pal[i] = new Color32(data[offset + i * 3], data[offset + i * 3 + 1], data[offset + i * 3 + 2], 255);
        }
        return pal;
    }

    private byte[] DecodeLzw(byte[] compressed, int minCodeSize, int expectedPixels)
    {
        int clearCode = 1 << minCodeSize;
        int endCode = clearCode + 1;
        int codeSize = minCodeSize + 1;
        int nextCode = endCode + 1;

        int[] prefix = new int[4096];
        byte[] suffix = new byte[4096];
        byte[] stack = new byte[4096];

        for (int i = 0; i < clearCode; i++)
        {
            prefix[i] = -1;
            suffix[i] = (byte)i;
        }

        byte[] output = new byte[expectedPixels];
        int outPos = 0;
        int bitBuf = 0;
        int bitCount = 0;
        int bytePos = 0;
        int oldCode = -1;

        while (outPos < expectedPixels)
        {
            while (bitCount < codeSize && bytePos < compressed.Length)
            {
                bitBuf |= compressed[bytePos++] << bitCount;
                bitCount += 8;
            }
            if (bitCount < codeSize) break;

            int code = bitBuf & ((1 << codeSize) - 1);
            bitBuf >>= codeSize;
            bitCount -= codeSize;

            if (code == clearCode)
            {
                codeSize = minCodeSize + 1;
                nextCode = endCode + 1;
                oldCode = -1;
                continue;
            }
            if (code == endCode) break;

            int inCode = code;
            int stackTop = 0;

            if (code >= nextCode)
            {
                if (oldCode < 0) break;
                stack[stackTop++] = stack[0];
                code = oldCode;
            }

            while (code >= clearCode && code < 4096 && stackTop < 4096)
            {
                stack[stackTop++] = suffix[code];
                code = prefix[code];
            }
            stack[stackTop++] = suffix[code];
            byte firstChar = suffix[code];
            stack[0] = firstChar;

            if (oldCode >= 0 && nextCode < 4096)
            {
                prefix[nextCode] = oldCode;
                suffix[nextCode] = firstChar;
                nextCode++;
                if (nextCode >= (1 << codeSize) && codeSize < 12)
                {
                    codeSize++;
                }
            }
            oldCode = inCode;

            for (int i = stackTop - 1; i >= 0 && outPos < expectedPixels; i--)
            {
                output[outPos++] = stack[i];
            }
        }
        return output;
    }
}