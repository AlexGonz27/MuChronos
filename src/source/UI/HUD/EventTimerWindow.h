#pragma once

#include "UI/Core/WindowObject.h"

namespace mu::ui::window
{
class CManager;

class CEventTimerWindow : public CObject
{
public:
    CEventTimerWindow();
    ~CEventTimerWindow() override;

    bool Create(CManager* pNewUIMng);
    void Release();

    void SetPos(int x, int y);
    void OnOpen();

    bool UpdateMouseEvent() override;
    bool UpdateKeyEvent() override;
    bool Update() override;
    bool Render() override;

    float GetLayerDepth() override;

private:
    void RenderFrame(float x, float y, float w, float h, int visibleStart, int visibleEnd, int totalCount);

    CManager* m_pNewUIMng = nullptr;
    POINT m_Pos{188, 96};
    int m_Width = 264;
    int m_Height = 232;
    int m_ScrollOffset = 0;
    bool m_bDragging = false;
    POINT m_DragOffset{0, 0};
};

void RenderEventTimerPostRmlUi();
} // namespace mu::ui::window
