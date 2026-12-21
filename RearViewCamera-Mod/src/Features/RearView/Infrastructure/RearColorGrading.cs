// RearColorGrading.cs - T-008 step 3 (user, 2026-10-25: "game's colour grading", D-022): gives the rear camera the

using System.Linq;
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
        if (rear != null && !(Active && _behaviour.gameObject == rear.gameObject))
        {
            PostProcessingBehaviour source = game != null ? game.GetComponent<PostProcessingBehaviour>() : null;
            if (source == null || source.profile == null)
            {
                ModLog.Warn("ColorGrading: the game camera has no post-processing profile (" +
                            (game != null ? game.name : "no game camera") + ") - rear view stays ungraded");
            }
            else
            {
                CopyProfile(source.profile);
                _behaviour = rear.gameObject.AddComponent<PostProcessingBehaviour>();
                _behaviour.profile = _copy;
            }
        }

        bool attached = Active;
        if (RuleLog.IsOn())
        {
            RuleLog.Every("RearColorGrading.Attach", RuleLog.HotSeconds,
                $"RearColorGrading.Attach: returns {attached} (rear={rear}, game={game})");
        }

        return attached;
    }

    /// PROJECT_RULES 17 (D-030): a graphics-option change in the game (another profile, colour grading on / off, new
    /// values) reaches the rear view at once - checked once a second while it is shown. Expected outcome: returns
    /// whether the copy matches the game now.
    internal bool Refresh(Camera game)
    {
        bool matches = Active;
        if (Active && Time.unscaledTime >= _nextRefresh)
        {
            _nextRefresh = Time.unscaledTime + RefreshSeconds;
            PostProcessingBehaviour source = game != null ? game.GetComponent<PostProcessingBehaviour>() : null;
            PostProcessingProfile profile = source != null ? source.profile : null;
            if (profile != null)
            {
                string sig = Signature(profile);
                if (profile != _source || sig != _signature)
                {
                    ModLog.Verbose("ColorGrading: game profile changed ('" + _sourceName + "' -> '" + profile.name +
                                   "', " + _signature + " -> " + sig + "), copying again");
                    Object.Destroy(_copy);
                    CopyProfile(profile);
                    _behaviour.profile = _copy;
                    matches = Active && _signature == sig;
                }
            }
        }

        if (RuleLog.IsOn())
        {
            RuleLog.Every("RearColorGrading.Refresh", RuleLog.HotSeconds,
                $"RearColorGrading.Refresh: returns {matches} (game={game})");
        }

        return matches;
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
        (string Name, bool On)[] states =
        {
            ("fog", p.fog.enabled), ("AA", p.antialiasing.enabled), ("AO", p.ambientOcclusion.enabled),
            ("SSR", p.screenSpaceReflection.enabled), ("DoF", p.depthOfField.enabled),
            ("motion blur", p.motionBlur.enabled), ("eye adaptation", p.eyeAdaptation.enabled),
            ("bloom", p.bloom.enabled), ("colour grading", p.colorGrading.enabled), ("user LUT", p.userLut.enabled),
            ("chromatic aberration", p.chromaticAberration.enabled), ("grain", p.grain.enabled),
            ("vignette", p.vignette.enabled), ("dithering", p.dithering.enabled)
        };
        string[] on = states.Where(x => x.On).Select(x => x.Name).ToArray();
        string enabled = on.Length > 0 ? string.Join(", ", on) : "nothing";
        if (RuleLog.IsOn())
        {
            RuleLog.Every("RearColorGrading.Enabled", RuleLog.HotSeconds,
                $"RearColorGrading.Enabled: returns {enabled}");
        }

        return enabled;
    }
}
