// RearColorGrading.cs - T-008 step 3 (user, 2026-10-25: "game's colour grading", D-022): gives the rear camera the

using System.Text;
using KydlCore.Common;
using RearViewCamera.Core;
using UnityEngine;
using UnityEngine.PostProcessing;

namespace RearViewCamera.Rendering;

/// <summary>
///     T-008 step 3 (user, 2026-10-25: "game's colour grading", D-022): gives the rear camera the game camera's
///     post-processing profile, reduced to colour grading (+ user LUT). A COPY of the profile is used, so the game's
///     own profile is never
///     changed;
///     everything else in it (bloom, AO, motion blur, anti-aliasing, eye adaptation, ...) is switched off in the copy,
///     because the user asked for colours only and those effects cost more or smear with a camera that renders 15 times
///     a second.
/// </summary>
internal sealed class RearColorGrading
{
    private const float RefreshSeconds = 1f;

    private PostProcessingBehaviour _behaviour;
    private PostProcessingProfile _copy;
    private float _nextRefresh;
    private string _signature = "";
    private PostProcessingProfile _source;
    private string _sourceName = "";

    internal bool Active => _behaviour != null && _behaviour.enabled && _copy != null;

    /// Adds the grading to the rear camera (once per rear camera). Expected outcome: returns whether grading is active
    /// afterwards.
    internal bool Attach(Camera rear, Camera game)
    {
        if (rear == null)
        {
            bool attach = Active;
            if (RuleLog.IsOn() && ModLog.IsDue("RearColorGrading.Attach:30", RuleLog.HotSeconds))
            {
                ModLog.Every("RearColorGrading.Attach:30", RuleLog.HotSeconds,
                    $"RearColorGrading.Attach: returns {attach} (line 30)");
            }

            return attach;
        }

        if (Active && _behaviour.gameObject == rear.gameObject)
        {
            bool attachResult = Active;
            if (RuleLog.IsOn() && ModLog.IsDue("RearColorGrading.Attach:31", RuleLog.HotSeconds))
            {
                ModLog.Every("RearColorGrading.Attach:31", RuleLog.HotSeconds,
                    $"RearColorGrading.Attach: returns {attachResult} (line 31)");
            }

            return attachResult;
        }

        PostProcessingBehaviour source = game != null ? game.GetComponent<PostProcessingBehaviour>() : null;
        if (source == null || source.profile == null)
        {
            ModLog.Warn("ColorGrading: the game camera has no post-processing profile (" +
                        (game != null ? game.name : "no game camera") + ") - rear view stays ungraded");
            return Active;
        }

        CopyProfile(source.profile);
        _behaviour = rear.gameObject.AddComponent<PostProcessingBehaviour>();
        _behaviour.profile = _copy;
        {
            bool attachValue = Active;
            if (RuleLog.IsOn() && ModLog.IsDue("RearColorGrading.Attach:41", RuleLog.HotSeconds))
            {
                ModLog.Every("RearColorGrading.Attach:41", RuleLog.HotSeconds,
                    $"RearColorGrading.Attach: returns {attachValue} (line 41)");
            }

            return attachValue;
        }
    }

    /// PROJECT_RULES 17 (D-030): a graphics-option change in the game (another profile, colour grading on / off, new
    /// values) reaches the rear view at once - checked once a second while it is shown. Expected outcome: returns
    /// whether the copy matches the game now.
    internal bool Refresh(Camera game)
    {
        if (!Active || Time.unscaledTime < _nextRefresh)
        {
            bool refresh = Active;
            if (RuleLog.IsOn() && ModLog.IsDue("RearColorGrading.Refresh:48", RuleLog.HotSeconds))
            {
                ModLog.Every("RearColorGrading.Refresh:48", RuleLog.HotSeconds,
                    $"RearColorGrading.Refresh: returns {refresh} (line 48)");
            }

            return refresh;
        }

        _nextRefresh = Time.unscaledTime + RefreshSeconds;
        PostProcessingBehaviour source = game != null ? game.GetComponent<PostProcessingBehaviour>() : null;
        PostProcessingProfile profile = source != null ? source.profile : null;
        if (profile == null)
        {
            bool refreshResult = Active;
            if (RuleLog.IsOn() && ModLog.IsDue("RearColorGrading.Refresh:52", RuleLog.HotSeconds))
            {
                ModLog.Every("RearColorGrading.Refresh:52", RuleLog.HotSeconds,
                    $"RearColorGrading.Refresh: returns {refreshResult} (line 52)");
            }

            return refreshResult;
        }

        string sig = Signature(profile);
        if (profile == _source && sig == _signature)
        {
            bool refreshValue = Active;
            if (RuleLog.IsOn() && ModLog.IsDue("RearColorGrading.Refresh:54", RuleLog.HotSeconds))
            {
                ModLog.Every("RearColorGrading.Refresh:54", RuleLog.HotSeconds,
                    $"RearColorGrading.Refresh: returns {refreshValue} (line 54)");
            }

            return refreshValue;
        }

        ModLog.Verbose("ColorGrading: game profile changed ('" + _sourceName + "' -> '" + profile.name + "', " +
                       _signature + " -> " + sig + "), copying again");
        Object.Destroy(_copy);
        CopyProfile(profile);
        _behaviour.profile = _copy;
        {
            bool refresh2 = Active && _signature == sig;
            if (RuleLog.IsOn() && ModLog.IsDue("RearColorGrading.Refresh:59", RuleLog.HotSeconds))
            {
                ModLog.Every("RearColorGrading.Refresh:59", RuleLog.HotSeconds,
                    $"RearColorGrading.Refresh: returns {refresh2} (line 59)");
            }

            return refresh2;
        }
    }

    private void CopyProfile(PostProcessingProfile profile)
    {
        _source = profile;
        _sourceName = profile.name;
        _signature = Signature(profile);
        _copy = Object.Instantiate(profile);
        _copy.name = "RearViewCamera_" + _sourceName;
        string before = Enabled(_copy);
        KeepColourOnly(_copy);
        ModLog.Verbose("ColorGrading: profile '" + _sourceName + "' copied; game has [" + before + "], rear keeps [" +
                       Enabled(_copy) + "]"
                       + (_copy.colorGrading.enabled
                           ? ", tonemapper " + _copy.colorGrading.settings.tonemapping.tonemapper + ", post exposure "
                             + _copy.colorGrading.settings.basic.postExposure + ", saturation " +
                             _copy.colorGrading.settings.basic.saturation
                             + ", contrast " + _copy.colorGrading.settings.basic.contrast + ", temperature " +
                             _copy.colorGrading.settings.basic.temperature
                           : ""));
        if (!_copy.colorGrading.enabled)
        {
            ModLog.Verbose("ColorGrading: colour grading is OFF in the game profile '" + _sourceName +
                           "' - rear view ungraded too");
        }
    }

    /// What the rear view takes from the game profile: colour grading / LUT on-off and the basic grading values.
    private static string Signature(PostProcessingProfile p)
    {
        if (RuleLog.IsOn() && ModLog.IsDue("RearColorGrading.Signature", RuleLog.HotSeconds))
        {
            ModLog.Every("RearColorGrading.Signature", RuleLog.HotSeconds, $"RearColorGrading.Signature(p={p})");
        }

        ColorGradingModel.BasicSettings b = p.colorGrading.settings.basic;
        return p.colorGrading.enabled + "/" + p.userLut.enabled + "/" + p.colorGrading.settings.tonemapping.tonemapper +
               "/" + b.postExposure + "/"
               + b.temperature + "/" + b.tint + "/" + b.hueShift + "/" + b.saturation + "/" + b.contrast;
    }

    /// Removes the grading and the profile copy. Expected outcome: returns whether nothing is left.
    internal bool Detach()
    {
        if (_behaviour != null)
        {
            Object.Destroy(_behaviour);
        }

        if (_copy != null)
        {
            Object.Destroy(_copy);
        }

        bool had = _behaviour != null || _copy != null;
        _behaviour = null;
        _copy = null;
        if (had)
        {
            ModLog.Verbose("ColorGrading: removed (profile copy of '" + _sourceName + "' destroyed)");
        }

        return _behaviour == null && _copy == null;
    }

    private static void KeepColourOnly(PostProcessingProfile p)
    {
        if (RuleLog.IsOn() && ModLog.IsDue("RearColorGrading.KeepColourOnly", RuleLog.HotSeconds))
        {
            ModLog.Every("RearColorGrading.KeepColourOnly", RuleLog.HotSeconds,
                $"RearColorGrading.KeepColourOnly(p={p})");
        }

        p.debugViews.enabled = false;
        p.fog.enabled = false;
        p.antialiasing.enabled = false;
        p.ambientOcclusion.enabled = false;
        p.screenSpaceReflection.enabled = false;
        p.depthOfField.enabled = false;
        p.motionBlur.enabled = false;
        p.eyeAdaptation.enabled = false;
        p.bloom.enabled = false;
        p.chromaticAberration.enabled = false;
        p.grain.enabled = false;
        p.vignette.enabled = false;
        p.dithering.enabled = false;
        // colorGrading and userLut keep the game's on/off state
    }

    private static string Enabled(PostProcessingProfile p)
    {
        if (RuleLog.IsOn() && ModLog.IsDue("RearColorGrading.Enabled", RuleLog.HotSeconds))
        {
            ModLog.Every("RearColorGrading.Enabled", RuleLog.HotSeconds, $"RearColorGrading.Enabled(p={p})");
        }

        var sb = new StringBuilder();

        void Add(string n, bool on)
        {
            if (RuleLog.IsOn() && ModLog.IsDue("RearColorGrading.Add", RuleLog.HotSeconds))
            {
                ModLog.Every("RearColorGrading.Add", RuleLog.HotSeconds, $"RearColorGrading.Add(n={n}, on={on})");
            }

            if (on)
            {
                sb.Append(sb.Length > 0 ? ", " : "").Append(n);
            }
        }

        Add("fog", p.fog.enabled);
        Add("AA", p.antialiasing.enabled);
        Add("AO", p.ambientOcclusion.enabled);
        Add("SSR", p.screenSpaceReflection.enabled);
        Add("DoF", p.depthOfField.enabled);
        Add("motion blur", p.motionBlur.enabled);
        Add("eye adaptation", p.eyeAdaptation.enabled);
        Add("bloom", p.bloom.enabled);
        Add("colour grading", p.colorGrading.enabled);
        Add("user LUT", p.userLut.enabled);
        Add("chromatic aberration", p.chromaticAberration.enabled);
        Add("grain", p.grain.enabled);
        Add("vignette", p.vignette.enabled);
        Add("dithering", p.dithering.enabled);
        {
            string enabledResult = sb.Length > 0 ? sb.ToString() : "nothing";
            if (RuleLog.IsOn() && ModLog.IsDue("RearColorGrading.Enabled:128", RuleLog.HotSeconds))
            {
                ModLog.Every("RearColorGrading.Enabled:128", RuleLog.HotSeconds,
                    $"RearColorGrading.Enabled: returns {enabledResult} (line 128)");
            }

            return enabledResult;
        }
    }
}
