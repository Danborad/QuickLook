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
#include <ole2.h>

namespace
{
    std::atomic<bool> g_clipboardFallbackEnabled{ true };

    constexpr DWORD CLIPBOARD_TIMEOUT_MS = 150;
    constexpr DWORD CLIPBOARD_POLL_INTERVAL_MS = 5;

    bool ClearClipboardSafe()
    {
        const auto start = GetTickCount64();
        while (GetTickCount64() - start < CLIPBOARD_TIMEOUT_MS)
        {
            if (OpenClipboard(nullptr))
            {
                EmptyClipboard();
                CloseClipboard();
                return true;
            }
            Sleep(CLIPBOARD_POLL_INTERVAL_MS);
        }
        return false;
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
        const auto oleHr = OleInitialize(nullptr);

        CComPtr<IDataObject> clipboardBackup;
        const bool hadClipboardFormats = CountClipboardFormats() > 0;
        const bool backedUp = hadClipboardFormats && SUCCEEDED(OleGetClipboard(&clipboardBackup)) && clipboardBackup != nullptr;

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

        if (backedUp)
        {
            if (SUCCEEDED(OleSetClipboard(clipboardBackup)))
                OleFlushClipboard();
        }
        else if (!hadClipboardFormats && GetClipboardSequenceNumber() != seqBefore)
        {
            ClearClipboardSafe();
        }

        if (SUCCEEDED(oleHr))
            OleUninitialize();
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
