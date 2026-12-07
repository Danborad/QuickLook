// Copyright © 2017-2026 QL-Win Contributors
//
// This file is part of QuickLook program.
//
// This program is free software: you can redistribute it and/or modify
// it under the terms of the GNU General Public License as published by
// the Free Software Foundation, either version 3 of the License, or
// (at your option) any later version.
//
// This program is distributed in the hope that it will be useful,
// but WITHOUT ANY WARRANTY; without even the implied warranty of
// MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
// GNU General Public License for more details.
//
// You should have received a copy of the GNU General Public License
// along with this program.  If not, see <http://www.gnu.org/licenses/>.

using System;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace QuickLook.Plugin.VideoViewer.AudioTrack;

public sealed class WaveformSeekBar : FrameworkElement
{
    public static readonly DependencyProperty PeaksProperty = DependencyProperty.Register(
        nameof(Peaks),
        typeof(float[]),
        typeof(WaveformSeekBar),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty MinimumProperty = DependencyProperty.Register(
        nameof(Minimum),
        typeof(double),
        typeof(WaveformSeekBar),
        new FrameworkPropertyMetadata(0d, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty MaximumProperty = DependencyProperty.Register(
        nameof(Maximum),
        typeof(double),
        typeof(WaveformSeekBar),
        new FrameworkPropertyMetadata(1d, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
        nameof(Value),
        typeof(double),
        typeof(WaveformSeekBar),
        new FrameworkPropertyMetadata(0d, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault | FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty PlayedBrushProperty = DependencyProperty.Register(
        nameof(PlayedBrush),
        typeof(Brush),
        typeof(WaveformSeekBar),
        new FrameworkPropertyMetadata(new SolidColorBrush(Color.FromRgb(0x00, 0x6E, 0xB8)), FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty UnplayedBrushProperty = DependencyProperty.Register(
        nameof(UnplayedBrush),
        typeof(Brush),
        typeof(WaveformSeekBar),
        new FrameworkPropertyMetadata(new SolidColorBrush(Color.FromArgb(0x6E, 0x00, 0x6E, 0xB8)), FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty CursorBrushProperty = DependencyProperty.Register(
        nameof(CursorBrush),
        typeof(Brush),
        typeof(WaveformSeekBar),
        new FrameworkPropertyMetadata(new SolidColorBrush(Color.FromRgb(0xE0, 0x2F, 0x2F)), FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty GuideLineBrushProperty = DependencyProperty.Register(
        nameof(GuideLineBrush),
        typeof(Brush),
        typeof(WaveformSeekBar),
        new FrameworkPropertyMetadata(new SolidColorBrush(Color.FromArgb(0x30, 0x80, 0x80, 0x80)), FrameworkPropertyMetadataOptions.AffectsRender));

    private bool _isDragging;

    public WaveformSeekBar()
    {
        Cursor = Cursors.Hand;
        ClipToBounds = true;
    }

    public float[] Peaks
    {
        get => (float[])GetValue(PeaksProperty);
        set => SetValue(PeaksProperty, value);
    }

    public double Minimum
    {
        get => (double)GetValue(MinimumProperty);
        set => SetValue(MinimumProperty, value);
    }

    public double Maximum
    {
        get => (double)GetValue(MaximumProperty);
        set => SetValue(MaximumProperty, value);
    }

    public double Value
    {
        get => (double)GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    public Brush PlayedBrush
    {
        get => (Brush)GetValue(PlayedBrushProperty);
        set => SetValue(PlayedBrushProperty, value);
    }

    public Brush UnplayedBrush
    {
        get => (Brush)GetValue(UnplayedBrushProperty);
        set => SetValue(UnplayedBrushProperty, value);
    }

    public Brush CursorBrush
    {
        get => (Brush)GetValue(CursorBrushProperty);
        set => SetValue(CursorBrushProperty, value);
    }

    public Brush GuideLineBrush
    {
        get => (Brush)GetValue(GuideLineBrushProperty);
        set => SetValue(GuideLineBrushProperty, value);
    }

    public event EventHandler SeekStarted;
    public event EventHandler SeekCompleted;

    protected override void OnRender(DrawingContext dc)
    {
        base.OnRender(dc);

        var width = ActualWidth;
        var height = ActualHeight;
        if (width <= 2 || height <= 2)
            return;

        // Transparent hit-test backdrop
        dc.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, width, height));

        var midY = height / 2d;
        var maxHalfHeight = Math.Max(2d, (height - 4d) / 2d);

        // Subtle center & -6dB reference lines
        var guidePen = new Pen(GuideLineBrush, 1d);
        if (guidePen.CanFreeze) guidePen.Freeze();
        dc.DrawLine(guidePen, new Point(0, midY), new Point(width, midY));
        dc.DrawLine(guidePen, new Point(0, midY - maxHalfHeight * 0.5), new Point(width, midY - maxHalfHeight * 0.5));
        dc.DrawLine(guidePen, new Point(0, midY + maxHalfHeight * 0.5), new Point(width, midY + maxHalfHeight * 0.5));

        var range = Maximum - Minimum;
        var progress = range > 0d ? Math.Max(0d, Math.Min(1d, (Value - Minimum) / range)) : 0d;
        var cursorX = progress * width;

        var peaks = Peaks;
        if (peaks != null && peaks.Length > 0)
        {
            var slotCount = Math.Min(peaks.Length, Math.Max(24, (int)(width / 2d)));
            var step = width / slotCount;
            var barWidth = Math.Max(1d, step * 0.72d);

            for (var i = 0; i < slotCount; i++)
            {
                var startIdx = (int)((long)i * peaks.Length / slotCount);
                var endIdx = Math.Max(startIdx + 1, (int)((long)(i + 1) * peaks.Length / slotCount));
                float peak = 0f;
                for (var j = startIdx; j < endIdx && j < peaks.Length; j++)
                {
                    if (peaks[j] > peak)
                        peak = peaks[j];
                }

                var amp = Math.Max(0.06d, Math.Min(1d, peak));
                var halfH = amp * maxHalfHeight;
                var x = i * step;
                var barCenter = x + barWidth / 2d;
                var brush = barCenter <= cursorX ? PlayedBrush : UnplayedBrush;

                dc.DrawRectangle(
                    brush,
                    null,
                    new Rect(x, midY - halfH, barWidth, halfH * 2d));
            }
        }
        else
        {
            // Fallback line while decoding or for unsupported formats
            var unplayedPen = new Pen(UnplayedBrush, 1.5d);
            if (unplayedPen.CanFreeze) unplayedPen.Freeze();
            dc.DrawLine(unplayedPen, new Point(0, midY), new Point(width, midY));

            if (cursorX > 0d)
            {
                var playedPen = new Pen(PlayedBrush, 2d);
                if (playedPen.CanFreeze) playedPen.Freeze();
                dc.DrawLine(playedPen, new Point(0, midY), new Point(cursorX, midY));
            }
        }

        // Current playback position line
        var cursorPen = new Pen(CursorBrush, 1.6d);
        if (cursorPen.CanFreeze) cursorPen.Freeze();
        var clampedX = Math.Max(0.8d, Math.Min(width - 0.8d, cursorX));
        dc.DrawLine(cursorPen, new Point(clampedX, 1d), new Point(clampedX, height - 1d));
    }

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonDown(e);

        _isDragging = true;
        CaptureMouse();
        SeekStarted?.Invoke(this, EventArgs.Empty);
        UpdateValueFromMouse(e.GetPosition(this).X);
        e.Handled = true;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);

        if (_isDragging && e.LeftButton == MouseButtonState.Pressed)
        {
            UpdateValueFromMouse(e.GetPosition(this).X);
        }
    }

    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonUp(e);

        if (_isDragging)
        {
            UpdateValueFromMouse(e.GetPosition(this).X);
            _isDragging = false;
            ReleaseMouseCapture();
            SeekCompleted?.Invoke(this, EventArgs.Empty);
            e.Handled = true;
        }
    }

    protected override void OnLostMouseCapture(MouseEventArgs e)
    {
        base.OnLostMouseCapture(e);

        if (_isDragging)
        {
            _isDragging = false;
            SeekCompleted?.Invoke(this, EventArgs.Empty);
        }
    }

    private void UpdateValueFromMouse(double mouseX)
    {
        if (ActualWidth <= 0)
            return;

        var ratio = Math.Max(0d, Math.Min(1d, mouseX / ActualWidth));
        var range = Maximum - Minimum;
        if (range > 0d)
            Value = Minimum + ratio * range;
    }
}
