// CC-075.3: stages boards that show every block colour and takes screenshots for the paint palette comparison sheet,
// once per candidate palette (PaintPalettes A, B, C) and once for the shipped profile in each colour scheme ("paint", "light").
//
// Explicit: it is never part of a normal run, only of one that selects it by name, e.g. on the phone
//   tools\device-tests.ps1 -Filter PaletteSheet
// and in the editor with -testFilter PaletteSheet. Screenshots go to the run's report folder (see GameDriver.DefaultReportFolder):
// palette-<cand>-acm.png (Advanced Color Merge, all 7 colours at all 3 sizes), palette-<cand>-cm.png (Color Merge, the six
// colours small and a pair about to clear) and palette-<cand>-cm-clear.png (just after the clear).
using System.Collections;
using Data;
using NUnit.Framework;
using Simulation;
using TestSupport;
using UnityEngine;
using UnityEngine.TestTools;

namespace PlayModeTests
{
    [Explicit("Palette comparison sheet (CC-075.3): run by name, e.g. tools/device-tests.ps1 -Filter PaletteSheet"), Category("PaletteSheet")]
    public class PaletteSheet : PlaythroughTest
    {
        // Top row first. Orange sits beside Red and Yellow, Yellow beside Green, at every size.
        const string AcmBoard =
            "Rs Os Ys Gs Bs Ps|" +
            "As Rm Om Ym Gm Bm|" +
            "Pm Am Rl Ol Yl Gl|" +
            "Bl Pl Al . . .|" +
            ". . . . . .|" +
            ". . . . . .";

        // Every colour small, Orange + Blue in the bottom row: moving right clears that pair (a mix beside its missing primary).
        const string CmBoard =
            "Rs Os Ys Gs|" +
            "Bs Ps . .|" +
            ". . . .|" +
            ". . Os Bs";

        // The shipped profile in each colour scheme (CC-075.4); the candidates replace the paint map.
        [UnityTest] public IEnumerator PaintScheme() { yield return Sheet("paint", null, ColorScheme.Paint); }
        [UnityTest] public IEnumerator LightScheme() { yield return Sheet("light", null, ColorScheme.Light); }
        [UnityTest] public IEnumerator CandidateA() { yield return Sheet("A", PaintPalettes.A, ColorScheme.Paint); }
        [UnityTest] public IEnumerator CandidateB() { yield return Sheet("B", PaintPalettes.B, ColorScheme.Paint); }
        [UnityTest] public IEnumerator CandidateC() { yield return Sheet("C", PaintPalettes.Cc, ColorScheme.Paint); }

        IEnumerator Sheet(string name, PaintPalettes.Candidate candidate, ColorScheme scheme)
        {
            GameManager.SetColorScheme(scheme);
            yield return Driver.ResumeWith(AcmBoard, GameMode.AdvancedColorMerge);
            var shipped = GameManager.ActiveColorProfile;
            try
            {
                Use(candidate, shipped);
                yield return Driver.Screenshot($"palette-{name}-acm");

                yield return Driver.OpenMenu();
                yield return Driver.ResumeWith(CmBoard, GameMode.ColorMerge);
                shipped = GameManager.ActiveColorProfile;
                Use(candidate, shipped);
                yield return Driver.Screenshot($"palette-{name}-cm");

                yield return Driver.Move(Direction.Right);
                yield return Driver.Screenshot($"palette-{name}-cm-clear", 0.1f);
            }
            finally
            {
                GameManager.SetColorScheme(ColorScheme.Paint);
                // The driver's End resets GameManager as well; this keeps the shipped profile active if a step fails.
                if (shipped != null && GameManager.ActiveConfiguration != null)
                    GameManager.StartResumedGame(GameManager.ActiveConfiguration, shipped);
            }
        }

        // Makes the candidate the active profile: a copy of the shipped one (UI tree, backgrounds) with the candidate's block colours.
        static void Use(PaintPalettes.Candidate candidate, ColorProfile shipped)
        {
            if (candidate == null)
                return;
            var profile = Object.Instantiate(shipped);
            JsonUtility.FromJsonOverwrite(PaintPalettes.MappingsJson(candidate), profile);
            GameManager.StartResumedGame(GameManager.ActiveConfiguration, profile);
            Object.Destroy(profile); // StartResumedGame keeps its own copy
        }
    }
}
