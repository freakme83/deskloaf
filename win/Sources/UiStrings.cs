using System;
using System.Globalization;

namespace DeskLoafWin
{
    public sealed class UiStrings
    {
        public readonly bool IsTurkish;
        public readonly string AutonomousMode;
        public readonly string Pause;
        public readonly string Resume;
        public readonly string HidePet;
        public readonly string ShowPet;
        public readonly string Animation;
        public readonly string AnimSeated;
        public readonly string AnimLoaf;
        public readonly string AnimWalkLeft;
        public readonly string AnimWalkRight;
        public readonly string AnimSleep;
        public readonly string AnimStretch;
        public readonly string AnimYawn;
        public readonly string DemoMode;
        public readonly string ActivityLevel;
        public readonly string LevelCalm;
        public readonly string LevelNormal;
        public readonly string LevelActive;
        public readonly string Size;
        public readonly string GroundOffset;
        public readonly string GroundRaise;
        public readonly string GroundLower;
        public readonly string GroundReset;
        public readonly string StartWithWindows;
        public readonly string Quit;
        public readonly string LoadErrorTitle;

        private static readonly UiStrings English = new UiStrings(false);
        private static readonly UiStrings Turkish = new UiStrings(true);

        private UiStrings(bool isTurkish)
        {
            IsTurkish = isTurkish;
            if (isTurkish)
            {
                AutonomousMode = "Otonom Mod";
                Pause = "Duraklat";
                Resume = "Devam Et";
                HidePet = "Kediyi Gizle";
                ShowPet = "Kediyi G\u00f6ster";
                Animation = "Animasyon";
                AnimSeated = "Otur";
                AnimLoaf = "Loaf";
                AnimWalkLeft = "Sola Y\u00fcr\u00fc";
                AnimWalkRight = "Sa\u011fa Y\u00fcr\u00fc";
                AnimSleep = "Uyu";
                AnimStretch = "Gerin";
                AnimYawn = "Esne";
                DemoMode = "Demo Modu";
                ActivityLevel = "Hareketlilik";
                LevelCalm = "Sakin";
                LevelNormal = "Normal";
                LevelActive = "Hareketli";
                Size = "Boyut";
                GroundOffset = "Zemin Ofseti";
                GroundRaise = "+1 px Yukar\u0131";
                GroundLower = "-1 px A\u015fa\u011f\u0131";
                GroundReset = "S\u0131f\u0131rla";
                StartWithWindows = "Windows ile Ba\u015flat";
                Quit = "\u00c7\u0131k\u0131\u015f";
                LoadErrorTitle = "DeskLoaf karakteri y\u00fcklenemedi";
            }
            else
            {
                AutonomousMode = "Autonomous Mode";
                Pause = "Pause";
                Resume = "Resume";
                HidePet = "Hide Pet";
                ShowPet = "Show Pet";
                Animation = "Animation";
                AnimSeated = "Seated Idle";
                AnimLoaf = "Loaf";
                AnimWalkLeft = "Walk Left";
                AnimWalkRight = "Walk Right";
                AnimSleep = "Sleep";
                AnimStretch = "Stretch";
                AnimYawn = "Yawn";
                DemoMode = "Demo Mode";
                ActivityLevel = "Activity Level";
                LevelCalm = "Calm";
                LevelNormal = "Normal";
                LevelActive = "Active";
                Size = "Character Height";
                GroundOffset = "Ground Offset";
                GroundRaise = "Raise by 1 px";
                GroundLower = "Lower by 1 px";
                GroundReset = "Reset to default";
                StartWithWindows = "Start with Windows";
                Quit = "Quit DeskLoaf";
                LoadErrorTitle = "DeskLoaf could not load character";
            }
        }

        public string FormatGroundOffset(int offset)
        {
            if (offset == 0)
            {
                return GroundOffset;
            }
            return string.Format("{0} ({1}{2} px)", GroundOffset, offset > 0 ? "+" : "", offset);
        }

        public static UiStrings Resolve(string langOverride, CultureInfo currentUiCulture)
        {
            if (!string.IsNullOrEmpty(langOverride))
            {
                if (string.Equals(langOverride, "tr", StringComparison.OrdinalIgnoreCase))
                {
                    return Turkish;
                }
                if (string.Equals(langOverride, "en", StringComparison.OrdinalIgnoreCase))
                {
                    return English;
                }
            }
            if (currentUiCulture != null &&
                string.Equals(currentUiCulture.TwoLetterISOLanguageName, "tr", StringComparison.OrdinalIgnoreCase))
            {
                return Turkish;
            }
            return English;
        }

        public static string ResolveTooltip(string displayName, string exeBaseName, string characterId)
        {
            if (!string.IsNullOrEmpty(displayName))
            {
                string trimmed = displayName.Trim();
                if (trimmed.Length > 0)
                {
                    return trimmed;
                }
            }
            if (!string.IsNullOrEmpty(exeBaseName) &&
                !string.Equals(exeBaseName, "DeskLoaf", StringComparison.OrdinalIgnoreCase))
            {
                return exeBaseName;
            }
            if (!string.IsNullOrEmpty(characterId))
            {
                return string.Format("DeskLoaf ({0})", characterId);
            }
            return "DeskLoaf";
        }
    }
}
