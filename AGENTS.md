# Bannerlord Data Library

Keep this library focused on read-only equipment and character observations.
Document the snapshot source and lifetime, base versus modified values and
the distinction between absent, depleted and unknown data. For example, check
a loaded final shot, an empty quiver and unavailable mission equipment.

Build Release and run Test-Library.ps1 as described in README.md. Use
CHANGELOG.md for versioned release notes when preparing a release.

## Unreleased development

The project and manifest identify the next intended release. Until the first
release is explicitly prepared, work may land under the same target version.
Do not tag, publish, or deploy on ordinary pushes. Prepare the first release
only after the planned work is reviewed and verified, with a matching changelog
entry. Release tags identify the exact shipped commit.

## Developer documentation is part of the release

- Compare the release with the previous shipped version. Check changes to
  behavior and defaults even when the C# signatures are identical.
- Update DEVELOPER.md in the same change as each public API addition, removal
  or change in meaning. Describe when to use it, inputs, return values, missing
  data, edge cases and compatibility. Show a minimal C# call and its expected
  result. For breaking changes, give the old and new calls and migration steps.
- Keep README.md installation instructions, module IDs, dependency versions,
  load order and guide links accurate. Label proposed features as planned.
  Internal changes with no consumer impact need no artificial guide edit.
- Before release, record a nonempty entry for the exact SubModule.xml version
  in the release notes. Explain the impact on callers and any action required.
  For the first release, describe the initial contract. If the contract is
  unchanged, say what was fixed and why existing callers remain compatible.

## Verification

CI can check the version heading, nonempty notes, local links and presence of
documentation for public changes. Compile the guide's C# examples against the
release DLL and supported game references where available. Report skipped
checks and the reason. Keep game assemblies out of Git.

Review the guide from a consuming mod's perspective. Trace an ordinary call
and an edge case through the implementation. Confirm the documented result,
including how an existing caller behaves after upgrading. Record any remaining
in-game verification in the release review.
