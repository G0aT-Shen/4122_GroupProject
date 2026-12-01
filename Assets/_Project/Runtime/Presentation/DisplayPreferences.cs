using System;
using System.Collections.Generic;
using UnityEngine;

namespace Whisper.Presentation
{
    /// <summary>Safe desktop modes only. Resolution previews are committed by the settings page.</summary>
    public static class DisplayPreferences
    {
        public static readonly Vector2Int[] Sizes = { new(1280, 720), new(1600, 900), new(1920, 1080), new(2560, 1440) };
        public static readonly int[] FrameCaps = { 30, 60, 120, 144, -1 };
        public static Vector2Int[] AvailableSizes(int displayWidth, int displayHeight)
        {
            var sizes = new List<Vector2Int>();
            foreach (var size in Sizes) if (size.x <= displayWidth && size.y <= displayHeight) sizes.Add(size);
            var native = new Vector2Int(displayWidth, displayHeight);
            if (!sizes.Contains(native)) sizes.Add(native);
            return sizes.ToArray();
        }
        public static bool Windowed => PlayerPrefs.GetInt(PresentationSettings.Prefix + "Windowed", 0) != 0;
        public static int Width => PlayerPrefs.GetInt(PresentationSettings.Prefix + "Width", Screen.mainWindowDisplayInfo.width);
        public static int Height => PlayerPrefs.GetInt(PresentationSettings.Prefix + "Height", Screen.mainWindowDisplayInfo.height);
        public static int FrameCap
        {
            get { int value = PlayerPrefs.GetInt(PresentationSettings.Prefix + "FrameCap", 60); return Array.IndexOf(FrameCaps, value) >= 0 ? value : 60; }
        }
        public static bool HasCommandLineDisplayOverride
        {
            get
            {
                foreach (var arg in Environment.GetCommandLineArgs())
                    if (arg.StartsWith("-screen-", StringComparison.OrdinalIgnoreCase) ||
                        arg.Equals("-popupwindow", StringComparison.OrdinalIgnoreCase) || arg.Equals("-batchmode", StringComparison.OrdinalIgnoreCase)) return true;
                return false;
            }
        }
        public static Vector2Int ClampSize(int width, int height)
        {
            var display = Screen.mainWindowDisplayInfo;
            return new Vector2Int(Mathf.Clamp(width, 640, Mathf.Max(640, display.width)),
                Mathf.Clamp(height, 480, Mathf.Max(480, display.height)));
        }
        public static void Preview(bool windowed, int width, int height)
        {
            var size = ClampSize(width, height);
            if (!Application.isEditor) Screen.SetResolution(size.x, size.y, windowed ? FullScreenMode.Windowed : FullScreenMode.FullScreenWindow);
        }
        public static void Commit(bool windowed, int width, int height)
        {
            var size = ClampSize(width, height);
            PlayerPrefs.SetInt(PresentationSettings.Prefix + "Windowed", windowed ? 1 : 0);
            PlayerPrefs.SetInt(PresentationSettings.Prefix + "Width", size.x);
            PlayerPrefs.SetInt(PresentationSettings.Prefix + "Height", size.y);
            PlayerPrefs.Save();
        }
        public static void SetFrameCap(int cap)
        {
            if (Array.IndexOf(FrameCaps, cap) < 0) return;
            PlayerPrefs.SetInt(PresentationSettings.Prefix + "FrameCap", cap);
            ApplyFrameCap(); PlayerPrefs.Save();
        }
        public static void ApplyFrameCap() { QualitySettings.vSyncCount = 0; Application.targetFrameRate = FrameCap; }
    }
}
