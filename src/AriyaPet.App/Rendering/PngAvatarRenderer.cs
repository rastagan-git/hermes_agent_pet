using System;
using System.Collections.Generic;
using System.IO;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using AriyaPet.Core.Avatar;

namespace AriyaPet.App.Rendering;

/// <summary>
/// Renders the avatar by swapping the bitmap source on a target Image control.
/// Bitmaps are cached and loaded from {AppContext.BaseDirectory}/assets/ariya/.
/// Speaking uses a tiny mouth animation by alternating speak.png and idle.png.
/// </summary>
public sealed class PngAvatarRenderer : IAvatarRenderer
{
    private readonly Image _target;
    private readonly Dictionary<string, BitmapImage> _cache = new(StringComparer.OrdinalIgnoreCase);
    private readonly string _assetRoot;
    private readonly DispatcherTimer _speakingTimer;
    private bool _speakingFrame;

    public PngAvatarRenderer(Image target)
    {
        _target = target;
        _assetRoot = Path.Combine(AppContext.BaseDirectory, "assets", AvatarManifest.AssetDirectoryName);
        _speakingTimer = new DispatcherTimer(DispatcherPriority.Background, _target.Dispatcher)
        {
            Interval = TimeSpan.FromMilliseconds(260),
        };
        _speakingTimer.Tick += (_, _) => ToggleSpeakingFrame();
    }

    public void Render(AvatarState state)
    {
        if (state == AvatarState.Speaking)
        {
            StartSpeakingAnimation();
            return;
        }

        StopSpeakingAnimation();
        SetImage(AvatarManifest.FileFor(state));
    }

    private void StartSpeakingAnimation()
    {
        _speakingFrame = false;
        ToggleSpeakingFrame();
        if (!_speakingTimer.IsEnabled)
        {
            _speakingTimer.Start();
        }
    }

    private void StopSpeakingAnimation()
    {
        if (_speakingTimer.IsEnabled)
        {
            _speakingTimer.Stop();
        }
    }

    private void ToggleSpeakingFrame()
    {
        _speakingFrame = !_speakingFrame;
        SetImage(_speakingFrame ? AvatarManifest.FileFor(AvatarState.Speaking) : AvatarManifest.FileFor(AvatarState.Idle));
    }

    private void SetImage(string fileName)
    {
        var bitmap = LoadOrNull(fileName) ?? LoadOrNull(AvatarManifest.FileFor(AvatarState.Idle));
        if (bitmap is not null)
        {
            _target.Source = bitmap;
        }
    }

    private BitmapImage? LoadOrNull(string fileName)
    {
        if (_cache.TryGetValue(fileName, out var cached)) return cached;

        var path = Path.Combine(_assetRoot, fileName);
        if (!File.Exists(path)) return null;

        try
        {
            var bmp = new BitmapImage();
            bmp.BeginInit();
            bmp.CacheOption = BitmapCacheOption.OnLoad;
            bmp.CreateOptions = BitmapCreateOptions.IgnoreImageCache;
            bmp.UriSource = new Uri(path, UriKind.Absolute);
            bmp.EndInit();
            bmp.Freeze();
            _cache[fileName] = bmp;
            return bmp;
        }
        catch
        {
            return null;
        }
    }
}
