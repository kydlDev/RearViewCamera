// RearViewNoticeView.cs - A short note on the left side of the screen (user, 2026-10-26: "every time the key is pres

using KydlCore.Ui;
using UnityEngine.UIElements;

namespace RearViewCamera.Ui;

/// <summary>
///     A short note on the left side of the screen (user, 2026-10-26: "every time the key is pressed and is not
///     working, show a message on the left side, active for 5 seconds"). Shared Kydl look, never takes input. No game
///     types: the mod shows / hides it.
/// </summary>
internal sealed class RearViewNoticeView
{
    private const float LeftPercent = 2f;
    private const float TopPercent = 40f;
    private const float MaxWidthPercent = 30f;
    private const float PaddingSide = 14f;
    private const float PaddingVertical = 10f;
    private const float AccentWidth = 3f;

    private readonly Label _text;

    private RearViewNoticeView(VisualElement box, Label text)
    {
        Element = box;
        _text = text;
    }

    internal VisualElement Element { get; }

    internal static RearViewNoticeView Build()
    {
        var box = new VisualElement { name = "RearViewCamera_Notice", pickingMode = PickingMode.Ignore };
        box.style.position = Position.Absolute;
        box.style.left = Length.Percent(LeftPercent);
        box.style.top = Length.Percent(TopPercent);
        box.style.maxWidth = Length.Percent(MaxWidthPercent);
        box.style.backgroundColor = UiKit.Panel;
        box.style.paddingLeft = PaddingSide;
        box.style.paddingRight = PaddingSide;
        box.style.paddingTop = PaddingVertical;
        box.style.paddingBottom = PaddingVertical;
        box.style.borderLeftWidth = AccentWidth;
        box.style.borderLeftColor = UiKit.Gold;
        box.style.display = DisplayStyle.None;
        var text = new Label { pickingMode = PickingMode.Ignore };
        UiKit.Tint(text, TextRole.Body);
        text.style.whiteSpace = WhiteSpace.Normal;
        box.Add(text);
        UiLog.Verbose("RearViewNoticeView: built (hidden)");
        return new RearViewNoticeView(box, text);
    }

    internal void Show(string message)
    {
        _text.text = message;
        Element.style.display = DisplayStyle.Flex;
        UiLog.Verbose("RearViewNoticeView: shown '" + message + "'");
    }

    internal void Hide()
    {
        if (Element.style.display == DisplayStyle.None)
        {
            return;
        }

        Element.style.display = DisplayStyle.None;
        UiLog.Verbose("RearViewNoticeView: hidden");
    }
}
