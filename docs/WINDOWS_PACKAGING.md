# Windows packaging experience

DeskLoaf is developed and tested on macOS. The following is a community-reported Windows adaptation experience, not an official or independently verified Windows runtime. It demonstrates one starting point; it does not establish support for every character, animation, or Windows setup.

## Reported C# and WPF experiment

A community experiment used the .NET Framework C# compiler at `%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe` to compile a C# 5-compatible WPF application. Its reported packaging choices included `WindowStyle.None`, `AllowsTransparency`, `Topmost`, and `BitmapScalingMode.NearestNeighbor`; embedding sprite PNG files into the executable with `/resource:`; and a BAT file that compiled and launched the app with one click. The experiment produced a single EXE without requiring additional software installation on that test computer, and displayed a transparent desktop character aligned with the taskbar.

This approach relies on system components rather than promising zero dependencies. Before using it on a target computer, verify that the compiler and required WPF components are present and usable there. Their availability is not guaranteed on every Windows installation. This experimental engine does not yet consume the shared runtime and behavior JSON configuration completely.

A Python + PySide6 + PyInstaller route was also tried. Python was not installed on the test computer, creating an additional setup requirement. It remains an alternative when the needed development environment is already available.

## Reported character-specific sprite troubleshooting

The experiment reported these techniques for particular issues with that character: a 320×256 wide canvas to prevent horizontal poses from appearing relatively smaller; using `stand_up` as a reference to preserve anatomical scale across animations; removing faint edge remnants with an alpha threshold of 25; and aligning frames by minimizing L1 pixel difference in body and paw regions. These values and procedures are not DeskLoaf standards. On another character they could harm natural anatomical movement, fur, whiskers, or edge transparency. Automatic alignment does not replace human review of the animation. Preserve the established preparation, anatomical-scale, ground-alignment, GIF-preview, validation, and approval workflow.

## Limits and verification status

The community experiment reported success for its tested packaging and desktop-character behavior. Multi-monitor behavior and DPI scaling have not been independently verified. The Windows engine's full use of the shared runtime and behavior JSON remains incomplete, and the experiment does not establish compatibility for all characters or animations.
