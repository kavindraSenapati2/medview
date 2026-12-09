# Working Rules (MedView)

Follow these rules in every session:

1. **Plain language.** Keep updates clear and explain technical terms in brackets the first time they appear.
2. **One milestone at a time.** Use one branch per milestone (`c1-setup-dicom`, `c2-window-level`, etc.) and merge cleanly to `main`.
3. **Run everything yourself.** Build and run all NUnit tests + real coverage collection before claiming "done".
4. **Git.** Never commit `bin/`, `obj/`, `TestResults/`, or real patient DICOM data.
5. **Tools and versions.** Verify installed `.NET` SDKs and inspect actual NuGet package APIs (`fo-dicom 5.x` differs from 4.x!).
6. **Keep logic separate from screens.** Use `fo-dicom` only to read files and raw pixel data. All window/level math, coordinate conversions, annotations, measurements, and JSON persistence live in `MedView.Core` with zero WPF dependencies.
7. **Safety & privacy.** Use synthetic DICOM datasets in tests. Patient fields stay in memory only for display and are never written to JSON or exported files. Display "Learning project, not for diagnosis" in README and app UI.
8. **Honesty.** Never fabricate coverage numbers — keep the 85%+ resume claim only if real Coverlet measurements across Core + ViewModels reach it.
9. **PROGRESS.md.** Keep milestone status, run commands, test/coverage commands, and known issues updated.
10. **Code quality.** Small single-purpose classes, invariant-culture serialization, friendly error handling (never raw crashes on compressed or non-DICOM files).
