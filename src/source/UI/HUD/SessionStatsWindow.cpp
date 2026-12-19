#include "stdafx.h"
#include "UI/HUD/SessionStatsWindow.h"

#include "Audio/DSPlaySound.h"
#include "Core/Globals/InterfaceList.h"
#include "GameLogic/Metrics/SessionStatsTracker.h"
#include "Render/Text/CUIRenderText.h"
#include "Render/Textures/ZzzOpenglUtil.h"
#include "UI/Core/WindowManager.h"
#include "UI/Core/WindowSystem.h"

#include <algorithm>
#include <cstdio>

namespace mu::ui::window
{
namespace
{
CSessionStatsWindow* g_sessionStatsInstance = nullptr;
bool g_inPostRmlUiPass = false;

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

void FormatNumber(std::uint64_t val, wchar_t* out, size_t len)
{
    if (val >= 1000000000ULL)
    {
        mu_swprintf_s(out, len, L"%.2fB", static_cast<double>(val) / 1e9);
    }
    else if (val >= 1000000ULL)
    {
        mu_swprintf_s(out, len, L"%.2fM", static_cast<double>(val) / 1e6);
    }
    else if (val >= 1000ULL)
    {
        const auto thousands = val / 1000ULL;
        const auto rem = val % 1000ULL;
        if (thousands >= 1000ULL)
        {
            mu_swprintf_s(out, len, L"%.1fM", static_cast<double>(val) / 1e6);
        }
        else
        {
            mu_swprintf_s(out, len, L"%llu,%03llu", static_cast<unsigned long long>(thousands),
                          static_cast<unsigned long long>(rem));
        }
    }
    else
    {
        mu_swprintf_s(out, len, L"%llu", static_cast<unsigned long long>(val));
    }
}

void FormatCompactRate(double val, wchar_t* out, size_t len)
{
    if (val >= 1e9)
    {
        mu_swprintf_s(out, len, L"%.1fB", val / 1e9);
    }
    else if (val >= 1e6)
    {
        mu_swprintf_s(out, len, L"%.1fM", val / 1e6);
    }
    else if (val >= 1e3)
    {
        mu_swprintf_s(out, len, L"%.1fk", val / 1e3);
    }
    else
    {
        mu_swprintf_s(out, len, L"%llu", static_cast<unsigned long long>(val + 0.5));
    }
}
} // namespace

CSessionStatsWindow::CSessionStatsWindow() = default;

CSessionStatsWindow::~CSessionStatsWindow()
{
    Release();
}

bool CSessionStatsWindow::Create(CManager* pNewUIMng)
{
    if (pNewUIMng == nullptr)
    {
        return false;
    }

    m_pNewUIMng = pNewUIMng;
    m_pNewUIMng->AddUIObj(INTERFACE_SESSION_STATS, this);
    g_sessionStatsInstance = this;
    Show(false);
    return true;
}

void CSessionStatsWindow::Release()
{
    if (g_sessionStatsInstance == this)
    {
        g_sessionStatsInstance = nullptr;
    }
    if (m_pNewUIMng)
    {
        m_pNewUIMng->RemoveUIObj(this);
        m_pNewUIMng = nullptr;
    }
}

void CSessionStatsWindow::SetPos(int x, int y)
{
    m_Pos.x = std::clamp(x, 0, 640 - m_Width);
    m_Pos.y = std::clamp(y, 0, 480 - m_Height);
}

bool CSessionStatsWindow::UpdateMouseEvent()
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

    // Reset button [x + w - 58, y + 6, 36 x 15]
    if (IsMouseIn(m_Pos.x + m_Width - 58, m_Pos.y + 6, 36, 15) && IsRelease(VK_LBUTTON))
    {
        GameLogic::Metrics::SessionStatsTracker::Reset();
        PlayBuffer(SOUND_CLICK01);
        return false;
    }

    // Close button [x + w - 19, y + 6, 14 x 15]
    if (IsMouseIn(m_Pos.x + m_Width - 19, m_Pos.y + 6, 14, 15) && IsRelease(VK_LBUTTON))
    {
        g_pNewUISystem->Hide(INTERFACE_SESSION_STATS);
        PlayBuffer(SOUND_CLICK01);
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

bool CSessionStatsWindow::UpdateKeyEvent()
{
    if (g_pNewUISystem->IsVisible(INTERFACE_SESSION_STATS) && IsPress(VK_ESCAPE))
    {
        g_pNewUISystem->Hide(INTERFACE_SESSION_STATS);
        PlayBuffer(SOUND_CLICK01);
        return false;
    }
    return true;
}

bool CSessionStatsWindow::Update()
{
    return true;
}

void CSessionStatsWindow::RenderFrame(float x, float y, float w, float h)
{
    // Drop shadow
    DrawBox(x + 3.f, y + 3.f, w, h, 0, 0, 0, 140);
    // Dark textured MU stone background
    DrawBox(x, y, w, h, 18, 17, 21, 232);

    // Classic MU Season 6 bronze/gold beveled borders
    DrawOutline(x, y, w, h, 1.f, 20, 16, 10, 255);
    DrawOutline(x + 1.f, y + 1.f, w - 2.f, h - 2.f, 1.5f, 148, 118, 66, 255);
    DrawOutline(x + 3.f, y + 3.f, w - 6.f, h - 6.f, 1.f, 68, 54, 32, 255);

    // Corner bronze rivets
    const float rsz = 4.f;
    DrawBox(x + 1.5f, y + 1.5f, rsz, rsz, 192, 156, 88, 255);
    DrawBox(x + w - 5.5f, y + 1.5f, rsz, rsz, 192, 156, 88, 255);
    DrawBox(x + 1.5f, y + h - 5.5f, rsz, rsz, 192, 156, 88, 255);
    DrawBox(x + w - 5.5f, y + h - 5.5f, rsz, rsz, 192, 156, 88, 255);

    // Header bar
    DrawBox(x + 4.f, y + 4.f, w - 8.f, 22.f, 32, 27, 20, 250);
    DrawBox(x + 4.f, y + 26.f, w - 8.f, 1.f, 120, 96, 54, 255);

    // [Reset] button
    const bool hoverReset = IsMouseIn(static_cast<int>(x) + m_Width - 58, static_cast<int>(y) + 6, 36, 15);
    DrawBox(x + w - 58.f, y + 6.f, 36.f, 15.f, hoverReset ? 68 : 48, hoverReset ? 54 : 38, 26, 255);
    DrawOutline(x + w - 58.f, y + 6.f, 36.f, 15.f, 1.f, 146, 118, 66, 255);

    // [X] close button
    const bool hoverClose = IsMouseIn(static_cast<int>(x) + m_Width - 19, static_cast<int>(y) + 6, 14, 15);
    DrawBox(x + w - 19.f, y + 6.f, 14.f, 15.f, hoverClose ? 95 : 64, 24, 22, 255);
    DrawOutline(x + w - 19.f, y + 6.f, 14.f, 15.f, 1.f, 146, 118, 66, 255);
}

void CSessionStatsWindow::RenderMetricRow(float x, float y, float w, const wchar_t* title, BYTE r, BYTE g, BYTE b,
                                          const wchar_t* mainRate, const wchar_t* rightSub, const wchar_t* bottomText)
{
    // Recessed MU inner panel
    DrawBox(x + 8.f, y, w - 16.f, 46.f, 13, 13, 17, 215);
    DrawOutline(x + 8.f, y, w - 16.f, 46.f, 1.f, 56, 48, 36, 255);
    // Colored diamond/square indicator
    DrawBox(x + 14.f, y + 6.f, 5.f, 5.f, r, g, b, 255);
    EndRenderColor();

    g_pRenderText->SetBgColor(0, 0, 0, 0);

    g_pRenderText->SetFont(g_hFontBold);
    g_pRenderText->SetTextColor(r, g, b, 255);
    g_pRenderText->RenderText(static_cast<int>(x + 22), static_cast<int>(y + 4), title, 120, 0, RT3_SORT_LEFT);

    g_pRenderText->SetTextColor(246, 242, 232, 255);
    g_pRenderText->RenderText(static_cast<int>(x + 14), static_cast<int>(y + 17), mainRate, 135, 0, RT3_SORT_LEFT);

    g_pRenderText->SetFont(g_hFont);
    g_pRenderText->SetTextColor(215, 195, 145, 255);
    g_pRenderText->RenderText(static_cast<int>(x + 120), static_cast<int>(y + 18), rightSub, static_cast<int>(w - 134),
                              0, RT3_SORT_RIGHT);

    g_pRenderText->SetTextColor(152, 148, 138, 255);
    g_pRenderText->RenderText(static_cast<int>(x + 14), static_cast<int>(y + 32), bottomText, static_cast<int>(w - 28),
                              0, RT3_SORT_LEFT);

    EnableAlphaTest();
}

bool CSessionStatsWindow::Render()
{
    if (!g_inPostRmlUiPass)
    {
        return true;
    }

    const auto snap = GameLogic::Metrics::SessionStatsTracker::GetSnapshot();
    const float x = static_cast<float>(m_Pos.x);
    const float y = static_cast<float>(m_Pos.y);
    const float w = static_cast<float>(m_Width);
    const float h = static_cast<float>(m_Height);

    EnableAlphaTest();
    RenderFrame(x, y, w, h);
    EndRenderColor();

    // Header text
    const int totalSec = static_cast<int>(snap.elapsedSeconds);
    const int mins = totalSec / 60;
    const int secs = totalSec % 60;
    wchar_t timerBuf[32];
    mu_swprintf_s(timerBuf, std::size(timerBuf), L"%02d:%02d", mins, secs);

    g_pRenderText->SetBgColor(0, 0, 0, 0);
    g_pRenderText->SetFont(g_hFontBold);
    g_pRenderText->SetTextColor(240, 204, 118, 255);
    g_pRenderText->RenderText(m_Pos.x + 10, m_Pos.y + 9, L"ESTADISTICAS", 95, 0, RT3_SORT_LEFT);

    g_pRenderText->SetFont(g_hFont);
    g_pRenderText->SetTextColor(172, 164, 144, 255);
    g_pRenderText->RenderText(m_Pos.x + 104, m_Pos.y + 9, timerBuf, 50, 0, RT3_SORT_LEFT);

    g_pRenderText->SetFont(g_hFontBold);
    g_pRenderText->SetTextColor(238, 224, 185, 255);
    g_pRenderText->RenderText(m_Pos.x + m_Width - 58, m_Pos.y + 8, L"Reset", 36, 14, RT3_SORT_CENTER);

    g_pRenderText->SetTextColor(240, 210, 180, 255);
    g_pRenderText->RenderText(m_Pos.x + m_Width - 19, m_Pos.y + 8, L"X", 14, 14, RT3_SORT_CENTER);

    EnableAlphaTest();

    // 1. Damage row
    wchar_t dmgPerMinStr[32], dpsStr[32], dmgTotalStr[32], dmgMaxStr[32], dmgMain[48], dmgSub[32], dmgBot[64];
    FormatNumber(static_cast<std::uint64_t>(snap.damagePerMin + 0.5), dmgPerMinStr, std::size(dmgPerMinStr));
    FormatCompactRate(snap.dps, dpsStr, std::size(dpsStr));
    FormatNumber(snap.totalDamage, dmgTotalStr, std::size(dmgTotalStr));
    FormatNumber(snap.maxHit, dmgMaxStr, std::size(dmgMaxStr));
    mu_swprintf_s(dmgMain, std::size(dmgMain), L"%ls / min", dmgPerMinStr);
    mu_swprintf_s(dmgSub, std::size(dmgSub), L"%ls DPS", dpsStr);
    mu_swprintf_s(dmgBot, std::size(dmgBot), L"Total: %ls  |  Max: %ls", dmgTotalStr, dmgMaxStr);
    RenderMetricRow(x, y + 32.f, w, L"DA\u00D1O", 226, 98, 86, dmgMain, dmgSub, dmgBot);

    // 2. Experience row
    wchar_t expMinStr[32], expHrStr[32], expTotStr[32], expMain[48], expSub[32], expBot[64];
    FormatNumber(static_cast<std::uint64_t>(snap.expPerMin + 0.5), expMinStr, std::size(expMinStr));
    FormatCompactRate(snap.expPerHour, expHrStr, std::size(expHrStr));
    FormatNumber(snap.totalExperience, expTotStr, std::size(expTotStr));
    mu_swprintf_s(expMain, std::size(expMain), L"%ls / min", expMinStr);
    mu_swprintf_s(expSub, std::size(expSub), L"%ls / h", expHrStr);
    mu_swprintf_s(expBot, std::size(expBot), L"Ganada: +%ls", expTotStr);
    RenderMetricRow(x, y + 83.f, w, L"EXPERIENCIA", 102, 192, 240, expMain, expSub, expBot);

    // 3. Zen row
    wchar_t zenMinStr[32], zenHrStr[32], zenTotStr[32], zenMain[48], zenSub[32], zenBot[64];
    FormatNumber(static_cast<std::uint64_t>(snap.zenPerMin + 0.5), zenMinStr, std::size(zenMinStr));
    FormatCompactRate(snap.zenPerHour, zenHrStr, std::size(zenHrStr));
    FormatNumber(snap.totalZen, zenTotStr, std::size(zenTotStr));
    mu_swprintf_s(zenMain, std::size(zenMain), L"%ls / min", zenMinStr);
    mu_swprintf_s(zenSub, std::size(zenSub), L"%ls / h", zenHrStr);
    mu_swprintf_s(zenBot, std::size(zenBot), L"Ganado: +%ls", zenTotStr);
    RenderMetricRow(x, y + 134.f, w, L"ZEN", 234, 194, 88, zenMain, zenSub, zenBot);

    // Footer divider
    DrawBox(x + 8.f, y + h - 20.f, w - 16.f, 1.f, 72, 58, 36, 255);
    EndRenderColor();

    const int critPct = snap.totalHits > 0 ? static_cast<int>((snap.criticalHits * 100ULL) / snap.totalHits) : 0;
    const int excPct = snap.totalHits > 0 ? static_cast<int>((snap.excellentHits * 100ULL) / snap.totalHits) : 0;
    wchar_t footerBuf[80];
    mu_swprintf_s(footerBuf, std::size(footerBuf), L"Hits: %u  |  Crit: %d%%  |  Exc: %d%%", snap.totalHits, critPct,
                  excPct);
    g_pRenderText->SetFont(g_hFont);
    g_pRenderText->SetTextColor(175, 168, 148, 255);
    g_pRenderText->RenderText(m_Pos.x + 10, m_Pos.y + m_Height - 15, footerBuf, m_Width - 20, 0, RT3_SORT_LEFT);

    DisableAlphaBlend();
    return true;
}

float CSessionStatsWindow::GetLayerDepth()
{
    return 4.5f;
}

void RenderSessionStatsPostRmlUi()
{
    if (g_sessionStatsInstance == nullptr || !g_pNewUISystem || !g_pNewUISystem->IsVisible(INTERFACE_SESSION_STATS))
    {
        return;
    }
    g_inPostRmlUiPass = true;
    g_sessionStatsInstance->Render();
    g_inPostRmlUiPass = false;
}
} // namespace mu::ui::window
