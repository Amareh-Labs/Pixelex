using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace PixelexPromo
{
    #region MediaFoundation COM
    [ComImport, InterfaceType(ComInterfaceType.InterfaceIsIUnknown), Guid("2cd2d921-c447-44a7-a13c-4adabfc247e3")]
    interface IMFAttributes
    {
        void GetItem(); void GetItemType(); void CompareItem(); void Compare();
        void GetUINT32(ref Guid guidKey, out uint punValue);
        void GetUINT64(); void GetDouble(); void GetGUID(); void GetStringLength(); void GetString(); void GetAllocatedString();
        void GetBlobSize(); void GetBlob(); void GetAllocatedBlob(); void GetUnknown();
        void SetItem(); void DeleteItem(); void DeleteAllItems();
        void SetUINT32(ref Guid guidKey, uint unValue);
        void SetUINT64(ref Guid guidKey, ulong unValue);
        void SetDouble();
        void SetGUID(ref Guid guidKey, ref Guid guidValue);
        void SetString(); void SetBlob(); void SetUnknown(); void LockStore(); void UnlockStore();
        void GetCount(); void GetItemByIndex(); void CopyAllItems();
    }

    [ComImport, InterfaceType(ComInterfaceType.InterfaceIsIUnknown), Guid("44ae0fa8-ea31-4109-8d2e-4cae4997c555")]
    interface IMFMediaType : IMFAttributes
    {
        new void GetItem(); new void GetItemType(); new void CompareItem(); new void Compare();
        new void GetUINT32(ref Guid guidKey, out uint punValue);
        new void GetUINT64(); new void GetDouble(); new void GetGUID(); new void GetStringLength(); new void GetString(); new void GetAllocatedString();
        new void GetBlobSize(); new void GetBlob(); new void GetAllocatedBlob(); new void GetUnknown();
        new void SetItem(); new void DeleteItem(); new void DeleteAllItems();
        new void SetUINT32(ref Guid guidKey, uint unValue);
        new void SetUINT64(ref Guid guidKey, ulong unValue);
        new void SetDouble();
        new void SetGUID(ref Guid guidKey, ref Guid guidValue);
        new void SetString(); new void SetBlob(); new void SetUnknown(); new void LockStore(); new void UnlockStore();
        new void GetCount(); new void GetItemByIndex(); new void CopyAllItems();
    }

    [ComImport, InterfaceType(ComInterfaceType.InterfaceIsIUnknown), Guid("045FA593-8799-42b8-BC8D-8968C6453507")]
    interface IMFMediaBuffer
    {
        void Lock(out IntPtr ppbBuffer, out uint pcbMaxLength, out uint pcbCurrentLength);
        void Unlock();
        void GetCurrentLength(out uint pcbCurrentLength);
        void SetCurrentLength(uint cbCurrentLength);
        void GetMaxLength(out uint pcbMaxLength);
    }

    [ComImport, InterfaceType(ComInterfaceType.InterfaceIsIUnknown), Guid("c40a00f2-b93a-4d80-ae8c-5a1c634f58e4")]
    interface IMFSample : IMFAttributes
    {
        new void GetItem(); new void GetItemType(); new void CompareItem(); new void Compare();
        new void GetUINT32(ref Guid guidKey, out uint punValue);
        new void GetUINT64(); new void GetDouble(); new void GetGUID(); new void GetStringLength(); new void GetString(); new void GetAllocatedString();
        new void GetBlobSize(); new void GetBlob(); new void GetAllocatedBlob(); new void GetUnknown();
        new void SetItem(); new void DeleteItem(); new void DeleteAllItems();
        new void SetUINT32(ref Guid guidKey, uint unValue);
        new void SetUINT64(ref Guid guidKey, ulong unValue);
        new void SetDouble();
        new void SetGUID(ref Guid guidKey, ref Guid guidValue);
        new void SetString(); new void SetBlob(); new void SetUnknown(); new void LockStore(); new void UnlockStore();
        new void GetCount(); new void GetItemByIndex(); new void CopyAllItems();
        void GetSampleFlags(out uint pdwSampleFlags);
        void SetSampleFlags(uint dwSampleFlags);
        void GetSampleTime(out long phnsSampleTime);
        void SetSampleTime(long hnsSampleTime);
        void GetSampleDuration(out long phnsSampleDuration);
        void SetSampleDuration(long hnsSampleDuration);
        void GetBufferCount(out uint pdwBufferCount);
        void GetBufferByIndex(uint dwIndex, out IMFMediaBuffer ppBuffer);
        void ConvertToContiguousBuffer(out IMFMediaBuffer ppBuffer);
        void AddBuffer(IMFMediaBuffer pBuffer);
    }

    [ComImport, InterfaceType(ComInterfaceType.InterfaceIsIUnknown), Guid("3137f1cd-fe5e-4805-a5d8-fb477448cb3d")]
    interface IMFSinkWriter
    {
        void AddStream(IMFMediaType pTargetMediaType, out uint pdwStreamIndex);
        void SetInputMediaType(uint dwStreamIndex, IMFMediaType pInputMediaType, IMFAttributes pEncodingParameters);
        void BeginWriting();
        void WriteSample(uint dwStreamIndex, IMFSample pSample);
        void SendStreamTick(); void PlaceMarker(); void NotifyEndOfSegment(); void Flush();
        void Finalize();
    }
    #endregion

    internal sealed class Ripple
    {
        public float X, Y, Progress;
    }

    internal static class PromoApp
    {
        private const int W = 1920;
        private const int H = 1080;
        private const int Fps = 60;
        private const float TotalSec = 18.0f;

        [DllImport("mfplat.dll")] static extern int MFStartup(uint version, uint dwFlags);
        [DllImport("mfplat.dll")] static extern int MFShutdown();
        [DllImport("mfplat.dll")] static extern int MFCreateMediaType(out IMFMediaType ppMFType);
        [DllImport("mfplat.dll")] static extern int MFCreateMemoryBuffer(uint cbMaxLength, out IMFMediaBuffer ppBuffer);
        [DllImport("mfplat.dll")] static extern int MFCreateSample(out IMFSample ppIMFSample);
        [DllImport("mfplat.dll")] static extern int MFCreateAttributes(out IMFAttributes ppMFAttributes, uint cInitialSize);
        [DllImport("mfreadwrite.dll", CharSet = CharSet.Unicode)]
        static extern int MFCreateSinkWriterFromURL(string pwszOutputURL, IntPtr pByteStream, IMFAttributes pAttributes, out IMFSinkWriter ppSinkWriter);

        static readonly Guid MF_MT_MAJOR_TYPE = new Guid("48eba18e-f8c9-4687-bf11-0a74c9f96a8f");
        static readonly Guid MF_MT_SUBTYPE = new Guid("f7e34c9a-42e8-4714-b74b-cb29d72c35e5");
        static readonly Guid MF_MT_AVG_BITRATE = new Guid("20332624-fb0d-4d9e-bd0d-cbf6786c102e");
        static readonly Guid MF_MT_INTERLACE_MODE = new Guid("e2724bb8-e676-4806-b4b2-a8d6efb44ccd");
        static readonly Guid MF_MT_FRAME_SIZE = new Guid("1652c33d-d6b2-4012-b834-72030849a37d");
        static readonly Guid MF_MT_FRAME_RATE = new Guid("c459a2e8-3d2c-4e44-b132-fee5156c7bb0");
        static readonly Guid MF_MT_PIXEL_ASPECT_RATIO = new Guid("c6376a1e-8d0a-4027-be45-6d9a0ad39bb6");
        static readonly Guid MF_MT_DEFAULT_STRIDE = new Guid("644b4e48-1e02-4516-b0eb-f01ca9d49ac5");
        static readonly Guid MF_READWRITE_ENABLE_HARDWARE_TRANSFORMS = new Guid("a634a91c-822b-41b9-a494-4de4643612b0");

        static readonly Guid MFMediaType_Video = new Guid("73646976-0000-0010-8000-00AA00389B71");
        static readonly Guid MFVideoFormat_H264 = new Guid("34363248-0000-0010-8000-00AA00389B71");
        static readonly Guid MFVideoFormat_RGB32 = new Guid("00000016-0000-0010-8000-00AA00389B71");

        private static string _displayFont = "Segoe UI";
        private static string _bodyFont = "Segoe UI";
        private static string _monoFont = "Consolas";

        private static readonly Color PurpleDeep = Color.FromArgb(14, 7, 26);
        private static readonly Color PurpleBright = Color.FromArgb(168, 85, 247);
        private static readonly Color PurpleLight = Color.FromArgb(216, 180, 254);
        private static readonly Color PurpleNeon = Color.FromArgb(192, 132, 252);

        private static ulong Pack(uint hi, uint lo) { return ((ulong)hi << 32) | lo; }

        [STAThread]
        static void Main(string[] args)
        {
            ResolveFonts();

            string exePath = Path.GetFullPath(@"dist\Pixelex_Portable_Windows.exe");
            string outMp4 = Path.GetFullPath(@"assets\pixelex-promo.mp4");
            if (args != null && args.Length > 0) outMp4 = Path.GetFullPath(args[0]);

            Console.WriteLine("Capturing real Pixelex UI snapshots (Violet Dusk)...");
            Bitmap uiRing = CaptureRealUi(exePath, "violet-dusk", 2, 1.0f);
            Bitmap uiGlass = CaptureRealUi(exePath, "violet-dusk", 1, 1.0f);
            Bitmap uiFilled = CaptureRealUi(exePath, "violet-dusk", 0, 1.0f);
            Bitmap uiBigHalo = CaptureRealUi(exePath, "violet-dusk", 0, 1.35f);

            Console.WriteLine("Encoding 1080p 60fps Purple Promo Video -> " + outMp4);
            EncodeVideo(outMp4, uiRing, uiGlass, uiFilled, uiBigHalo);

            uiRing.Dispose();
            uiGlass.Dispose();
            uiFilled.Dispose();
            uiBigHalo.Dispose();

            Console.WriteLine("Done! Size=" + new FileInfo(outMp4).Length + " bytes");
        }

        private static void ResolveFonts()
        {
            var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            using (var fc = new InstalledFontCollection())
            {
                for (int i = 0; i < fc.Families.Length; i++) set.Add(fc.Families[i].Name);
            }
            if (set.Contains("Segoe UI Variable Display")) _displayFont = "Segoe UI Variable Display";
            else if (set.Contains("Bahnschrift")) _displayFont = "Bahnschrift";
            if (set.Contains("Segoe UI Variable Text")) _bodyFont = "Segoe UI Variable Text";
            if (set.Contains("Cascadia Mono")) _monoFont = "Cascadia Mono";
        }

        private static Bitmap CaptureRealUi(string exePath, string themeId, int fillStyleIdx, float haloOpacity)
        {
            Assembly asm = Assembly.LoadFrom(exePath);
            Type tSettings = asm.GetType("Pixelex.CursorSettings");
            Type tForm = asm.GetType("Pixelex.SettingsForm");

            object settings = Activator.CreateInstance(tSettings);
            tSettings.GetProperty("ThemeId").SetValue(settings, themeId, null);
            tSettings.GetProperty("HaloOpacity").SetValue(settings, haloOpacity, null);
            Type tFillEnum = asm.GetType("Pixelex.CursorFillStyle");
            tSettings.GetProperty("FillStyle").SetValue(settings, Enum.ToObject(tFillEnum, fillStyleIdx), null);

            Form sf = (Form)Activator.CreateInstance(tForm, new object[] { settings, exePath });
            sf.ShowInTaskbar = false;
            sf.StartPosition = FormStartPosition.Manual;
            sf.Location = new Point(-32000, -32000);
            sf.Show();
            sf.Refresh();
            Application.DoEvents();

            Bitmap bmp = new Bitmap(sf.Width, sf.Height, PixelFormat.Format32bppArgb);
            sf.DrawToBitmap(bmp, new Rectangle(0, 0, sf.Width, sf.Height));
            sf.Close();
            sf.Dispose();

            Color sample = bmp.GetPixel(150, 30);
            Console.WriteLine("  Captured UI ({0}, fill={1}): sample=(R={2},G={3},B={4})", themeId, fillStyleIdx, sample.R, sample.G, sample.B);
            return bmp;
        }

        private static void EncodeVideo(string outPath, Bitmap uiRing, Bitmap uiGlass, Bitmap uiFilled, Bitmap uiBigHalo)
        {
            if (File.Exists(outPath)) File.Delete(outPath);

            MFStartup(0x00020070, 0);
            IMFAttributes attr; MFCreateAttributes(out attr, 1);
            Guid gHw = MF_READWRITE_ENABLE_HARDWARE_TRANSFORMS;
            attr.SetUINT32(ref gHw, 1);

            IMFSinkWriter writer;
            MFCreateSinkWriterFromURL(outPath, IntPtr.Zero, attr, out writer);

            IMFMediaType outType; MFCreateMediaType(out outType);
            Guid gMaj = MF_MT_MAJOR_TYPE, gSub = MF_MT_SUBTYPE, gBr = MF_MT_AVG_BITRATE, gInt = MF_MT_INTERLACE_MODE;
            Guid gFs = MF_MT_FRAME_SIZE, gFr = MF_MT_FRAME_RATE, gPar = MF_MT_PIXEL_ASPECT_RATIO, gStride = MF_MT_DEFAULT_STRIDE;
            Guid vMaj = MFMediaType_Video, vH264 = MFVideoFormat_H264, vRgb = MFVideoFormat_RGB32;

            outType.SetGUID(ref gMaj, ref vMaj);
            outType.SetGUID(ref gSub, ref vH264);
            outType.SetUINT32(ref gBr, 14000000);
            outType.SetUINT32(ref gInt, 2);
            outType.SetUINT64(ref gFs, Pack(W, H));
            outType.SetUINT64(ref gFr, Pack(Fps, 1));
            outType.SetUINT64(ref gPar, Pack(1, 1));
            uint streamIdx;
            writer.AddStream(outType, out streamIdx);

            IMFMediaType inType; MFCreateMediaType(out inType);
            inType.SetGUID(ref gMaj, ref vMaj);
            inType.SetGUID(ref gSub, ref vRgb);
            inType.SetUINT32(ref gInt, 2);
            inType.SetUINT64(ref gFs, Pack(W, H));
            inType.SetUINT64(ref gFr, Pack(Fps, 1));
            inType.SetUINT64(ref gPar, Pack(1, 1));
            writer.SetInputMediaType(streamIdx, inType, null);

            writer.BeginWriting();

            int totalFrames = (int)(TotalSec * Fps);
            uint bufLen = (uint)(W * H * 4);
            long frameDur = 10000000L / Fps;
            byte[] rawBytes = new byte[bufLen];

            // Persistent physics state across frames for organic cursor + halo + morphing!
            float curX = 960, curY = 540, haloX = 960, haloY = 540;
            float expandMix = 0f, textMix = 0f, scrollMix = 0f;
            int scrollDir = 0;
            int fillMode = 0; // 0=Filled, 1=Glass, 2=Ring
            float haloBoost = 1.0f;
            float pressScale = 1.0f;
            bool cursorVisible = false;
            var ripples = new List<Ripple>();
            float prevClickFlag = 0f;

            using (Bitmap frameBmp = new Bitmap(W, H, PixelFormat.Format32bppArgb))
            using (Graphics g = Graphics.FromImage(frameBmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;

                for (int f = 0; f < totalFrames; f++)
                {
                    float t = f / (float)Fps;
                    DrawBackground(g, t);

                    // Target cursor & morph states per timeline
                    float tgtX = 960, tgtY = 540;
                    float tgtExpand = 0f, tgtText = 0f, tgtScroll = 0f;
                    int tgtScrollDir = 0;
                    float clickNow = 0f;
                    string activeBadge = "";

                    if (t < 2.8f)
                    {
                        // SCENE 1: Hook & Purple Transformation
                        DrawScene1(g, t, out cursorVisible, out tgtX, out tgtY, out pressScale);
                        haloBoost = 1.15f;
                        fillMode = 0;
                    }
                    else if (t < 8.6f)
                    {
                        // SCENE 2: Inside Real Pixelex App (Circle Styles + Hover Link + I-Beam Text)
                        float lt = t - 2.8f;
                        cursorVisible = true;
                        float winScale = 1.18f;
                        float winW = uiFilled.Width * winScale;
                        float winH = uiFilled.Height * winScale;
                        float winX = (W - winW) * 0.5f;
                        float winY = (H - winH) * 0.5f + 26f;

                        float enter = EaseOutCubic(Clamp01(lt / 0.55f));
                        float exit = 1f - EaseInCubic(Clamp01((lt - 5.35f) / 0.45f));
                        float alpha = enter * exit;
                        float yOff = (1f - enter) * 50f;

                        // Pick UI snapshot based on time inside Scene 2
                        Bitmap uiNow = uiFilled;
                        if (lt < 1.35f) { uiNow = uiRing; fillMode = 2; }
                        else if (lt < 2.30f) { uiNow = uiGlass; fillMode = 1; }
                        else { uiNow = uiFilled; fillMode = 0; }

                        DrawFloatingWindow(g, uiNow, winX, winY + yOff, winW, winH, alpha);
                        DrawPillCaption(g, "INSIDE PIXELEX STUDIO  •  CIRCLE STYLES & LIVE TEST PAD", W * 0.5f, 64f, alpha);

                        // Map exact UI coordinates (920x672) to screen coordinates
                        // Circle Style: Filled(671,258), Glass(754,258), Ring(836,258)
                        // HOVER LINK: (585, 497), TextBox: (515..655, 536)
                        if (lt < 0.7f)
                        {
                            tgtX = winX + 836 * winScale; tgtY = winY + 258 * winScale; // Ring
                            tgtExpand = 0.0f;
                        }
                        else if (lt < 1.5f)
                        {
                            tgtX = winX + 754 * winScale; tgtY = winY + 258 * winScale; // Glass
                            if (lt > 1.25f && lt < 1.40f) clickNow = 1f;
                        }
                        else if (lt < 2.45f)
                        {
                            tgtX = winX + 671 * winScale; tgtY = winY + 258 * winScale; // Filled
                            if (lt > 2.20f && lt < 2.35f) clickNow = 1f;
                        }
                        else if (lt < 3.9f)
                        {
                            // Move to HOVER LINK button inside Test Pad -> OPEN circle!
                            float m = SmoothStep(2.45f, 3.0f, lt);
                            tgtX = Lerp(winX + 671 * winScale, winX + 585 * winScale, m);
                            tgtY = Lerp(winY + 258 * winScale, winY + 497 * winScale, m);
                            if (m > 0.75f) tgtExpand = 1f;
                            if (lt > 3.45f && lt < 3.60f) clickNow = 1f;
                        }
                        else
                        {
                            // Move to TextBox -> I-Beam with crossbars, gliding across text with ZERO blink!
                            float m = SmoothStep(3.9f, 4.35f, lt);
                            float textGlide = SmoothStep(4.45f, 5.45f, lt);
                            tgtX = Lerp(winX + 585 * winScale, winX + (520 + textGlide * 130) * winScale, m);
                            tgtY = Lerp(winY + 497 * winScale, winY + 536 * winScale, m);
                            if (m > 0.65f) tgtText = 1f;
                        }
                        activeBadge = (lt < 2.45f) ? "Circle Style: " + (fillMode == 2 ? "Ring" : (fillMode == 1 ? "Glass" : "Filled"))
                                    : (lt < 3.9f ? "Interactive Hover: OPEN (44 px)" : "Text Hover: Classic Purple I-Beam");
                        if (!string.IsNullOrEmpty(activeBadge))
                            DrawBottomHint(g, activeBadge, W * 0.5f, H - 56f, alpha);
                    }
                    else if (t < 13.0f)
                    {
                        // SCENE 3: Scroll Up / Scroll Down + Always On Top over Start Menu
                        float lt = t - 8.6f;
                        cursorVisible = true;
                        fillMode = 0;

                        if (lt < 2.4f)
                        {
                            float alpha = EaseOutCubic(Clamp01(lt / 0.35f)) * (1f - EaseInCubic(Clamp01((lt - 2.1f) / 0.3f)));
                            float scrollOffset = (lt < 1.2f)
                                ? -SmoothStep(0.1f, 1.1f, lt) * 140f
                                : -140f + SmoothStep(1.2f, 2.2f, lt) * 160f;

                            DrawPillCaption(g, "SCROLL WHEEL DETECTION  •  UP & DOWN ARROWS", W * 0.5f, 64f, alpha);
                            DrawScrollShowcaseCard(g, scrollOffset, alpha);

                            tgtX = 960f; tgtY = 550f;
                            tgtText = 1f;
                            tgtScroll = 1f;
                            tgtScrollDir = (lt < 1.2f) ? 1 : -1;
                            DrawBottomHint(g, (tgtScrollDir > 0) ? "Scrolling Up: I-Beam + Up Arrow" : "Scrolling Down: I-Beam + Down Arrow", W * 0.5f, H - 56f, alpha);
                        }
                        else
                        {
                            float st = lt - 2.4f; // 0..2.0s
                            float alpha = EaseOutCubic(Clamp01(st / 0.30f)) * (1f - EaseInCubic(Clamp01((st - 1.7f) / 0.3f)));
                            DrawPillCaption(g, "HARDWARE CURSOR PLANE  •  ALWAYS ON TOP OF START MENU", W * 0.5f, 64f, alpha);
                            DrawStartMenuMockup(g, alpha, st);

                            float move = SmoothStep(0.15f, 1.0f, st);
                            tgtX = Lerp(760f, 960f, move);
                            tgtY = Lerp(860f, 520f, move);
                            if (move > 0.72f) tgtExpand = 1f;
                            DrawBottomHint(g, "Never goes behind Start Menu or Taskbar (0.00ms Lag)", W * 0.5f, H - 56f, alpha);
                        }
                    }
                    else if (t < 15.8f)
                    {
                        // SCENE 4: Halo Boost & 14 Themes Zoom inside real UI
                        float lt = t - 13.0f;
                        cursorVisible = true;
                        fillMode = 0;
                        float enter = EaseOutCubic(Clamp01(lt / 0.35f));
                        float exit = 1f - EaseInCubic(Clamp01((lt - 2.45f) / 0.35f));
                        float alpha = enter * exit;

                        float zoom = Lerp(1.22f, 1.38f, SmoothStep(0f, 2.5f, lt));
                        float winW = uiBigHalo.Width * zoom;
                        float winH = uiBigHalo.Height * zoom;
                        float winX = (W - winW) * 0.5f - 80f;
                        float winY = (H - winH) * 0.5f + 40f;

                        DrawFloatingWindow(g, uiBigHalo, winX, winY, winW, winH, alpha);
                        DrawPillCaption(g, "14 CURATED THEMES  •  CUSTOM HALO GLOW  •  CTRL + ALT + M", W * 0.5f, 64f, alpha);

                        float scrub = SmoothStep(0.3f, 2.0f, lt);
                        tgtX = winX + Lerp(725f, 808f, scrub) * zoom;
                        tgtY = winY + 194f * zoom;
                        haloBoost = Lerp(1.0f, 1.42f, scrub);
                        DrawBottomHint(g, "Hardware-Accelerated Cursor + Pre-Baked Zero-Lag Halo", W * 0.5f, H - 56f, alpha);
                    }
                    else
                    {
                        // SCENE 5: Finale
                        float lt = t - 15.8f;
                        cursorVisible = true;
                        fillMode = 0;
                        haloBoost = 1.25f;
                        tgtX = W * 0.5f;
                        tgtY = 330f;
                        DrawFinale(g, lt);
                    }

                    // Physics update (60fps smooth spring)
                    if (f == 0) { curX = tgtX; curY = tgtY; haloX = tgtX; haloY = tgtY; }
                    curX += (tgtX - curX) * 0.34f;
                    curY += (tgtY - curY) * 0.34f;
                    haloX += (curX - haloX) * 0.18f;
                    haloY += (curY - haloY) * 0.18f;
                    expandMix += (tgtExpand - expandMix) * 0.25f;
                    textMix += (tgtText - textMix) * 0.28f;
                    scrollMix += (tgtScroll - scrollMix) * 0.28f;
                    if (tgtScrollDir != 0) scrollDir = tgtScrollDir;

                    if (clickNow > 0.5f && prevClickFlag < 0.5f)
                    {
                        ripples.Add(new Ripple { X = curX, Y = curY, Progress = 0f });
                    }
                    prevClickFlag = clickNow;
                    if (t >= 2.8f)
                    {
                        float targetPress = (clickNow > 0.5f) ? 0.85f : 1.0f;
                        pressScale += (targetPress - pressScale) * 0.4f;
                    }

                    for (int r = ripples.Count - 1; r >= 0; r--)
                    {
                        ripples[r].Progress += 0.045f;
                        if (ripples[r].Progress >= 1f) ripples.RemoveAt(r);
                    }

                    if (cursorVisible)
                    {
                        DrawPurplePixelexCursor(g, curX, curY, haloX, haloY, expandMix, textMix, scrollMix, scrollDir, fillMode, haloBoost, pressScale, ripples);
                    }

                    // Copy frameBmp pixels bottom-up for Media Foundation RGB32 so video is upright!
                    BitmapData bd = frameBmp.LockBits(new Rectangle(0, 0, W, H), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
                    try
                    {
                        int stride = W * 4;
                        for (int row = 0; row < H; row++)
                        {
                            IntPtr srcRow = new IntPtr(bd.Scan0.ToInt64() + (long)(H - 1 - row) * stride);
                            Marshal.Copy(srcRow, rawBytes, row * stride, stride);
                        }
                    }
                    finally { frameBmp.UnlockBits(bd); }

                    IMFMediaBuffer buf; MFCreateMemoryBuffer(bufLen, out buf);
                    IntPtr pBuf; uint maxL, curL;
                    buf.Lock(out pBuf, out maxL, out curL);
                    Marshal.Copy(rawBytes, 0, pBuf, rawBytes.Length);
                    buf.Unlock();
                    buf.SetCurrentLength(bufLen);

                    IMFSample samp; MFCreateSample(out samp);
                    samp.AddBuffer(buf);
                    samp.SetSampleTime(f * frameDur);
                    samp.SetSampleDuration(frameDur);
                    writer.WriteSample(streamIdx, samp);

                    Marshal.ReleaseComObject(samp);
                    Marshal.ReleaseComObject(buf);

                    if (f % 180 == 0) Console.WriteLine("  Rendered frame {0}/{1}", f, totalFrames);
                }
            }

            writer.Finalize();
            Marshal.ReleaseComObject(writer);
            MFShutdown();
        }

        private static void DrawBackground(Graphics g, float t)
        {
            using (LinearGradientBrush bg = new LinearGradientBrush(
                new Point(0, 0), new Point(W, H),
                Color.FromArgb(8, 4, 16), Color.FromArgb(20, 9, 42)))
            {
                g.FillRectangle(bg, 0, 0, W, H);
            }

            // Ambient breathing purple light orbs
            float p1x = 380f + (float)Math.Sin(t * 0.6f) * 90f;
            float p1y = 260f + (float)Math.Cos(t * 0.5f) * 60f;
            DrawSoftGlow(g, p1x, p1y, 520f, Color.FromArgb(46, 147, 51, 234));

            float p2x = 1540f + (float)Math.Cos(t * 0.45f) * 80f;
            float p2y = 820f + (float)Math.Sin(t * 0.55f) * 60f;
            DrawSoftGlow(g, p2x, p2y, 580f, Color.FromArgb(40, 168, 85, 247));

            // Subtle architectural drafting grid
            using (Pen gridPen = new Pen(Color.FromArgb(14, 216, 180, 254), 1f))
            {
                for (int x = 0; x < W; x += 120) g.DrawLine(gridPen, x, 0, x, H);
                for (int y = 0; y < H; y += 120) g.DrawLine(gridPen, 0, y, W, y);
            }
        }

        private static void DrawScene1(Graphics g, float t, out bool showPixelex, out float cx, out float cy, out float press)
        {
            press = 1.0f;
            float fadeIn = EaseOutCubic(Clamp01(t / 0.5f));
            float fadeOut = 1f - EaseInCubic(Clamp01((t - 2.35f) / 0.45f));
            float a = fadeIn * fadeOut;

            // Title & subtitle
            using (Font fTitle = new Font(_displayFont, 78f, FontStyle.Bold, GraphicsUnit.Pixel))
            using (Font fSub = new Font(_bodyFont, 26f, FontStyle.Regular, GraphicsUnit.Pixel))
            using (SolidBrush bTitle = new SolidBrush(Color.FromArgb(ClampByte(255 * a), 250, 248, 255)))
            using (SolidBrush bSub = new SolidBrush(Color.FromArgb(ClampByte(230 * a), 216, 180, 254)))
            using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Center })
            {
                float ySlide = (1f - fadeIn) * 32f;
                g.DrawString("PIXELEX", fTitle, bTitle, new RectangleF(0, 180f + ySlide, W, 110f), sf);
                g.DrawString("Purple Edition  •  Zero-Lag Morphing Windows Cursor", fSub, bSub, new RectangleF(0, 286f + ySlide, W, 50f), sf);
            }

            // Left card: Classic White Arrow
            float cardAlpha = a * (1f - SmoothStep(1.25f, 1.9f, t) * 0.45f);
            float lx = 630f, ly = 560f;
            using (GraphicsPath cp = RoundRect(lx - 110f, ly - 110f, 220f, 220f, 24f))
            using (SolidBrush cb = new SolidBrush(Color.FromArgb(ClampByte(180 * cardAlpha), 24, 15, 44)))
            using (Pen cpen = new Pen(Color.FromArgb(ClampByte(140 * cardAlpha), 168, 85, 247), 1.5f))
            {
                g.FillPath(cb, cp);
                g.DrawPath(cpen, cp);
            }
            DrawClassicArrow(g, lx - 14f, ly - 24f, 3.2f, cardAlpha);

            // Curved transformation arrow
            float arrowProg = SmoothStep(0.55f, 1.35f, t);
            if (arrowProg > 0.01f)
            {
                using (Pen p = new Pen(Color.FromArgb(ClampByte(240 * a * arrowProg), 192, 132, 252), 5f))
                {
                    p.EndCap = LineCap.ArrowAnchor;
                    g.DrawBezier(p, 775f, 540f, 890f, 470f, 1020f, 470f, 1135f, 540f);
                }
            }

            // Right card: Pixelex Purple Orb showcase
            float px = 1280f, py = 560f;
            float pIn = EaseOutCubic(Clamp01((t - 0.9f) / 0.55f)) * fadeOut;
            showPixelex = pIn > 0.05f;
            cx = px; cy = py;
            press = 1.65f * pIn; // Scaled up hero orb in Scene 1
            if (pIn > 0.05f)
            {
                using (GraphicsPath cp = RoundRect(px - 110f, py - 110f, 220f, 220f, 24f))
                using (SolidBrush cb = new SolidBrush(Color.FromArgb(ClampByte(200 * pIn), 22, 11, 42)))
                using (Pen cpen = new Pen(Color.FromArgb(ClampByte(210 * pIn), 192, 132, 252), 2.0f))
                {
                    g.FillPath(cb, cp);
                    g.DrawPath(cpen, cp);
                }
            }
        }

        private static void DrawFloatingWindow(Graphics g, Bitmap ui, float x, float y, float w, float h, float alpha)
        {
            if (alpha <= 0.02f) return;

            // Soft purple ambient shadow behind app window
            DrawSoftGlow(g, x + w * 0.5f, y + h * 0.5f, Math.Max(w, h) * 0.72f, Color.FromArgb(ClampByte(78 * alpha), 168, 85, 247));

            using (GraphicsPath clip = RoundRect(x, y, w, h, 16f))
            {
                g.SetClip(clip);
                ColorMatrix cm = new ColorMatrix { Matrix33 = alpha };
                using (ImageAttributes ia = new ImageAttributes())
                {
                    ia.SetColorMatrix(cm, ColorMatrixFlag.Default, ColorAdjustType.Bitmap);
                    g.DrawImage(ui, new Rectangle((int)x, (int)y, (int)w, (int)h), 0, 0, ui.Width, ui.Height, GraphicsUnit.Pixel, ia);
                }
                g.ResetClip();
            }

            using (GraphicsPath border = RoundRect(x, y, w, h, 16f))
            using (Pen pen = new Pen(Color.FromArgb(ClampByte(160 * alpha), 192, 132, 252), 2.0f))
            {
                g.DrawPath(pen, border);
            }
        }

        private static void DrawScrollShowcaseCard(Graphics g, float scrollY, float alpha)
        {
            float cw = 820f, ch = 560f;
            float cx = (W - cw) * 0.5f;
            float cy = (H - ch) * 0.5f + 20f;

            DrawSoftGlow(g, W * 0.5f, H * 0.5f, 540f, Color.FromArgb(ClampByte(60 * alpha), 168, 85, 247));

            using (GraphicsPath card = RoundRect(cx, cy, cw, ch, 20f))
            using (SolidBrush bg = new SolidBrush(Color.FromArgb(ClampByte(242 * alpha), 18, 10, 34)))
            using (Pen border = new Pen(Color.FromArgb(ClampByte(170 * alpha), 168, 85, 247), 2.0f))
            {
                g.FillPath(bg, card);
                g.DrawPath(border, card);

                g.SetClip(card);
                using (Font fCode = new Font(_monoFont, 21f, FontStyle.Regular, GraphicsUnit.Pixel))
                using (SolidBrush bTxt = new SolidBrush(Color.FromArgb(ClampByte(225 * alpha), 233, 213, 255)))
                using (SolidBrush bDim = new SolidBrush(Color.FromArgb(ClampByte(140 * alpha), 168, 85, 247)))
                {
                    string[] lines = new string[]
                    {
                        "01  // Pixelex Hardware Cursor Engine",
                        "02  theme = VioletDusk (#A855F7);",
                        "03  fillStyle = CursorFillStyle.Filled;",
                        "04  renderPlane = HardwareSprite(96x96);",
                        "05  scrollHook = RawInput.WM_INPUT;",
                        "06  haloBuffer = PrebakedDIB(260x260);",
                        "07  latencyMs = 0.00f;",
                        "08  alwaysOnTop = true; // StartMenu + Taskbar",
                        "09  hotkey = Ctrl + Alt + M;",
                        "10  themesCount = 14;"
                    };
                    for (int i = 0; i < lines.Length; i++)
                    {
                        float ly = cy + 60f + i * 58f + scrollY;
                        g.DrawString(lines[i].Substring(0, 4), fCode, bDim, cx + 44f, ly);
                        g.DrawString(lines[i].Substring(4), fCode, bTxt, cx + 104f, ly);
                    }
                }
                g.ResetClip();
            }
        }

        private static void DrawStartMenuMockup(Graphics g, float alpha, float st)
        {
            // Taskbar at bottom
            using (SolidBrush tb = new SolidBrush(Color.FromArgb(ClampByte(235 * alpha), 14, 10, 26)))
            using (Pen tline = new Pen(Color.FromArgb(ClampByte(120 * alpha), 168, 85, 247), 1.5f))
            {
                g.FillRectangle(tb, 0, H - 72f, W, 72f);
                g.DrawLine(tline, 0, H - 72f, W, H - 72f);
            }

            // Start Menu popup
            float mw = 680f, mh = 660f;
            float mx = (W - mw) * 0.5f;
            float slide = (1f - EaseOutCubic(Clamp01(st / 0.35f))) * 80f;
            float my = H - 72f - mh - 20f + slide;

            using (GraphicsPath mp = RoundRect(mx, my, mw, mh, 20f))
            using (SolidBrush mb = new SolidBrush(Color.FromArgb(ClampByte(244 * alpha), 20, 12, 36)))
            using (Pen mpen = new Pen(Color.FromArgb(ClampByte(170 * alpha), 168, 85, 247), 2.0f))
            {
                g.FillPath(mb, mp);
                g.DrawPath(mpen, mp);
            }

            // Search bar inside Start Menu
            using (GraphicsPath sb = RoundRect(mx + 36f, my + 34f, mw - 72f, 44f, 22f))
            using (SolidBrush sbg = new SolidBrush(Color.FromArgb(ClampByte(220 * alpha), 32, 20, 56)))
            using (Font f = new Font(_bodyFont, 18f, FontStyle.Regular, GraphicsUnit.Pixel))
            using (SolidBrush tb = new SolidBrush(Color.FromArgb(ClampByte(180 * alpha), 216, 180, 254)))
            {
                g.FillPath(sbg, sb);
                g.DrawString("Type here to search...", f, tb, mx + 58f, my + 45f);
            }

            // Pinned app icons grid
            for (int r = 0; r < 3; r++)
            {
                for (int c = 0; c < 4; c++)
                {
                    float ix = mx + 64f + c * 150f;
                    float iy = my + 130f + r * 150f;
                    bool highlight = (r == 1 && c == 1);
                    using (GraphicsPath ip = RoundRect(ix, iy, 102f, 102f, 18f))
                    using (SolidBrush ib = new SolidBrush(Color.FromArgb(ClampByte((highlight ? 240 : 170) * alpha), highlight ? 88 : 34, highlight ? 28 : 22, highlight ? 135 : 58)))
                    using (Pen ipen = new Pen(Color.FromArgb(ClampByte((highlight ? 255 : 90) * alpha), 192, 132, 252), highlight ? 2.2f : 1f))
                    {
                        g.FillPath(ib, ip);
                        g.DrawPath(ipen, ip);
                    }
                }
            }
        }

        private static void DrawFinale(Graphics g, float lt)
        {
            float a = EaseOutCubic(Clamp01(lt / 0.55f));
            float ySlide = (1f - a) * 28f;

            using (Font fTitle = new Font(_displayFont, 92f, FontStyle.Bold, GraphicsUnit.Pixel))
            using (Font fSub = new Font(_bodyFont, 28f, FontStyle.Regular, GraphicsUnit.Pixel))
            using (Font fMono = new Font(_monoFont, 22f, FontStyle.Bold, GraphicsUnit.Pixel))
            using (SolidBrush bTitle = new SolidBrush(Color.FromArgb(ClampByte(255 * a), 252, 250, 255)))
            using (SolidBrush bSub = new SolidBrush(Color.FromArgb(ClampByte(230 * a), 216, 180, 254)))
            using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Center })
            {
                g.DrawString("PIXELEX", fTitle, bTitle, new RectangleF(0, 440f + ySlide, W, 120f), sf);
                g.DrawString("Morphing Purple Cursor for Windows  •  by Amareh Labs", fSub, bSub, new RectangleF(0, 560f + ySlide, W, 48f), sf);

                // Release Pills
                DrawTagPill(g, "Pixelex_Portable_Windows.exe", W * 0.5f - 235f, 650f + ySlide, 430f, 52f, a, true);
                DrawTagPill(g, "Pixelex_Setup_Windows.exe", W * 0.5f + 235f, 650f + ySlide, 430f, 52f, a, false);

                g.DrawString("github.com/Amareh-Labs/Pixelex", fMono, bSub, new RectangleF(0, 745f + ySlide, W, 42f), sf);
            }
        }

        private static void DrawTagPill(Graphics g, string text, float cx, float cy, float w, float h, float alpha, bool primary)
        {
            using (GraphicsPath p = RoundRect(cx - w * 0.5f, cy - h * 0.5f, w, h, h * 0.5f))
            using (SolidBrush bg = new SolidBrush(Color.FromArgb(ClampByte(245 * alpha), primary ? 168 : 24, primary ? 85 : 14, primary ? 247 : 44)))
            using (Pen pen = new Pen(Color.FromArgb(ClampByte(230 * alpha), 192, 132, 252), 2.0f))
            using (Font f = new Font(_monoFont, 18f, FontStyle.Bold, GraphicsUnit.Pixel))
            using (SolidBrush tb = new SolidBrush(Color.FromArgb(ClampByte(255 * alpha), primary ? 255 : 233, primary ? 255 : 213, primary ? 255 : 255)))
            using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            {
                g.FillPath(bg, p);
                g.DrawPath(pen, p);
                g.DrawString(text, f, tb, new RectangleF(cx - w * 0.5f, cy - h * 0.5f, w, h), sf);
            }
        }

        private static void DrawPillCaption(Graphics g, string text, float cx, float cy, float alpha)
        {
            if (alpha <= 0.02f) return;
            float w = 780f, h = 42f;
            using (GraphicsPath p = RoundRect(cx - w * 0.5f, cy - h * 0.5f, w, h, 21f))
            using (SolidBrush bg = new SolidBrush(Color.FromArgb(ClampByte(210 * alpha), 24, 12, 46)))
            using (Pen pen = new Pen(Color.FromArgb(ClampByte(180 * alpha), 168, 85, 247), 1.5f))
            using (Font f = new Font(_monoFont, 16f, FontStyle.Bold, GraphicsUnit.Pixel))
            using (SolidBrush tb = new SolidBrush(Color.FromArgb(ClampByte(255 * alpha), 233, 213, 255)))
            using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            {
                g.FillPath(bg, p);
                g.DrawPath(pen, p);
                g.DrawString(text, f, tb, new RectangleF(cx - w * 0.5f, cy - h * 0.5f, w, h), sf);
            }
        }

        private static void DrawBottomHint(Graphics g, string text, float cx, float cy, float alpha)
        {
            if (alpha <= 0.02f) return;
            using (Font f = new Font(_bodyFont, 21f, FontStyle.Bold, GraphicsUnit.Pixel))
            using (SolidBrush tb = new SolidBrush(Color.FromArgb(ClampByte(240 * alpha), 216, 180, 254)))
            using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            {
                g.DrawString(text, f, tb, new RectangleF(0, cy - 20f, W, 40f), sf);
            }
        }

        private static void DrawPurplePixelexCursor(
            Graphics g, float x, float y, float hx, float hy,
            float expandMix, float textMix, float scrollMix, int scrollDir,
            int fillMode, float haloBoost, float pressScale, List<Ripple> ripples)
        {
            float scale = 1.65f * pressScale; // Video scale so cursor is crisp & easy to follow in 1080p!

            // 1. Purple Halo Aura
            float hRad = 180f * haloBoost * (1f + expandMix * 0.22f);
            DrawSoftGlow(g, hx, hy, hRad, Color.FromArgb(ClampByte(105 * Math.Min(1.3f, haloBoost)), 168, 85, 247));

            // 2. Click Ripples
            for (int i = 0; i < ripples.Count; i++)
            {
                Ripple rp = ripples[i];
                float rad = (18f + rp.Progress * 56f);
                int a = ClampByte((1f - rp.Progress) * 210f);
                using (Pen rpPen = new Pen(Color.FromArgb(a, 216, 180, 254), 3.0f))
                {
                    g.DrawEllipse(rpPen, rp.X - rad, rp.Y - rad, rad * 2f, rad * 2f);
                }
            }

            // 3. Shape interpolation
            if (textMix > 0.15f)
            {
                // Crisp Purple I-Beam (with left/right top & bottom crossbars + optional scroll arrows)
                float stemW = 4.5f * scale;
                float stemH = 26f * scale;
                float capW = 15f * scale * textMix;
                float capH = 3.0f * scale;
                float left = x - stemW * 0.5f;
                float top = y - stemH * 0.5f;
                float capX = x - capW * 0.5f;
                float botCapY = top + stemH - capH;
                float pad = 1.6f * scale;

                using (SolidBrush ob = new SolidBrush(Color.FromArgb(220, 18, 8, 34)))
                {
                    FillR(g, ob, left - pad, top - pad, stemW + pad * 2f, stemH + pad * 2f, stemW * 0.5f + pad);
                    FillR(g, ob, capX - pad, top - pad, capW + pad * 2f, capH + pad * 2f, capH * 0.5f + pad);
                    FillR(g, ob, capX - pad, botCapY - pad, capW + pad * 2f, capH + pad * 2f, capH * 0.5f + pad);
                }
                using (SolidBrush fb = new SolidBrush(Color.FromArgb(255, 216, 180, 254)))
                {
                    FillR(g, fb, left, top, stemW, stemH, stemW * 0.5f);
                    FillR(g, fb, capX, top, capW, capH, capH * 0.5f);
                    FillR(g, fb, capX, botCapY, capW, capH, capH * 0.5f);
                }

                if (scrollMix > 0.1f && scrollDir != 0)
                {
                    float aw = 12f * scale;
                    float ah = 6.5f * scale;
                    float gap = 5f * scale;
                    PointF[] pts = (scrollDir > 0)
                        ? new PointF[] { new PointF(x, top - gap - ah), new PointF(x + aw * 0.5f, top - gap), new PointF(x - aw * 0.5f, top - gap) }
                        : new PointF[] { new PointF(x - aw * 0.5f, top + stemH + gap), new PointF(x + aw * 0.5f, top + stemH + gap), new PointF(x, top + stemH + gap + ah) };

                    using (Pen ap = new Pen(Color.FromArgb(ClampByte(220 * scrollMix), 18, 8, 34), 3.0f * scale))
                    using (SolidBrush ab = new SolidBrush(Color.FromArgb(ClampByte(255 * scrollMix), 192, 132, 252)))
                    {
                        ap.LineJoin = LineJoin.Round;
                        g.DrawPolygon(ap, pts);
                        g.FillPolygon(ab, pts);
                    }
                }
                return;
            }

            float d = Lerp(22f, 44f, expandMix) * scale;
            float r = d * 0.5f;

            // Shadow
            using (SolidBrush sh = new SolidBrush(Color.FromArgb(80, 0, 0, 0)))
            {
                g.FillEllipse(sh, x - r, y - r + 4f, d, d);
            }

            int fillAlpha = (fillMode == 2 && expandMix < 0.3f) ? 45 : ((fillMode == 1 && expandMix < 0.3f) ? 130 : 242);
            if (expandMix > 0.3f) fillAlpha = 245;

            using (SolidBrush fb = new SolidBrush(Color.FromArgb(fillAlpha, 20, 10, 36)))
            using (Pen rim = new Pen(Color.FromArgb(255, 192, 132, 252), 2.4f * scale))
            {
                g.FillEllipse(fb, x - r, y - r, d, d);
                g.DrawEllipse(rim, x - r, y - r, d, d);
            }

            if (expandMix < 0.4f && fillMode != 2)
            {
                float dr = 2.4f * scale;
                using (SolidBrush db = new SolidBrush(Color.FromArgb(255, 216, 180, 254)))
                {
                    g.FillEllipse(db, x - dr, y - dr, dr * 2f, dr * 2f);
                }
            }

            if (expandMix > 0.35f)
            {
                float fs = d * 0.21f;
                int ta = ClampByte(255f * Math.Min(1f, (expandMix - 0.35f) / 0.45f));
                using (Font f = new Font(_monoFont, fs, FontStyle.Bold, GraphicsUnit.Pixel))
                using (SolidBrush tb = new SolidBrush(Color.FromArgb(ta, 233, 213, 255)))
                using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                {
                    g.DrawString("OPEN", f, tb, new RectangleF(x - r, y - r, d, d), sf);
                }
            }
        }

        private static void DrawClassicArrow(Graphics g, float x, float y, float s, float alpha)
        {
            PointF[] pts = new PointF[]
            {
                new PointF(x, y),
                new PointF(x, y + 26f * s),
                new PointF(x + 6.5f * s, y + 20f * s),
                new PointF(x + 11.5f * s, y + 30f * s),
                new PointF(x + 15.5f * s, y + 28f * s),
                new PointF(x + 10.5f * s, y + 18f * s),
                new PointF(x + 18.5f * s, y + 18f * s)
            };
            using (SolidBrush fb = new SolidBrush(Color.FromArgb(ClampByte(255 * alpha), 255, 255, 255)))
            using (Pen bp = new Pen(Color.FromArgb(ClampByte(240 * alpha), 15, 10, 28), 2.5f))
            {
                bp.LineJoin = LineJoin.Round;
                g.FillPolygon(fb, pts);
                g.DrawPolygon(bp, pts);
            }
        }

        private static void DrawSoftGlow(Graphics g, float cx, float cy, float radius, Color centerColor)
        {
            using (GraphicsPath gp = new GraphicsPath())
            {
                gp.AddEllipse(cx - radius, cy - radius, radius * 2f, radius * 2f);
                using (PathGradientBrush pgb = new PathGradientBrush(gp))
                {
                    pgb.CenterPoint = new PointF(cx, cy);
                    pgb.CenterColor = centerColor;
                    pgb.SurroundColors = new Color[] { Color.FromArgb(0, centerColor) };
                    g.FillPath(pgb, gp);
                }
            }
        }

        private static void FillR(Graphics g, Brush b, float x, float y, float w, float h, float r)
        {
            using (GraphicsPath p = RoundRect(x, y, w, h, r)) g.FillPath(b, p);
        }

        private static GraphicsPath RoundRect(float x, float y, float w, float h, float r)
        {
            GraphicsPath p = new GraphicsPath();
            float rad = Math.Max(0.5f, Math.Min(r, Math.Min(w, h) * 0.5f));
            float d = rad * 2f;
            p.AddArc(x, y, d, d, 180, 90);
            p.AddArc(x + w - d, y, d, d, 270, 90);
            p.AddArc(x + w - d, y + h - d, d, d, 0, 90);
            p.AddArc(x, y + h - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        private static float Lerp(float a, float b, float t) { return a + (b - a) * t; }
        private static float Clamp01(float v) { return v < 0f ? 0f : (v > 1f ? 1f : v); }
        private static float SmoothStep(float a, float b, float x) { float t = Clamp01((x - a) / (b - a)); return t * t * (3f - 2f * t); }
        private static float EaseOutCubic(float t) { float u = 1f - t; return 1f - u * u * u; }
        private static float EaseInCubic(float t) { return t * t * t; }
        private static int ClampByte(float v) { return v <= 0f ? 0 : (v >= 255f ? 255 : (int)Math.Round(v)); }
    }
}
