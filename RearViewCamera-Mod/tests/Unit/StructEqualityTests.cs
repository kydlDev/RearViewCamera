// StructEqualityTests.cs - Equals, hash code and text of the small value structs (screen size, minimap anchor,
// rectangle, key state).

using RearViewCamera.Logic;

namespace RearViewCamera.Tests.Unit;

/// <summary>
///     Every field of <see cref="HudRect" />, <see cref="ScreenSize" />, <see cref="MinimapAnchor" /> and
///     <see cref="RearViewKeys" /> counts for equality, and equal values hash alike.
/// </summary>
[TestFixture]
public class StructEqualityTests
{
    private static HudRect Rect()
    {
        HudRect rect = default;
        rect.X = 1f;
        rect.Y = 2f;
        rect.Width = 3f;
        rect.Height = 4f;
        rect.Clamped = true;
        rect.UnderMinimap = true;
        rect.UnderIcons = true;
        return rect;
    }

    [Test]
    public void HudRect_EqualsOnlyWhenEveryFieldMatches()
    {
        HudRect a = Rect();
        HudRect[] others = { Rect(), Rect(), Rect(), Rect(), Rect(), Rect(), Rect() };
        others[0].X = 9f;
        others[1].Y = 9f;
        others[2].Width = 9f;
        others[3].Height = 9f;
        others[4].Clamped = false;
        others[5].UnderMinimap = false;
        others[6].UnderIcons = false;
        using (Assert.EnterMultipleScope())
        {
            Assert.That(a.Equals(Rect()), Is.True);
            Assert.That(a.Equals((object)Rect()), Is.True);
            Assert.That(a.GetHashCode(), Is.EqualTo(Rect().GetHashCode()));
            Assert.That(a.Equals(null), Is.False);
            Assert.That(a.Equals("x"), Is.False);
            foreach (HudRect o in others)
            {
                Assert.That(a.Equals(o), Is.False);
                Assert.That(a.Equals((object)o), Is.False);
            }
        }
    }

    [Test]
    public void ScreenSize_EqualsOnlyWhenWidthAndHeightMatch()
    {
        var a = new ScreenSize(1920, 1080);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(a.Equals(new ScreenSize(1920, 1080)), Is.True);
            Assert.That(a.Equals((object)new ScreenSize(1920, 1080)), Is.True);
            Assert.That(a.GetHashCode(), Is.EqualTo(new ScreenSize(1920, 1080).GetHashCode()));
            Assert.That(a.Equals(new ScreenSize(1280, 1080)), Is.False);
            Assert.That(a.Equals(new ScreenSize(1920, 720)), Is.False);
            Assert.That(a.Equals(null), Is.False);
            Assert.That(a.Equals("x"), Is.False);
        }
    }

    [Test]
    public void MinimapAnchor_EqualsOnlyWhenEveryFieldMatches()
    {
        var a = new MinimapAnchor(1900f, 290f, 10f, 20f);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(a.Equals(new MinimapAnchor(1900f, 290f, 10f, 20f)), Is.True);
            Assert.That(a.Equals((object)new MinimapAnchor(1900f, 290f, 10f, 20f)), Is.True);
            Assert.That(a.GetHashCode(), Is.EqualTo(new MinimapAnchor(1900f, 290f, 10f, 20f).GetHashCode()));
            Assert.That(a.Equals(new MinimapAnchor(1800f, 290f, 10f, 20f)), Is.False);
            Assert.That(a.Equals(new MinimapAnchor(1900f, 280f, 10f, 20f)), Is.False);
            Assert.That(a.Equals(new MinimapAnchor(1900f, 290f, 11f, 20f)), Is.False);
            Assert.That(a.Equals(new MinimapAnchor(1900f, 290f, 10f, 21f)), Is.False);
            Assert.That(a.Equals(null), Is.False);
            Assert.That(a.Equals("x"), Is.False);
        }
    }

    private static RearViewKeys AllOn()
    {
        RearViewKeys keys = default;
        keys.SmallHeld = true;
        keys.SmallPressed = true;
        keys.FullHeld = true;
        keys.Blocked = true;
        keys.UiOpeningKey = true;
        keys.MapOpen = true;
        keys.ScreenHidden = true;
        return keys;
    }

    [Test]
    public void RearViewKeys_EqualsOnlyWhenEveryFlagMatches()
    {
        RearViewKeys a = AllOn();
        RearViewKeys[] others = { AllOn(), AllOn(), AllOn(), AllOn(), AllOn(), AllOn(), AllOn() };
        others[0].SmallHeld = false;
        others[1].SmallPressed = false;
        others[2].FullHeld = false;
        others[3].Blocked = false;
        others[4].UiOpeningKey = false;
        others[5].MapOpen = false;
        others[6].ScreenHidden = false;
        using (Assert.EnterMultipleScope())
        {
            Assert.That(a.Equals(AllOn()), Is.True);
            Assert.That(a.Equals((object)AllOn()), Is.True);
            Assert.That(a.GetHashCode(), Is.EqualTo(AllOn().GetHashCode()));
            Assert.That(a.Equals(null), Is.False);
            Assert.That(a.Equals("x"), Is.False);
            foreach (RearViewKeys o in others)
            {
                Assert.That(a.Equals(o), Is.False);
                Assert.That(a.Equals((object)o), Is.False);
            }
        }
    }

    [Test]
    public void RearViewKeys_ToString_NamesEveryFlag()
    {
        Assert.That(AllOn().ToString(),
            Is.EqualTo("small held True, small pressed True, full held True, blocked True, ui key True, " +
                       "map True, screen hidden True"));
    }
}
