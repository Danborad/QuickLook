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

#include "stdafx.h"
#include "Everything.h"

#include <atomic>
#include <cstring>
#include <vector>

namespace
{
    std::atomic<bool> g_clipboardFallbackEnabled{ true };

    constexpr DWORD CLIPBOARD_TIMEOUT_MS = 150;
    constexpr DWORD CLIPBOARD_POLL_INTERVAL_MS = 5;
    constexpr SIZE_T MAX_SINGLE_FORMAT_BYTES = 32 * 1024 * 1024;
    constexpr SIZE_T MAX_TOTAL_SNAPSHOT_BYTES = 64 * 1024 * 1024;

    struct ClipboardEntry
    {
        UINT format;
        std::vector<BYTE> data;
    };

    bool OpenClipboardWithRetry()
    {
        const auto start = GetTickCount64();
        while (GetTickCount64() - start < CLIPBOARD_TIMEOUT_MS)
        {
            if (OpenClipboard(nullptr))
                return true;
            Sleep(CLIPBOARD_POLL_INTERVAL_MS);
        }
        return false;
    }

    bool ClearClipboardSafe()
    {
        if (!OpenClipboardWithRetry())
            return false;

        EmptyClipboard();
        CloseClipboard();
        return true;
    }

    bool IsSafeHGlobalFormat(UINT format)
    {
        switch (format)
        {
        case CF_BITMAP:
        case CF_METAFILEPICT:
        case CF_PALETTE:
        case CF_ENHMETAFILE:
        case CF_OWNERDISPLAY:
        case CF_DSPBITMAP:
        case CF_DSPMETAFILEPICT:
        case CF_DSPENHMETAFILE:
            return false;
        default:
            break;
        }

        if ((format >= CF_PRIVATEFIRST && format <= CF_PRIVATELAST) ||
            (format >= CF_GDIOBJFIRST && format <= CF_GDIOBJLAST))
        {
            return false;
        }

        if (format >= 0xC000)
        {
            WCHAR name[256] = {};
            if (GetClipboardFormatNameW(format, name, static_cast<int>(sizeof(name) / sizeof(name[0]))) > 0)
            {
                if (_wcsicmp(name, L"DataObject") == 0 ||
                    _wcsicmp(name, L"Ole Private Data") == 0 ||
                    _wcsicmp(name, L"Object Descriptor") == 0 ||
                    _wcsicmp(name, L"Link Source") == 0 ||
                    _wcsicmp(name, L"Link Source Descriptor") == 0 ||
                    _wcsicmp(name, L"Embed Source") == 0 ||
                    _wcsicmp(name, L"Embedded Object") == 0)
                {
                    return false;
                }
            }
        }

        return true;
    }

    bool CaptureClipboardSnapshot(std::vector<ClipboardEntry>& snapshot, bool& hadFormats)
    {
        snapshot.clear();

        if (CountClipboardFormats() == 0)
        {
            hadFormats = false;
            return true;
        }

        hadFormats = true;
        if (!OpenClipboardWithRetry())
            return false;

        SIZE_T totalBytes = 0;
        UINT format = 0;
        while ((format = EnumClipboardFormats(format)) != 0)
        {
            if (!IsSafeHGlobalFormat(format))
                continue;

            const auto hData = GetClipboardData(format);
            if (hData == nullptr)
                continue;

            if (GlobalFlags(hData) == GMEM_INVALID_HANDLE)
                continue;

            const SIZE_T size = GlobalSize(hData);
            if (size == 0 || size > MAX_SINGLE_FORMAT_BYTES || totalBytes + size > MAX_TOTAL_SNAPSHOT_BYTES)
                continue;

            const auto pData = GlobalLock(hData);
            if (pData == nullptr)
                continue;

            ClipboardEntry entry;
            entry.format = format;
            entry.data.resize(size);
            std::memcpy(entry.data.data(), pData, size);
            GlobalUnlock(hData);

            totalBytes += size;
            snapshot.push_back(std::move(entry));
        }

        CloseClipboard();
        return true;
    }

    bool RestoreClipboardSnapshot(const std::vector<ClipboardEntry>& snapshot)
    {
        if (!OpenClipboardWithRetry())
            return false;

        EmptyClipboard();
        for (const auto& entry : snapshot)
        {
            const auto hMem = GlobalAlloc(GMEM_MOVEABLE, entry.data.size());
            if (hMem == nullptr)
                continue;

            const auto pMem = GlobalLock(hMem);
            if (pMem == nullptr)
            {
                GlobalFree(hMem);
                continue;
            }

            std::memcpy(pMem, entry.data.data(), entry.data.size());
            GlobalUnlock(hMem);

            if (SetClipboardData(entry.format, hMem) == nullptr)
                GlobalFree(hMem);
        }

        CloseClipboard();
        return true;
    }

    bool ReadClipboardTextLine(PWCHAR buffer)
    {
        if (!OpenClipboard(nullptr))
            return false;

        auto hData = GetClipboardData(CF_UNICODETEXT);
        if (hData == nullptr)
        {
            CloseClipboard();
            return false;
        }

        auto pText = static_cast<PWCHAR>(GlobalLock(hData));
        if (pText == nullptr)
        {
            CloseClipboard();
            return false;
        }

        auto p = wcsstr(pText, L"\r\n");
        auto l = p == nullptr ? wcslen(pText) : static_cast<size_t>(p - pText);
        if (l >= MAX_PATH_EX)
            l = MAX_PATH_EX - 1;
        if (l > 0)
            wcsncpy_s(buffer, MAX_PATH_EX, pText, l);

        GlobalUnlock(hData);
        CloseClipboard();
        return buffer[0] != L'\0';
    }
}

void Everything::SetClipboardFallbackEnabled(bool enabled)
{
    g_clipboardFallbackEnabled.store(enabled);
}

bool Everything::IsClipboardFallbackEnabled()
{
    return g_clipboardFallbackEnabled.load();
}

void Everything::GetSelected(PWCHAR buffer)
{
    if (buffer == nullptr)
        return;

    auto hWinFG = GetForegroundWindow();

    // Everything v1.5 IPC via hidden window.
    HWND hWinI = FindWindowExW(hWinFG, NULL, EVERYTHING_IPC_HIDDEN_WIN_CLASS, NULL);

    if (hWinI != nullptr) {
        int pLength = GetWindowTextLength(hWinI);
        wchar_t* pText = new wchar_t[pLength + 1];
        GetWindowText(hWinI, pText, pLength + 1);
        wcsncpy_s(buffer, MAX_PATH_EX, pText, pLength);
        delete[] pText;
        return; // Success. Clipboard access unnecessary.
    }

    if (!g_clipboardFallbackEnabled.load())
        return;

    HWND hWin = FindWindowW(EVERYTHING_IPC_WINDOW_CLASS, NULL);

    if (hWin != nullptr) {
        std::vector<ClipboardEntry> clipboardBackup;
        bool hadClipboardFormats = false;
        const bool captured = CaptureClipboardSnapshot(clipboardBackup, hadClipboardFormats);

        const DWORD seqBefore = GetClipboardSequenceNumber();

        // Everything 1.4 IPC Clipboard
        SendMessageW(
            hWin,
            WM_COMMAND,
            MAKEWPARAM(EVERYTHING_IPC_COPY_TO_CLIPBOARD, 0),
            0);

        const auto start = GetTickCount64();
        while (GetTickCount64() - start < CLIPBOARD_TIMEOUT_MS)
        {
            if (GetClipboardSequenceNumber() != seqBefore && ReadClipboardTextLine(buffer))
                break;
            Sleep(CLIPBOARD_POLL_INTERVAL_MS);
        }

        if (buffer[0] == L'\0')
            ReadClipboardTextLine(buffer);

        if (GetClipboardSequenceNumber() != seqBefore)
        {
            if (captured && !clipboardBackup.empty())
                RestoreClipboardSnapshot(clipboardBackup);
            else if (captured && !hadClipboardFormats)
                ClearClipboardSafe();
        }
    }
}

bool Everything::MatchClass(PWCHAR classBuffer)
{
    WCHAR sMatchC[256] = { '\0' };
    WCHAR sMatchS[256] = EVERYTHING_IPC_WINDOW_CLASS;
    size_t iLen = wcslen(sMatchS);
    wcsncpy_s(sMatchC, classBuffer, iLen);
    return (0 == wcscmp(sMatchC, sMatchS));
}
