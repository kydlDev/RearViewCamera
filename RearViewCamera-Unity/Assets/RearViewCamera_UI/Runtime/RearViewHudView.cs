// RearViewHudView.cs - WHAT the rear view looks like on screen (UI Toolkit, shared KydlCore.Ui panel and colours,

using KydlCore.Ui;
using UnityEngine;
using UnityEngine.UIElements;

namespace RearViewCamera.Ui;

/// <summary>
///     WHAT the rear view looks like on screen (UI Toolkit, shared KydlCore.Ui panel and colours, D-011). HUD, not a
///     menu (D-015): not movable, never takes input (picking ignored), no input lock; full screen covers the whole
///     panel. Compiled into the mod AND shown by the Unity preview (Assets/RearViewCamera_UI/Preview/MenuPreview.cs).
///     No game types here; the game side is src/RearViewController.cs. All sizes passed in are PANEL units (the
///     controller converts from screen pixels).
/// </summary>
internal sealed class RearViewHudView
{
    private readonly VisualElement _image;
    private string _state = "hidden";
    private Texture _texture;

    private RearViewHudView(VisualElement frame, VisualElement image)
    {
        Element = frame;
        _image = image;
    }

    internal VisualElement Element { get; }

    internal bool Visible => Element.style.display == DisplayStyle.Flex;

    /// Builds the (hidden) element; the caller adds Element to UiKit.Root.
    internal static RearViewHudView Build()
    {
        var frame = new VisualElement { name = "RearViewCamera_Hud", pickingMode = PickingMode.Ignore };
        frame.style.position = Position.Absolute;
        frame.style.backgroundColor = UiKit.Panel;
        frame.style.display = DisplayStyle.None;
        var image = new VisualElement { name = "RearViewCamera_Image", pickingMode = PickingMode.Ignore };
        image.style.position = Position.Absolute;
        image.style.left = 0;
        image.style.top = 0;
        image.style.right = 0;
        image.style.bottom = 0;
        frame.Add(image);
        UiLog.Verbose("RearViewHudView: built (hidden)");
        return new RearViewHudView(frame, image);
    }

    /// The small window: rectangle in panel units, frame width in panel units.
    internal void ShowSmall(Texture texture, float left, float top, float width, float height, float border,
        bool mirror)
    {
        IStyle s = Element.style;
        s.left = left;
        s.top = top;
        s.width = width;
        s.height = height;
        s.right = StyleKeyword.Auto;
        s.bottom = StyleKeyword.Auto;
        SetBorder(border);
        Apply(texture, mirror,
            "small " + width.ToString("F0") + "x" + height.ToString("F0") + " at (" + left.ToString("F0") + ", " +
            top.ToString("F0") + ") panel units, border " + border.ToString("F1"));
    }

    /// The whole panel.
    internal void ShowFullScreen(Texture texture, bool mirror)
    {
        IStyle s = Element.style;
        s.left = 0;
        s.top = 0;
        s.right = 0;
        s.bottom = 0;
        s.width = StyleKeyword.Auto;
        s.height = StyleKeyword.Auto;
        SetBorder(0f);
        Apply(texture, mirror, "full screen");
    }

    internal void Hide()
    {
        if (Element.style.display == DisplayStyle.None)
        {
            return;
        }

        Element.style.display = DisplayStyle.None;
        _image.style.backgroundImage = StyleKeyword.None;
        _texture = null;
        Log("hidden");
    }

    private void Apply(Texture texture, bool mirror, string state)
    {
        if (texture != _texture)
        {
            _image.style.backgroundImage = ToBackground(texture);
            _texture = texture;
            UiLog.Verbose("RearViewHudView: texture " +
                          (texture != null ? texture.name + " " + texture.width + "x" + texture.height : "none"));
        }

        _image.style.scale = new Scale(new Vector3(mirror ? -1f : 1f, 1f, 1f));
        Element.style.display = DisplayStyle.Flex;
        Log(state + (mirror ? ", mirrored" : ""));
    }

    private static StyleBackground ToBackground(Texture texture)
    {
        if (texture is RenderTexture rt)
        {
            return new StyleBackground(Background.FromRenderTexture(rt));
        }

        if (texture is Texture2D t2)
        {
            return new StyleBackground(t2);
        }

        return new StyleBackground(StyleKeyword.None);
    }

    private void SetBorder(float width)
    {
        IStyle s = Element.style;
        s.borderLeftWidth = width;
        s.borderRightWidth = width;
        s.borderTopWidth = width;
        s.borderBottomWidth = width;
        s.borderLeftColor = UiKit.Border;
        s.borderRightColor = UiKit.Border;
        s.borderTopColor = UiKit.Border;
        s.borderBottomColor = UiKit.Border;
    }

    private void Log(string state)
    {
        if (state == _state)
        {
            return;
        }

        UiLog.Verbose("RearViewHudView: " + _state + " -> " + state);
        _state = state;
    }
}
