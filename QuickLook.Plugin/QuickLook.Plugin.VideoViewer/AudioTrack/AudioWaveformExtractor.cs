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
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;

namespace QuickLook.Plugin.VideoViewer.AudioTrack;

internal static class AudioWaveformExtractor
{
    private const uint MF_SOURCE_READER_FIRST_AUDIO_STREAM = 0xFFFFFFFD;
    private const uint MF_SOURCE_READERF_ENDOFSTREAM = 0x00000002;
    private const uint MF_VERSION_WIN7 = 0x00020070;
    private const uint MF_VERSION_VISTA = 0x00010070;
    private const uint MFSTARTUP_NOSOCKET = 0x1;
    private const double LongMediaThresholdSeconds = 15d * 60d;
    private const ushort VT_I8 = 20;

    [StructLayout(LayoutKind.Explicit, Size = 24)]
    private struct PropVariantI8
    {
        [FieldOffset(0)] public ushort vt;
        [FieldOffset(8)] public long hVal;
    }

    private static readonly Guid MF_MT_MAJOR_TYPE = new("48eba18e-f8c9-4687-bf11-0a74c9f96a8f");
    private static readonly Guid MFMediaType_Audio = new("73647561-0000-0010-8000-00aa00389b71");
    private static readonly Guid MF_MT_SUBTYPE = new("f7e34c9a-42e8-4714-b74b-cb29d72c35e5");
    private static readonly Guid MFAudioFormat_PCM = new("00000001-0000-0010-8000-00aa00389b71");
    private static readonly Guid MF_MT_AUDIO_BITS_PER_SAMPLE = new("f2deb57f-40fa-4764-aa33-ed4f2d1ff669");

    public static Task<float[]> ExtractAsync(string path, int bucketCount = 220, double durationSeconds = 0d, CancellationToken ct = default)
    {
        return Task.Run(() => ExtractInternal(path, bucketCount, durationSeconds, ct), ct);
    }

    private static float[] ExtractInternal(string path, int bucketCount, double durationSeconds, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(path) || bucketCount <= 0)
            return null;

        var mfStarted = false;
        IMFSourceReader reader = null;
        IMFMediaType outputType = null;

        try
        {
            var hr = MFStartup(MF_VERSION_WIN7, MFSTARTUP_NOSOCKET);
            if (hr < 0)
                hr = MFStartup(MF_VERSION_VISTA, MFSTARTUP_NOSOCKET);

            if (hr < 0)
                return null;

            mfStarted = true;

            if (MFCreateSourceReaderFromURL(path, IntPtr.Zero, out reader) < 0 || reader == null)
                return null;

            if (MFCreateMediaType(out outputType) < 0 || outputType == null)
                return null;

            var major = MFMediaType_Audio;
            var sub = MFAudioFormat_PCM;
            var mtMajor = MF_MT_MAJOR_TYPE;
            var mtSub = MF_MT_SUBTYPE;
            var mtBits = MF_MT_AUDIO_BITS_PER_SAMPLE;

            outputType.SetGUID(ref mtMajor, ref major);
            outputType.SetGUID(ref mtSub, ref sub);
            outputType.SetUINT32(ref mtBits, 16);

            reader.SetStreamSelection(0xFFFFFFFE, false); // MF_SOURCE_READER_ALL_STREAMS
            reader.SetStreamSelection(MF_SOURCE_READER_FIRST_AUDIO_STREAM, true);

            if (reader.SetCurrentMediaType(MF_SOURCE_READER_FIRST_AUDIO_STREAM, IntPtr.Zero, outputType) < 0)
                return null;

            if (durationSeconds > LongMediaThresholdSeconds)
                return ExtractBySeeking(reader, bucketCount, durationSeconds, ct);

            var rawChunks = new List<float>(4096);
            const int samplesPerChunk = 2048;
            float chunkPeak = 0f;
            int chunkSampleCount = 0;

            while (!ct.IsCancellationRequested)
            {
                hr = reader.ReadSample(
                    MF_SOURCE_READER_FIRST_AUDIO_STREAM,
                    0,
                    out _,
                    out var flags,
                    out _,
                    out var sample);

                if (hr < 0)
                    break;

                if (sample != null)
                {
                    try
                    {
                        if (sample.ConvertToContiguousBuffer(out var buffer) >= 0 && buffer != null)
                        {
                            try
                            {
                                if (buffer.Lock(out var ptr, out _, out var currentLength) >= 0 && ptr != IntPtr.Zero && currentLength >= 2)
                                {
                                    try
                                    {
                                        var totalShorts = (int)(currentLength / 2);
                                        unsafe
                                        {
                                            var pcm = (short*)ptr.ToPointer();
                                            for (var i = 0; i < totalShorts; i += 2)
                                            {
                                                var s = pcm[i];
                                                var abs = s == short.MinValue ? 1f : Math.Abs((int)s) / 32768f;
                                                if (abs > chunkPeak)
                                                    chunkPeak = abs;

                                                chunkSampleCount += 2;
                                                if (chunkSampleCount >= samplesPerChunk)
                                                {
                                                    rawChunks.Add(chunkPeak);
                                                    chunkPeak = 0f;
                                                    chunkSampleCount = 0;
                                                }
                                            }
                                        }
                                    }
                                    finally
                                    {
                                        buffer.Unlock();
                                    }
                                }
                            }
                            finally
                            {
                                Marshal.ReleaseComObject(buffer);
                            }
                        }
                    }
                    finally
                    {
                        Marshal.ReleaseComObject(sample);
                    }
                }

                if ((flags & MF_SOURCE_READERF_ENDOFSTREAM) != 0)
                    break;
            }

            if (ct.IsCancellationRequested)
                return null;

            if (chunkSampleCount > 0)
                rawChunks.Add(chunkPeak);

            if (rawChunks.Count == 0)
                return null;

            var result = new float[bucketCount];

            for (var b = 0; b < bucketCount; b++)
            {
                var startIdx = (int)((long)b * rawChunks.Count / bucketCount);
                var endIdx = (int)((long)(b + 1) * rawChunks.Count / bucketCount);
                if (endIdx <= startIdx)
                    endIdx = Math.Min(rawChunks.Count, startIdx + 1);

                float peak = 0f;
                for (var i = startIdx; i < endIdx; i++)
                {
                    if (rawChunks[i] > peak)
                        peak = rawChunks[i];
                }

                result[b] = peak;
            }

            NormalizePeaks(result);
            return result;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"AudioWaveformExtractor failed: {ex.Message}");
            return null;
        }
        finally
        {
            if (outputType != null)
                Marshal.ReleaseComObject(outputType);
            if (reader != null)
                Marshal.ReleaseComObject(reader);
            if (mfStarted)
                MFShutdown();
        }
    }

    private static float[] ExtractBySeeking(IMFSourceReader reader, int bucketCount, double durationSeconds, CancellationToken ct)
    {
        var result = new float[bucketCount];
        var anySample = false;

        for (var b = 0; b < bucketCount; b++)
        {
            if (ct.IsCancellationRequested)
                return null;

            var targetSec = (b + 0.5d) * durationSeconds / bucketCount;
            var hnsPos = (long)(targetSec * 10_000_000d);

            int seekHr;
            unsafe
            {
                PropVariantI8 pv = new() { vt = VT_I8, hVal = hnsPos };
                var guidNull = Guid.Empty;
                seekHr = reader.SetCurrentPosition(ref guidNull, (IntPtr)(&pv));
            }

            if (seekHr < 0)
            {
                if (b == 0)
                    return null;
                continue;
            }

            float bucketPeak = 0f;
            var reads = 0;
            while (reads < 2 && !ct.IsCancellationRequested)
            {
                var hr = reader.ReadSample(
                    MF_SOURCE_READER_FIRST_AUDIO_STREAM,
                    0,
                    out _,
                    out var flags,
                    out _,
                    out var sample);

                if (hr < 0)
                    break;

                if (sample != null)
                {
                    try
                    {
                        var samplePeak = ExtractSamplePeak(sample);
                        if (samplePeak > bucketPeak)
                            bucketPeak = samplePeak;
                        anySample = true;
                        reads++;
                    }
                    finally
                    {
                        Marshal.ReleaseComObject(sample);
                    }
                }

                if ((flags & MF_SOURCE_READERF_ENDOFSTREAM) != 0)
                    break;
            }

            result[b] = bucketPeak;
        }

        if (ct.IsCancellationRequested || !anySample)
            return null;

        NormalizePeaks(result);
        return result;
    }

    private static float ExtractSamplePeak(IMFSample sample)
    {
        if (sample.ConvertToContiguousBuffer(out var buffer) < 0 || buffer == null)
            return 0f;

        try
        {
            if (buffer.Lock(out var ptr, out _, out var currentLength) < 0 || ptr == IntPtr.Zero || currentLength < 2)
                return 0f;

            try
            {
                var totalShorts = (int)(currentLength / 2);
                float peak = 0f;
                unsafe
                {
                    var pcm = (short*)ptr.ToPointer();
                    for (var i = 0; i < totalShorts; i += 2)
                    {
                        var s = pcm[i];
                        var abs = s == short.MinValue ? 1f : Math.Abs((int)s) / 32768f;
                        if (abs > peak)
                            peak = abs;
                    }
                }
                return peak;
            }
            finally
            {
                buffer.Unlock();
            }
        }
        finally
        {
            Marshal.ReleaseComObject(buffer);
        }
    }

    private static void NormalizePeaks(float[] result)
    {
        float maxGlobal = 0f;
        for (var i = 0; i < result.Length; i++)
        {
            if (result[i] > maxGlobal)
                maxGlobal = result[i];
        }

        // Gentle normalization if track is very quiet, without over-amplifying silence
        if (maxGlobal > 0.02f && maxGlobal < 0.85f)
        {
            var scale = 0.92f / maxGlobal;
            for (var i = 0; i < result.Length; i++)
                result[i] = Math.Min(1f, result[i] * scale);
        }
    }

    [DllImport("mfplat.dll", ExactSpelling = true)]
    private static extern int MFStartup(uint version, uint dwFlags);

    [DllImport("mfplat.dll", ExactSpelling = true)]
    private static extern int MFShutdown();

    [DllImport("mfplat.dll", ExactSpelling = true)]
    private static extern int MFCreateMediaType(out IMFMediaType ppMFType);

    [DllImport("mfreadwrite.dll", ExactSpelling = true, CharSet = CharSet.Unicode)]
    private static extern int MFCreateSourceReaderFromURL(string pwszURL, IntPtr pAttributes, out IMFSourceReader ppSourceReader);

    [ComImport]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    [Guid("70ae66f2-c809-4e4f-8915-bdcb406b7993")]
    private interface IMFSourceReader
    {
        [PreserveSig]
        int GetStreamSelection(uint dwStreamIndex, [MarshalAs(UnmanagedType.Bool)] out bool pfSelected);

        [PreserveSig]
        int SetStreamSelection(uint dwStreamIndex, [MarshalAs(UnmanagedType.Bool)] bool fSelected);

        [PreserveSig]
        int GetNativeMediaType(uint dwStreamIndex, uint dwMediaTypeIndex, out IMFMediaType ppMediaType);

        [PreserveSig]
        int GetCurrentMediaType(uint dwStreamIndex, out IMFMediaType ppMediaType);

        [PreserveSig]
        int SetCurrentMediaType(uint dwStreamIndex, IntPtr pdwReserved, IMFMediaType pMediaType);

        [PreserveSig]
        int SetCurrentPosition(ref Guid guidTimeFormat, IntPtr varPosition);

        [PreserveSig]
        int ReadSample(
            uint dwStreamIndex,
            uint dwControlFlags,
            out uint pdwActualStreamIndex,
            out uint pdwStreamFlags,
            out long pllTimestamp,
            out IMFSample ppSample);
    }

    [ComImport]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    [Guid("44ae0fa8-ea31-4109-8d2e-4cae4997c555")]
    private interface IMFMediaType
    {
        // IMFAttributes (indices 0..29)
        [PreserveSig] int GetItem(ref Guid guidKey, IntPtr pValue);
        [PreserveSig] int GetItemType(ref Guid guidKey, out int pType);
        [PreserveSig] int CompareItem(ref Guid guidKey, IntPtr value, [MarshalAs(UnmanagedType.Bool)] out bool pbResult);
        [PreserveSig] int Compare(IntPtr pTheirs, int matchType, [MarshalAs(UnmanagedType.Bool)] out bool pbResult);
        [PreserveSig] int GetUINT32(ref Guid guidKey, out uint punValue);
        [PreserveSig] int GetUINT64(ref Guid guidKey, out ulong punValue);
        [PreserveSig] int GetDouble(ref Guid guidKey, out double pfValue);
        [PreserveSig] int GetGUID(ref Guid guidKey, out Guid pguidValue);
        [PreserveSig] int GetStringLength(ref Guid guidKey, out uint pcchLength);
        [PreserveSig] int GetString(ref Guid guidKey, IntPtr pwszValue, uint cchBufSize, out uint pcchLength);
        [PreserveSig] int GetAllocatedString(ref Guid guidKey, out IntPtr ppwszValue, out uint pcchLength);
        [PreserveSig] int GetBlobSize(ref Guid guidKey, out uint pcbBlobSize);
        [PreserveSig] int GetBlob(ref Guid guidKey, IntPtr pBuf, uint cbBufSize, out uint pcbBlobSize);
        [PreserveSig] int GetAllocatedBlob(ref Guid guidKey, out IntPtr ppBuf, out uint pcbSize);
        [PreserveSig] int GetUnknown(ref Guid guidKey, ref Guid riid, out IntPtr ppv);
        [PreserveSig] int SetItem(ref Guid guidKey, IntPtr value);
        [PreserveSig] int DeleteItem(ref Guid guidKey);
        [PreserveSig] int DeleteAllItems();
        [PreserveSig] int SetUINT32(ref Guid guidKey, uint unValue);
        [PreserveSig] int SetUINT64(ref Guid guidKey, ulong unValue);
        [PreserveSig] int SetDouble(ref Guid guidKey, double fValue);
        [PreserveSig] int SetGUID(ref Guid guidKey, ref Guid guidValue);
    }

    [ComImport]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    [Guid("c40a00f2-b93a-4d80-ae8c-5a1c634f58e4")]
    private interface IMFSample
    {
        // IMFAttributes (indices 0..29)
        [PreserveSig] int GetItem(ref Guid guidKey, IntPtr pValue);
        [PreserveSig] int GetItemType(ref Guid guidKey, out int pType);
        [PreserveSig] int CompareItem(ref Guid guidKey, IntPtr value, [MarshalAs(UnmanagedType.Bool)] out bool pbResult);
        [PreserveSig] int Compare(IntPtr pTheirs, int matchType, [MarshalAs(UnmanagedType.Bool)] out bool pbResult);
        [PreserveSig] int GetUINT32(ref Guid guidKey, out uint punValue);
        [PreserveSig] int GetUINT64(ref Guid guidKey, out ulong punValue);
        [PreserveSig] int GetDouble(ref Guid guidKey, out double pfValue);
        [PreserveSig] int GetGUID(ref Guid guidKey, out Guid pguidValue);
        [PreserveSig] int GetStringLength(ref Guid guidKey, out uint pcchLength);
        [PreserveSig] int GetString(ref Guid guidKey, IntPtr pwszValue, uint cchBufSize, out uint pcchLength);
        [PreserveSig] int GetAllocatedString(ref Guid guidKey, out IntPtr ppwszValue, out uint pcchLength);
        [PreserveSig] int GetBlobSize(ref Guid guidKey, out uint pcbBlobSize);
        [PreserveSig] int GetBlob(ref Guid guidKey, IntPtr pBuf, uint cbBufSize, out uint pcbBlobSize);
        [PreserveSig] int GetAllocatedBlob(ref Guid guidKey, out IntPtr ppBuf, out uint pcbSize);
        [PreserveSig] int GetUnknown(ref Guid guidKey, ref Guid riid, out IntPtr ppv);
        [PreserveSig] int SetItem(ref Guid guidKey, IntPtr value);
        [PreserveSig] int DeleteItem(ref Guid guidKey);
        [PreserveSig] int DeleteAllItems();
        [PreserveSig] int SetUINT32(ref Guid guidKey, uint unValue);
        [PreserveSig] int SetUINT64(ref Guid guidKey, ulong unValue);
        [PreserveSig] int SetDouble(ref Guid guidKey, double fValue);
        [PreserveSig] int SetGUID(ref Guid guidKey, ref Guid guidValue);
        [PreserveSig] int SetString(ref Guid guidKey, [MarshalAs(UnmanagedType.LPWStr)] string wszValue);
        [PreserveSig] int SetBlob(ref Guid guidKey, IntPtr pBuf, uint cbBufSize);
        [PreserveSig] int SetUnknown(ref Guid guidKey, [MarshalAs(UnmanagedType.IUnknown)] object pUnknown);
        [PreserveSig] int LockStore();
        [PreserveSig] int UnlockStore();
        [PreserveSig] int GetCount(out uint pcItems);
        [PreserveSig] int GetItemByIndex(uint unIndex, out Guid pguidKey, IntPtr pValue);
        [PreserveSig] int CopyAllItems(IntPtr pDest);

        // IMFSample (indices 30..38)
        [PreserveSig] int GetSampleFlags(out uint pdwSampleFlags);
        [PreserveSig] int SetSampleFlags(uint dwSampleFlags);
        [PreserveSig] int GetSampleTime(out long phnsSampleTime);
        [PreserveSig] int SetSampleTime(long hnsSampleTime);
        [PreserveSig] int GetSampleDuration(out long phnsSampleDuration);
        [PreserveSig] int SetSampleDuration(long hnsSampleDuration);
        [PreserveSig] int GetBufferCount(out uint pdwBufferCount);
        [PreserveSig] int GetBufferByIndex(uint dwIndex, out IMFMediaBuffer ppBuffer);
        [PreserveSig] int ConvertToContiguousBuffer(out IMFMediaBuffer ppBuffer);
    }

    [ComImport]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    [Guid("045FA593-8799-42b8-BC8D-8968C6453507")]
    private interface IMFMediaBuffer
    {
        [PreserveSig]
        int Lock(out IntPtr ppbBuffer, out uint pcbMaxLength, out uint pcbCurrentLength);

        [PreserveSig]
        int Unlock();

        [PreserveSig]
        int GetCurrentLength(out uint pcbCurrentLength);

        [PreserveSig]
        int SetCurrentLength(uint cbCurrentLength);

        [PreserveSig]
        int GetMaxLength(out uint pcbMaxLength);
    }
}
