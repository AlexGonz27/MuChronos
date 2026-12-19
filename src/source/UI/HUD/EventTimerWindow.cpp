#include "stdafx.h"
#include "UI/HUD/EventTimerWindow.h"

#include "Audio/DSPlaySound.h"
#include "Core/Globals/InterfaceList.h"
#include "Render/Text/CUIRenderText.h"
#include "Render/Textures/ZzzOpenglUtil.h"
#include "UI/Core/WindowManager.h"
#include "UI/Core/WindowSystem.h"

#include "json.hpp"

#include <winhttp.h>
#pragma comment(lib, "winhttp.lib")

#include <algorithm>
#include <atomic>
#include <chrono>
#include <mutex>
#include <string>
#include <thread>
#include <vector>

namespace mu::ui::window
{
namespace
{
using Clock = std::chrono::steady_clock;

constexpr int kVisibleRows = 5;
constexpr float kRowHeight = 36.f;
constexpr float kRowStep = 39.f;
constexpr int kRefreshIntervalSec = 60;

struct EventItem
{
    std::wstring name;
    std::wstring detail;
    bool enabled = true;
    bool isActiveNow = false;
    int remainingSec = 0;
    int secondsUntil = 0;
};

CEventTimerWindow* g_eventTimerInstance = nullptr;
bool g_inEventPostRmlUi = false;

std::mutex g_eventsMutex;
std::vector<EventItem> g_events;
Clock::time_point g_lastFetchTime{};
Clock::time_point g_lastAttemptTime{};
std::atomic<bool> g_fetching{false};

std::wstring Utf8ToWide(const std::string& utf8)
{
    if (utf8.empty())
    {
        return L"";
    }
    const int needed = MultiByteToWideChar(CP_UTF8, 0, utf8.c_str(), static_cast<int>(utf8.size()), nullptr, 0);
    if (needed <= 0)
    {
        return L"";
    }
    std::wstring out(static_cast<size_t>(needed), L'\0');
    MultiByteToWideChar(CP_UTF8, 0, utf8.c_str(), static_cast<int>(utf8.size()), out.data(), needed);
    return out;
}

std::string HttpGetEventsJson()
{
    std::string body;
    HINTERNET hSession = WinHttpOpen(L"MuChronosClient/1.0", WINHTTP_ACCESS_TYPE_DEFAULT_PROXY, WINHTTP_NO_PROXY_NAME,
                                     WINHTTP_NO_PROXY_BYPASS, 0);
    if (!hSession)
    {
        return body;
    }

    WinHttpSetTimeouts(hSession, 2500, 2500, 2500, 3500);
    HINTERNET hConnect = WinHttpConnect(hSession, L"muchronos.online", INTERNET_DEFAULT_HTTPS_PORT, 0);
    if (hConnect)
    {
        HINTERNET hRequest = WinHttpOpenRequest(hConnect, L"GET", L"/api/events", nullptr, WINHTTP_NO_REFERER,
                                                WINHTTP_DEFAULT_ACCEPT_TYPES, WINHTTP_FLAG_SECURE);
        if (hRequest)
        {
            if (WinHttpSendRequest(hRequest, WINHTTP_NO_ADDITIONAL_HEADERS, 0, WINHTTP_NO_REQUEST_DATA, 0, 0, 0) &&
                WinHttpReceiveResponse(hRequest, nullptr))
            {
                DWORD bytesAvailable = 0;
                while (WinHttpQueryDataAvailable(hRequest, &bytesAvailable) && bytesAvailable > 0)
                {
                    std::string chunk(bytesAvailable, '\0');
                    DWORD bytesRead = 0;
                    if (WinHttpReadData(hRequest, chunk.data(), bytesAvailable, &bytesRead) && bytesRead > 0)
                    {
                        body.append(chunk.data(), bytesRead);
                    }
                    else
                    {
                        break;
                    }
                }
            }
            WinHttpCloseHandle(hRequest);
        }
        WinHttpCloseHandle(hConnect);
    }
    WinHttpCloseHandle(hSession);
    return body;
}

void TriggerFetchAsync(bool force)
{
    const auto now = Clock::now();
    {
        std::lock_guard<std::mutex> lock(g_eventsMutex);
        if (!force && g_lastAttemptTime.time_since_epoch().count() > 0)
        {
            const auto secSince = std::chrono::duration<double>(now - g_lastAttemptTime).count();
            if (secSince < kRefreshIntervalSec)
            {
                return;
            }
        }
        g_lastAttemptTime = now;
    }

    if (g_fetching.exchange(true))
    {
        return;
    }

    std::thread([]() {
        const std::string raw = HttpGetEventsJson();
        if (!raw.empty())
        {
            try
            {
                const auto doc = nlohmann::json::parse(raw);
                if (doc.contains("events") && doc["events"].is_array())
                {
                    std::vector<EventItem> parsed;
                    for (const auto& ev : doc["events"])
                    {
                        if (!ev.value("enabled", false))
                        {
                            continue;
                        }
                        EventItem item;
                        item.name = Utf8ToWide(ev.value("name", ""));
                        const std::string maps = ev.value("maps", "");
                        const std::string reward = ev.value("reward", "");
                        item.detail = Utf8ToWide(maps + "  -  " + reward);
                        item.enabled = true;
                        item.isActiveNow = ev.value("isActiveNow", false);
                        item.remainingSec = ev.value("remainingSeconds", 0);
                        item.secondsUntil = ev.value("secondsUntil", 0);
                        parsed.push_back(std::move(item));
                    }

                    std::lock_guard<std::mutex> lock(g_eventsMutex);
                    g_events = std::move(parsed);
                    g_lastFetchTime = Clock::now();
                }
            }
            catch (...)
            {
            }
        }
        g_fetching.store(false);
    }).detach();
}

bool IsMouseIn(int x, int y, int w, int h)
{
    return MouseX >= x && MouseX < (x + w) && MouseY >= y && MouseY < (y + h);
}

void DrawBox(float x, float y, float w, float h, BYTE r, BYTE g, BYTE b, BYTE a)
{
    SetRenderColor(r, g, b, a);
    RenderColor(x, y, w, h, 0.f, 0);
}

void DrawOutline(float x, float y, float w, float h, float t, BYTE r, BYTE g, BYTE b, BYTE a)
{
    DrawBox(x, y, w, t, r, g, b, a);
    DrawBox(x, y + h - t, w, t, r, g, b, a);
    DrawBox(x, y, t, h, r, g, b, a);
    DrawBox(x + w - t, y, t, h, r, g, b, a);
}

void FormatTimer(int totalSec, wchar_t* out, size_t len)
{
    if (totalSec < 0)
    {
        totalSec = 0;
    }
    const int h = totalSec / 3600;
    const int m = (totalSec % 3600) / 60;
    const int s = totalSec % 60;
    mu_swprintf_s(out, len, L"%02d:%02d:%02d", h, m, s);
}
} // namespace

CEventTimerWindow::CEventTimerWindow() = default;

CEventTimerWindow::~CEventTimerWindow()
{
    Release();
}

bool CEventTimerWindow::Create(CManager* pNewUIMng)
{
    if (pNewUIMng == nullptr)
    {
        return false;
    }

    m_pNewUIMng = pNewUIMng;
    m_pNewUIMng->AddUIObj(INTERFACE_EVENT_TIMER, this);
    g_eventTimerInstance = this;
    Show(false);
    TriggerFetchAsync(true);
    return true;
}

void CEventTimerWindow::Release()
{
    if (g_eventTimerInstance == this)
    {
        g_eventTimerInstance = nullptr;
    }
    if (m_pNewUIMng)
    {
        m_pNewUIMng->RemoveUIObj(this);
        m_pNewUIMng = nullptr;
    }
}

void CEventTimerWindow::SetPos(int x, int y)
{
    m_Pos.x = std::clamp(x, 0, 640 - m_Width);
    m_Pos.y = std::clamp(y, 0, 480 - m_Height);
}

void CEventTimerWindow::OnOpen()
{
    TriggerFetchAsync(true);
}

bool CEventTimerWindow::UpdateMouseEvent()
{
    if (m_bDragging)
    {
        if (IsRepeat(VK_LBUTTON))
        {
            SetPos(MouseX - m_DragOffset.x, MouseY - m_DragOffset.y);
            return false;
        }
        m_bDragging = false;
    }

    if (!IsMouseIn(m_Pos.x, m_Pos.y, m_Width, m_Height))
    {
        return true;
    }

    int totalCount = 0;
    {
        std::lock_guard<std::mutex> lock(g_eventsMutex);
        totalCount = static_cast<int>(g_events.size());
    }
    const int maxScroll = std::max(0, totalCount - kVisibleRows);

    if (MouseWheel != 0)
    {
        if (MouseWheel > 0)
        {
            m_ScrollOffset = std::max(0, m_ScrollOffset - 1);
        }
        else
        {
            m_ScrollOffset = std::min(maxScroll, m_ScrollOffset + 1);
        }
        MouseWheel = 0;
        return false;
    }

    // Close button [x + w - 19, y + 6, 14 x 15]
    if (IsMouseIn(m_Pos.x + m_Width - 19, m_Pos.y + 6, 14, 15) && IsRelease(VK_LBUTTON))
    {
        g_pNewUISystem->Hide(INTERFACE_EVENT_TIMER);
        PlayBuffer(SOUND_CLICK01);
        return false;
    }

    // Scrollbar click
    const int sbX = m_Pos.x + m_Width - 15;
    const int sbY = m_Pos.y + 32;
    const int sbH = 192;
    if (maxScroll > 0 && IsMouseIn(sbX - 2, sbY, 12, sbH) && IsPress(VK_LBUTTON))
    {
        const float ratio = std::clamp(static_cast<float>(MouseY - sbY) / static_cast<float>(sbH), 0.f, 1.f);
        m_ScrollOffset = static_cast<int>(ratio * static_cast<float>(maxScroll) + 0.5f);
        return false;
    }

    // Title bar drag
    if (IsMouseIn(m_Pos.x, m_Pos.y, m_Width, 26) && IsPress(VK_LBUTTON))
    {
        m_bDragging = true;
        m_DragOffset.x = MouseX - m_Pos.x;
        m_DragOffset.y = MouseY - m_Pos.y;
        return false;
    }

    return false;
}

bool CEventTimerWindow::UpdateKeyEvent()
{
    if (g_pNewUISystem->IsVisible(INTERFACE_EVENT_TIMER) && IsPress(VK_ESCAPE))
    {
        g_pNewUISystem->Hide(INTERFACE_EVENT_TIMER);
        PlayBuffer(SOUND_CLICK01);
        return false;
    }
    return true;
}

bool CEventTimerWindow::Update()
{
    TriggerFetchAsync(false);
    return true;
}

void CEventTimerWindow::RenderFrame(float x, float y, float w, float h, int visibleStart, int visibleEnd, int totalCount)
{
    DrawBox(x + 3.f, y + 3.f, w, h, 0, 0, 0, 145);
    DrawBox(x, y, w, h, 18, 17, 21, 236);

    // Classic MU Season 6 bronze/gold beveled borders
    DrawOutline(x, y, w, h, 1.f, 20, 16, 10, 255);
    DrawOutline(x + 1.f, y + 1.f, w - 2.f, h - 2.f, 1.5f, 148, 118, 66, 255);
    DrawOutline(x + 3.f, y + 3.f, w - 6.f, h - 6.f, 1.f, 68, 54, 32, 255);

    const float rsz = 4.f;
    DrawBox(x + 1.5f, y + 1.5f, rsz, rsz, 192, 156, 88, 255);
    DrawBox(x + w - 5.5f, y + 1.5f, rsz, rsz, 192, 156, 88, 255);
    DrawBox(x + 1.5f, y + h - 5.5f, rsz, rsz, 192, 156, 88, 255);
    DrawBox(x + w - 5.5f, y + h - 5.5f, rsz, rsz, 192, 156, 88, 255);

    // Header
    DrawBox(x + 4.f, y + 4.f, w - 8.f, 22.f, 32, 27, 20, 250);
    DrawBox(x + 4.f, y + 26.f, w - 8.f, 1.f, 120, 96, 54, 255);

    const bool hoverClose = IsMouseIn(static_cast<int>(x) + m_Width - 19, static_cast<int>(y) + 6, 14, 15);
    DrawBox(x + w - 19.f, y + 6.f, 14.f, 15.f, hoverClose ? 95 : 64, 24, 22, 255);
    DrawOutline(x + w - 19.f, y + 6.f, 14.f, 15.f, 1.f, 146, 118, 66, 255);

    // Scrollbar track & thumb
    const float sbX = x + w - 15.f;
    const float sbY = y + 32.f;
    const float sbW = 7.f;
    const float sbH = 192.f;
    DrawBox(sbX, sbY, sbW, sbH, 14, 13, 12, 245);
    DrawOutline(sbX, sbY, sbW, sbH, 1.f, 68, 54, 32, 255);

    if (totalCount > kVisibleRows)
    {
        const float ratio = static_cast<float>(kVisibleRows) / static_cast<float>(totalCount);
        const float thumbH = std::max(24.f, sbH * ratio);
        const int maxScroll = totalCount - kVisibleRows;
        const float scrollFrac = maxScroll > 0 ? static_cast<float>(visibleStart) / static_cast<float>(maxScroll) : 0.f;
        const float thumbY = sbY + 1.f + (sbH - thumbH - 2.f) * scrollFrac;
        DrawBox(sbX + 1.f, thumbY, sbW - 2.f, thumbH, 152, 120, 66, 255);
        DrawOutline(sbX + 1.f, thumbY, sbW - 2.f, thumbH, 1.f, 210, 176, 108, 255);
    }
    else
    {
        DrawBox(sbX + 1.f, sbY + 1.f, sbW - 2.f, sbH - 2.f, 75, 62, 38, 180);
    }
    (void)visibleEnd;
}

bool CEventTimerWindow::Render()
{
    if (!g_inEventPostRmlUi)
    {
        return true;
    }

    std::vector<EventItem> items;
    double elapsedSinceFetch = 0.0;
    {
        std::lock_guard<std::mutex> lock(g_eventsMutex);
        items = g_events;
        if (g_lastFetchTime.time_since_epoch().count() > 0)
        {
            elapsedSinceFetch = std::max(0.0, std::chrono::duration<double>(Clock::now() - g_lastFetchTime).count());
        }
    }

    const int totalCount = static_cast<int>(items.size());
    const int maxScroll = std::max(0, totalCount - kVisibleRows);
    m_ScrollOffset = std::clamp(m_ScrollOffset, 0, maxScroll);
    const int visibleStart = m_ScrollOffset;
    const int visibleEnd = std::min(totalCount, visibleStart + kVisibleRows);

    const float x = static_cast<float>(m_Pos.x);
    const float y = static_cast<float>(m_Pos.y);
    const float w = static_cast<float>(m_Width);
    const float h = static_cast<float>(m_Height);

    EnableAlphaTest();
    RenderFrame(x, y, w, h, visibleStart, visibleEnd, totalCount);
    EndRenderColor();

    wchar_t titleBuf[64];
    if (totalCount > 0)
    {
        mu_swprintf_s(titleBuf, std::size(titleBuf), L"EVENTOS & INVASIONES (%d-%d / %d)", visibleStart + 1, visibleEnd,
                      totalCount);
    }
    else
    {
        mu_swprintf_s(titleBuf, std::size(titleBuf), L"EVENTOS & INVASIONES");
    }

    g_pRenderText->SetBgColor(0, 0, 0, 0);
    g_pRenderText->SetFont(g_hFontBold);
    g_pRenderText->SetTextColor(240, 204, 118, 255);
    g_pRenderText->RenderText(m_Pos.x + 10, m_Pos.y + 9, titleBuf, m_Width - 34, 0, RT3_SORT_LEFT);

    g_pRenderText->SetTextColor(240, 210, 180, 255);
    g_pRenderText->RenderText(m_Pos.x + m_Width - 19, m_Pos.y + 8, L"X", 14, 14, RT3_SORT_CENTER);

    if (totalCount == 0)
    {
        g_pRenderText->SetFont(g_hFont);
        g_pRenderText->SetTextColor(175, 168, 148, 255);
        g_pRenderText->RenderText(m_Pos.x + 12, m_Pos.y + 110, L"Sincronizando horarios con el servidor...", m_Width - 34,
                                  0, RT3_SORT_CENTER);
        DisableAlphaBlend();
        return true;
    }

    const int deltaSec = static_cast<int>(elapsedSinceFetch);
    const float rowW = w - 28.f;
    for (int i = visibleStart; i < visibleEnd; ++i)
    {
        const auto& ev = items[static_cast<size_t>(i)];
        const float ry = y + 32.f + static_cast<float>(i - visibleStart) * kRowStep;

        EnableAlphaTest();
        DrawBox(x + 8.f, ry, rowW, kRowHeight, 13, 13, 17, 220);
        DrawOutline(x + 8.f, ry, rowW, kRowHeight, 1.f, 56, 48, 36, 255);
        EndRenderColor();

        wchar_t timeBuf[32];
        bool liveNow = ev.isActiveNow;
        int shownSec = 0;
        if (liveNow)
        {
            shownSec = std::max(0, ev.remainingSec - deltaSec);
            if (shownSec == 0)
            {
                TriggerFetchAsync(true);
            }
            const int mm = shownSec / 60;
            const int ss = shownSec % 60;
            mu_swprintf_s(timeBuf, std::size(timeBuf), L"ACTIVO %02d:%02d", mm, ss);
        }
        else
        {
            shownSec = std::max(0, ev.secondsUntil - deltaSec);
            if (shownSec == 0)
            {
                TriggerFetchAsync(true);
            }
            FormatTimer(shownSec, timeBuf, std::size(timeBuf));
        }

        g_pRenderText->SetBgColor(0, 0, 0, 0);
        g_pRenderText->SetFont(g_hFontBold);
        g_pRenderText->SetTextColor(242, 236, 224, 255);
        g_pRenderText->RenderText(static_cast<int>(x + 14), static_cast<int>(ry + 5), ev.name.c_str(),
                                  static_cast<int>(rowW - 86), 0, RT3_SORT_LEFT);

        if (liveNow)
        {
            g_pRenderText->SetTextColor(88, 230, 141, 255);
        }
        else
        {
            g_pRenderText->SetTextColor(240, 200, 105, 255);
        }
        g_pRenderText->RenderText(static_cast<int>(x + 8 + rowW - 84), static_cast<int>(ry + 5), timeBuf, 78, 0,
                                  RT3_SORT_RIGHT);

        g_pRenderText->SetFont(g_hFont);
        g_pRenderText->SetTextColor(154, 148, 138, 255);
        g_pRenderText->RenderText(static_cast<int>(x + 14), static_cast<int>(ry + 20), ev.detail.c_str(),
                                  static_cast<int>(rowW - 12), 0, RT3_SORT_LEFT);
    }

    DisableAlphaBlend();
    return true;
}

float CEventTimerWindow::GetLayerDepth()
{
    return 4.6f;
}

void RenderEventTimerPostRmlUi()
{
    if (g_eventTimerInstance == nullptr || !g_pNewUISystem || !g_pNewUISystem->IsVisible(INTERFACE_EVENT_TIMER))
    {
        return;
    }
    g_inEventPostRmlUi = true;
    g_eventTimerInstance->Render();
    g_inEventPostRmlUi = false;
}
} // namespace mu::ui::window
