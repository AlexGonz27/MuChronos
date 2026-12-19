#pragma once

#include "UI/Core/WindowObject.h"

namespace mu::ui::window
{
class CManager;

class CSessionStatsWindow : public CObject
{
public:
    CSessionStatsWindow();
    ~CSessionStatsWindow() override;

    bool Create(CManager* pNewUIMng);
    void Release();

    void SetPos(int x, int y);

    bool UpdateMouseEvent() override;
    bool UpdateKeyEvent() override;
    bool Update() override;
    bool Render() override;

    float GetLayerDepth() override;

private:
    void RenderFrame(float x, float y, float w, float h);
    void RenderMetricRow(float x, float y, float w, const wchar_t* title, BYTE r, BYTE g, BYTE b,
                         const wchar_t* mainRate, const wchar_t* rightSub, const wchar_t* bottomText);

    CManager* m_pNewUIMng = nullptr;
    POINT m_Pos{402, 54};
    int m_Width = 224;
    int m_Height = 204;
    bool m_bDragging = false;
    POINT m_DragOffset{0, 0};
};
} // namespace mu::ui::window
